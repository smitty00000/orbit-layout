using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Automation.Text;

[assembly: System.Reflection.AssemblyVersion("1.5.6.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.5.6.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.5.6-beta.1")]
[assembly: System.Reflection.AssemblyProduct("Orbit Layout")]

sealed partial class Orbit
{
    enum Verification { Unsupported, Mismatch, Ready, Protected }
    const int EditLimit=65535;
    const uint EM_GETSEL=0xB0, EM_SETSEL=0xB1, EM_REPLACESEL=0xC2;
    const uint WM_GETTEXT=0xD, WM_GETTEXTLENGTH=0xE;
    // Only system-marshalled messages. Never send private pointer messages to another process.
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
    static extern IntPtr Message(IntPtr h,uint msg,IntPtr a,IntPtr b,uint flags,uint timeout,out IntPtr result);
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
    static extern IntPtr ReadEdit(IntPtr h,uint msg,int count,StringBuilder buffer,uint flags,uint timeout,out IntPtr result);
    [DllImport("user32.dll",EntryPoint="SendMessageTimeoutW",CharSet=CharSet.Unicode)]
    static extern IntPtr WriteEdit(IntPtr h,uint msg,IntPtr undo,string value,uint flags,uint timeout,out IntPtr result);
    static bool EditSelection(IntPtr h,int start,int end)
    {
        IntPtr pair;
        if(Message(h,EM_GETSEL,IntPtr.Zero,IntPtr.Zero,2,130,out pair)==IntPtr.Zero)return false;
        uint packed=unchecked((uint)pair.ToInt64());
        return packed!=uint.MaxValue && (packed&65535)==start && (packed>>16)==end;
    }
    static Verification NativeMatch(IntPtr h,string expected,out int end)
    {
        end=0;bool secret;
        if(!TryNativeEditPassword(h,out secret))return Verification.Unsupported;
        if(secret)return Verification.Protected;
        if((Native.GetWindowLong(h,-16)&0x800)!=0)return Verification.Unsupported;
        IntPtr pair,size,copied;
        if(Message(h,EM_GETSEL,IntPtr.Zero,IntPtr.Zero,2,130,out pair)==IntPtr.Zero)return Verification.Unsupported;
        uint packed=unchecked((uint)pair.ToInt64());
        end=(int)(packed>>16);
        if(packed==uint.MaxValue)return Verification.Unsupported;
        if((packed&65535)!=end || end<expected.Length)return Verification.Mismatch;
        if(Message(h,WM_GETTEXTLENGTH,IntPtr.Zero,IntPtr.Zero,2,130,out size)==IntPtr.Zero || size.ToInt64()>EditLimit || size.ToInt64()<end)return Verification.Unsupported;
        // Read no further than the caret.
        var text=new StringBuilder(end+1);
        if(ReadEdit(h,WM_GETTEXT,text.Capacity,text,2,130,out copied)==IntPtr.Zero || copied.ToInt64()!=end || text.Length!=end)return Verification.Unsupported;
        return text.ToString(end-expected.Length,expected.Length)==expected?Verification.Ready:Verification.Mismatch;
    }
    bool CanChange(){
        return !paused && !interrupted && !IsDisposed && SameContext() &&
            !Held(0x10) && !Held(0x11) && !Held(0x12) && !Held(0x5B) && !Held(0x5C);
    }
    bool ReplaceNative(string original,string replacement,int end){
        IntPtr ignore;int start=end-original.Length;bool secret;
        if(!CanChange() || !EditSelection(focus,end,end))return false;
        if(Message(focus,EM_SETSEL,new IntPtr(start),new IntPtr(end),2,130,out ignore)==IntPtr.Zero)return false;
        if(!CanChange() || !EditSelection(focus,start,end) || !TryNativeEditPassword(focus,out secret) || secret)return false;
        if(WriteEdit(focus,EM_REPLACESEL,new IntPtr(1),replacement,2,150,out ignore)==IntPtr.Zero)return false;
        int newEnd;
        return CanChange() && NativeMatch(focus,replacement,out newEnd)==Verification.Ready && newEnd==end;
    }

    // UIA workers only read. A slow provider cannot change the selection after a timeout.
    static Verification InspectRange(string expected,bool selected)
    {
        var el=AutomationElement.FocusedElement;
        if(el==null)return Verification.Unsupported;
        if(el.Current.IsPassword)return Verification.Protected;
        object value;
        if(el.TryGetCurrentPattern(ValuePattern.Pattern,out value) && ((ValuePattern)value).Current.IsReadOnly)return Verification.Unsupported;
        object p;
        if(!el.TryGetCurrentPattern(TextPattern.Pattern,out p))return Verification.Unsupported;
        var ranges=((TextPattern)p).GetSelection();
        if(ranges==null || ranges.Length!=1)return Verification.Unsupported;
        var r=ranges[0];
        if(!selected){
            if(r.CompareEndpoints(TextPatternRangeEndpoint.Start,r,TextPatternRangeEndpoint.End)!=0)return Verification.Mismatch;
            if(r.MoveEndpointByUnit(TextPatternRangeEndpoint.Start,TextUnit.Character,-expected.Length)!=-expected.Length)return Verification.Mismatch;
        }
        return r.GetText(expected.Length+1)==expected?Verification.Ready:Verification.Mismatch;
    }
    static async Task<Verification> CheckRange(string expected,bool selected)
    {
        if(Interlocked.Increment(ref probes)>2){Interlocked.Decrement(ref probes);return Verification.Unsupported;}
        var task=Task.Run(()=>{
            try{return InspectRange(expected,selected);}
            catch{return Verification.Unsupported;}
            finally{Interlocked.Decrement(ref probes);}
        });
        return await Task.WhenAny(task,Task.Delay(850))==task?await task:Verification.Unsupported;
    }

    [StructLayout(LayoutKind.Sequential)] struct Coord {public short X,Y;}
    [StructLayout(LayoutKind.Sequential)] struct Rect {public short L,T,R,B;}
    [StructLayout(LayoutKind.Sequential)] struct Screen {public Coord Size,Cursor;public ushort Attributes;public Rect View;public Coord Max;}
    [DllImport("kernel32.dll")] static extern bool AttachConsole(uint pid);
    [DllImport("kernel32.dll")] static extern bool FreeConsole();
    [DllImport("kernel32.dll")] static extern IntPtr GetConsoleWindow();
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern Microsoft.Win32.SafeHandles.SafeFileHandle CreateFile(string name,uint access,uint share,IntPtr sa,uint creation,uint flags,IntPtr template);
    [DllImport("kernel32.dll")] static extern bool GetConsoleScreenBufferInfo(Microsoft.Win32.SafeHandles.SafeFileHandle h,out Screen info);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern bool ReadConsoleOutputCharacter(Microsoft.Win32.SafeHandles.SafeFileHandle h,StringBuilder text,uint count,Coord start,out uint read);
    static string FarSuffix(IntPtr root,int length)
    {
        if(length<1 || length>12000 || root==IntPtr.Zero)return null;
        var name=new StringBuilder(128);
        Native.GetClassName(root,name,128);
        if(name.ToString()!="ConsoleWindowClass")return null;
        // A console HWND belongs to conhost. Read only the FAR console whose
        // window matches the foreground, and only the requested cells on one row.
        var list=Process.GetProcessesByName("Far");
        try{
            foreach(var process in list){
                if(!AttachConsole((uint)process.Id))continue;
                try{
                    if(GetConsoleWindow()!=root || Native.GetForegroundWindow()!=root)continue;
                    using(var h=CreateFile("CONOUT$",0x80000000,3,IntPtr.Zero,3,0,IntPtr.Zero)){
                        Screen info;
                        if(h.IsInvalid || !GetConsoleScreenBufferInfo(h,out info) || info.Cursor.X<length)return null;
                        var pos=info.Cursor;pos.X-=(short)length;
                        var text=new StringBuilder(length+1);uint read;
                        if(!ReadConsoleOutputCharacter(h,text,(uint)length,pos,out read) || read!=length)return null;
                        return text.ToString();
                    }
                }finally{FreeConsole();}
            }
        }finally{foreach(var p in list)p.Dispose();}
        return null;
    }
    void Decline(Verification state)
    {
        if(state==Verification.Protected){Reset();InvalidateField();Notice("В поле пароля исправление отключено.");}
        else if(state==Verification.Mismatch)Notice("Текст у курсора отличается от набранного. Замена отменена.");
        else Notice("Не удалось сверить текст в этом поле без буфера обмена. Замена отменена.");
    }
}
