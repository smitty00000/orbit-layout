using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

[assembly: System.Reflection.AssemblyVersion("1.5.4.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.5.4.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.5.4-beta.1")]

[assembly: System.Reflection.AssemblyProduct("Orbit Layout")]
// Eager native clipboard ownership. No IDataObject or OleFlushClipboard.
sealed class ClipboardSnapshot : IDisposable
{
    internal readonly List<KeyValuePair<uint,IntPtr>> Items=new List<KeyValuePair<uint,IntPtr>>();
    public void Dispose(){foreach(var item in Items)RawClipboard.Free(item.Key,item.Value);Items.Clear();}
    public void Restore(IntPtr owner,uint expected){RawClipboard.Restore(this,owner,expected);}
}
static class RawClipboard
{
    [DllImport("user32.dll",SetLastError=true)] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll",SetLastError=true)] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern uint EnumClipboardFormats(uint previous);
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetClipboardData(uint format,IntPtr data);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClipboardFormatName(uint format,StringBuilder name,int size);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags,UIntPtr bytes);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr handle);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr handle);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr handle);
    [DllImport("ole32.dll")] static extern IntPtr OleDuplicateData(IntPtr handle,uint format,uint flags);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr handle);
    [DllImport("gdi32.dll")] static extern bool DeleteEnhMetaFile(IntPtr handle);
    [DllImport("gdi32.dll")] static extern bool DeleteMetaFile(IntPtr handle);
    [StructLayout(LayoutKind.Sequential)] struct MetaPicture {public int mode,x,y;public IntPtr metafile;}
    static void Open(IntPtr owner){for(int i=0;i<8;i++){if(OpenClipboard(owner))return;Thread.Sleep(15);}throw new InvalidOperationException("Буфер обмена занят другой программой.");}
    static bool Infrastructure(uint format){if(format<0xC000)return false;var name=new StringBuilder(256);GetClipboardFormatName(format,name,256);return name.ToString()=="DataObject" || name.ToString()=="Ole Private Data";}
    internal static void Free(uint format,IntPtr handle){if(handle==IntPtr.Zero)return;if(format==2 || format==9 || format==0x82)DeleteObject(handle);else if(format==14 || format==0x8E)DeleteEnhMetaFile(handle);else {if(format==3 || format==0x83){var p=GlobalLock(handle);if(p!=IntPtr.Zero){try{DeleteMetaFile(((MetaPicture)Marshal.PtrToStructure(p,typeof(MetaPicture))).metafile);}finally{GlobalUnlock(handle);}}}GlobalFree(handle);}}
    public static ClipboardSnapshot Capture(IntPtr owner)
    {
        var result=new ClipboardSnapshot();Open(owner);
        try{uint format=0;while((format=EnumClipboardFormats(format))!=0){if(Infrastructure(format))continue;if(format==0x80 || (format>=0x300 && format<=0x3ff))throw new InvalidOperationException("Формат буфера требует участия исходной программы. Исправление отменено; буфер не изменён.");var source=GetClipboardData(format);if(source==IntPtr.Zero)throw new InvalidOperationException("Исходная программа не предоставила данные буфера.");var copy=OleDuplicateData(source,format,2);if(copy==IntPtr.Zero)throw new InvalidOperationException("Не удалось сохранить формат буфера "+format+". Исправление отменено.");result.Items.Add(new KeyValuePair<uint,IntPtr>(format,copy));}return result;}
        catch{result.Dispose();throw;}finally{CloseClipboard();}
    }
    public static void Restore(ClipboardSnapshot saved,IntPtr owner,uint expected)
    {
        Open(owner);try{if(GetClipboardSequenceNumber()!=expected)return;
            // Duplicate first, before emptying, so the snapshot remains reusable after a failed attempt.
            var copies=new List<KeyValuePair<uint,IntPtr>>();try{foreach(var item in saved.Items){var copy=OleDuplicateData(item.Value,item.Key,2);if(copy==IntPtr.Zero)throw new InvalidOperationException("Не удалось подготовить восстановление буфера.");copies.Add(new KeyValuePair<uint,IntPtr>(item.Key,copy));}
                if(!EmptyClipboard())throw new InvalidOperationException("Не удалось восстановить буфер.");
                for(int i=0;i<copies.Count;i++){var item=copies[i];if(SetClipboardData(item.Key,item.Value)==IntPtr.Zero)throw new InvalidOperationException("Не удалось восстановить формат буфера "+item.Key);copies[i]=new KeyValuePair<uint,IntPtr>(item.Key,IntPtr.Zero);}
            }finally{foreach(var item in copies)Free(item.Key,item.Value);}
        }finally{CloseClipboard();}
    }
    public static void SetText(string text,IntPtr owner)
    {
        byte[] bytes=Encoding.Unicode.GetBytes(text+"\0");IntPtr memory=GlobalAlloc(2,new UIntPtr((uint)bytes.Length));if(memory==IntPtr.Zero)throw new OutOfMemoryException();
        try{var data=GlobalLock(memory);if(data==IntPtr.Zero)throw new OutOfMemoryException();try{Marshal.Copy(bytes,0,data,bytes.Length);}finally{GlobalUnlock(memory);}Open(owner);try{if(!EmptyClipboard() || SetClipboardData(13,memory)==IntPtr.Zero)throw new InvalidOperationException("Не удалось записать текст в буфер.");memory=IntPtr.Zero;}finally{CloseClipboard();}}
        finally{if(memory!=IntPtr.Zero)GlobalFree(memory);}
    }
    public static string GetText(IntPtr owner){Open(owner);try{var handle=GetClipboardData(13);if(handle==IntPtr.Zero)return "";var data=GlobalLock(handle);if(data==IntPtr.Zero)return "";try{return Marshal.PtrToStringUni(data)??"";}finally{GlobalUnlock(handle);}}finally{CloseClipboard();}}
}




