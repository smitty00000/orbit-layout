using System;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;

static class HealthLog
{
    public static string Folder { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Orbit Layout"); } }
    public static string FileName { get { return Path.Combine(Folder,"OrbitLayout.log"); } }
    static readonly object gate=new object();
    static readonly int pid=Process.GetCurrentProcess().Id;
    public static void Write(string code)
    {
        try {
            lock(gate){
                Directory.CreateDirectory(Folder);
                var info=new FileInfo(FileName);
                if(info.Exists && info.Length>=262144){
                    File.Copy(FileName,FileName+".1",true);
                    File.WriteAllText(FileName,"");
                }
                File.AppendAllText(FileName, DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff zzz")+" "+UpdateService.CurrentTag+" pid="+pid+" "+code+Environment.NewLine);
            }
        }catch{}
    }
    // No exception messages, stack arguments, file paths, field data or keys.
    public static void Error(string stage,Exception ex)
    {
        try{
            var cause=ex.GetBaseException();if(cause!=ex){stage+=" "+ex.GetType().Name+" ->";ex=cause;}
            string line=stage+" "+ex.GetType().Name+" HRESULT=0x"+ex.HResult.ToString("X8");
            var frames=new StackTrace(ex,false).GetFrames();
            int count=0;
            if(frames!=null)foreach(var frame in frames){
                var method=frame.GetMethod();
                if(method==null || method.DeclaringType==null || method.Module.Assembly!=typeof(Orbit).Assembly)continue;
                line+=" "+method.DeclaringType.Name+"."+method.Name+"+"+frame.GetILOffset();
                if(++count==5)break;
            }
            Write(line);
        }catch{}
    }
    public static void Open(){
        try {Write("Открытие журнала");Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+FileName+"\""){UseShellExecute=false});}
        catch{MessageBox.Show(FileName,"Orbit Layout");}
    }
}

sealed class Recovery : IDisposable
{
    const int Limit=2;
    const string Prefix=@"Local\OrbitLayout-Watch-";
    EventWaitHandle stop,pause,conversion;
    public void MarkPaused(bool value){if(pause!=null){if(value)pause.Set();else pause.Reset();}}
    public void MarkConversion(bool value){if(conversion!=null){if(value)conversion.Set();else conversion.Reset();}}
    Process watcher;
    bool ended;
    public bool Armed {get;private set;}
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
    public static bool CanRetry(int attempts){return attempts>=0 && attempts<Limit;}
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr process,out uint code);
    static string Digest(string path){
        using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return Convert.ToBase64String(sha.ComputeHash(stream));
    }
    public bool Start(int attempts)
    {
        try{
            string token=Guid.NewGuid().ToString("N");
            stop=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+token);
            pause=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+token+"-pause");
            conversion=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+token+"-conversion");
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,Prefix+token+"-ready")){
                watcher=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--watch "+Process.GetCurrentProcess().Id+" "+token+" "+attempts){UseShellExecute=false,CreateNoWindow=true});
                if(!ready.WaitOne(4000)){HealthLog.Write("Нет подтверждения от наблюдателя");return false;}
            }
            Armed=true;return true;
        }catch(Exception ex){HealthLog.Error("Ошибка запуска наблюдателя",ex);return false;}
    }
    public void Stop(string reason)
    {
        if(ended)return;
        ended=true;
        if(stop!=null)stop.Set();
        HealthLog.Write("Штатное завершение: "+reason);
        try{if(watcher!=null)watcher.WaitForExit(1500);}catch{}
    }
    public void Dispose(){
        if(stop!=null)stop.Dispose();if(pause!=null)pause.Dispose();if(conversion!=null)conversion.Dispose();
        if(watcher!=null)watcher.Dispose();
    }
    sealed class ExitSignal : WaitHandle
    {
        // The enclosing Process owns the handle for the whole wait.
        public ExitSignal(IntPtr process){
            SafeWaitHandle=new Microsoft.Win32.SafeHandles.SafeWaitHandle(process,false);
        }
    }
    public static void Watch(string[] args)
    {
        int parentId,tries;Guid token;
        if(args.Length!=4 || !int.TryParse(args[1],out parentId) || !Guid.TryParseExact(args[2],"N",out token) ||
           !int.TryParse(args[3],out tries) || tries<0 || tries>Limit)return;
        try{
            string exe=Application.ExecutablePath;
            using(var parent=Process.GetProcessById(parentId))
            using(var pause=EventWaitHandle.OpenExisting(Prefix+token.ToString("N")+"-pause"))
            using(var conversion=EventWaitHandle.OpenExisting(Prefix+token.ToString("N")+"-conversion"))
            using(var stop=EventWaitHandle.OpenExisting(Prefix+token.ToString("N"))){
                if(parentId==Process.GetCurrentProcess().Id || parent.SessionId!=Process.GetCurrentProcess().SessionId ||
                   !String.Equals(parent.MainModule.FileName,exe,StringComparison.OrdinalIgnoreCase))return;
                IntPtr handle=parent.Handle;var hash=Digest(exe);
                var age=Stopwatch.StartNew();
                HealthLog.Write("Наблюдение за pid="+parentId);
                using(var ready=EventWaitHandle.OpenExisting(Prefix+token.ToString("N")+"-ready"))ready.Set();
                using(var exited=new ExitSignal(handle))
                    if(WaitHandle.WaitAny(new WaitHandle[]{stop,exited})==0)return;
                if(stop.WaitOne(0))return;
                uint exitCode;string code=GetExitCodeProcess(handle,out exitCode)?"0x"+exitCode.ToString("X8"):"?";HealthLog.Write("Неожиданное завершение pid="+parentId+" код="+code+" время работы (с)="+(long)age.Elapsed.TotalSeconds+(conversion.WaitOne(0)?" во время исправления":""));
                if(pause.WaitOne(0)){HealthLog.Write("Пауза: восстановление отключено");return;}
                if(age.Elapsed>=TimeSpan.FromMinutes(10))tries=0;
                if(!CanRetry(tries)){HealthLog.Write("Лимит восстановления исчерпан");return;}
                if(stop.WaitOne(1800) || GetSystemMetrics(0x2000)!=0)return;
                if(hash!=Digest(exe)){HealthLog.Write("Файл программы изменился, восстановление отменено");return;}
                HealthLog.Write("Восстановление "+(tries+1));
                using(var p=Process.Start(new ProcessStartInfo(exe,"--recovered "+(tries+1)){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(exe)})){}
            }
        }catch(Exception ex){HealthLog.Error("Наблюдатель",ex);}
    }
}


