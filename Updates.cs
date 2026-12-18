using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

sealed class ReleaseVersion : IComparable<ReleaseVersion>
{
    public Version Number; public int Beta; public string Tag;
    public static ReleaseVersion Parse(string tag){var m=Regex.Match(tag??"",@"^v?(\d{1,4})\.(\d{1,4})\.(\d{1,4})(?:-beta\.(\d{1,4}))?$");if(!m.Success)throw new InvalidDataException("Неподдерживаемый номер версии.");return new ReleaseVersion{Number=new Version(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value),int.Parse(m.Groups[3].Value)),Beta=m.Groups[4].Success?int.Parse(m.Groups[4].Value):int.MaxValue,Tag=tag};}
    public int CompareTo(ReleaseVersion other){int n=Number.CompareTo(other.Number);return n!=0?n:Beta.CompareTo(other.Beta);}
}
sealed class ReleaseInfo { public ReleaseVersion Version; public string ZipUrl,HashUrl,Digest,Name; }
static class UpdateSettings
{
    const string Key=@"Software\Orbit Layout";
    public static bool Enabled {get{try{using(var k=Registry.CurrentUser.OpenSubKey(Key))return k!=null && k.GetValue("CheckForUpdates") is int && (int)k.GetValue("CheckForUpdates")==1;}catch{return false;}}set{using(var k=Registry.CurrentUser.CreateSubKey(Key))k.SetValue("CheckForUpdates",value?1:0,RegistryValueKind.DWord);}}
}
static class UpdateService
{
    public const string Repository="https://github.com/smitty00000/orbit-layout";
    public const string ReleasesApi="https://api.github.com/repos/smitty00000/orbit-layout/releases?per_page=100";
    public static string CurrentTag {get{return ((AssemblyInformationalVersionAttribute)Attribute.GetCustomAttribute(typeof(Orbit).Assembly,typeof(AssemblyInformationalVersionAttribute))).InformationalVersion;}}
    static string Str(IDictionary<string,object> d,string key){object v;return d.TryGetValue(key,out v)?v as string:null;}
    static bool Flag(IDictionary<string,object> d,string key){object v;return d.TryGetValue(key,out v) && v is bool && (bool)v;}
    public static ReleaseInfo Select(string json,ReleaseVersion current,string exactTag)
    {
        var serializer=new JavaScriptSerializer{MaxJsonLength=2*1024*1024};var releases=serializer.DeserializeObject(json) as object[];if(releases==null)throw new InvalidDataException("Некорректный ответ GitHub.");ReleaseInfo best=null;
        foreach(var entry in releases){var r=entry as IDictionary<string,object>;if(r==null || Flag(r,"draft"))continue;string tag=Str(r,"tag_name");ReleaseVersion v;try{v=ReleaseVersion.Parse(tag);}catch(InvalidDataException){continue;}
            if(exactTag!=null && tag!=exactTag)continue;if(current!=null && v.CompareTo(current)<=0)continue;
            string name="OrbitLayout-"+tag.TrimStart('v')+"-windows.zip",zip=null,hash=null,digest=null;object assets;
            if(!r.TryGetValue("assets",out assets) || !(assets is object[]))continue;
            foreach(var item in (object[])assets){var a=item as IDictionary<string,object>;if(a==null || Str(a,"state")!="uploaded")continue;string n=Str(a,"name"),url=Str(a,"browser_download_url");
                if(n==name){if(zip!=null)throw new InvalidDataException("Повторяющийся файл релиза.");zip=url;digest=Str(a,"digest");}
                if(n==name+".sha256"){if(hash!=null)throw new InvalidDataException("Повторяющаяся контрольная сумма.");hash=url;}}
            if(zip==null || hash==null)continue;
            string prefix=Repository+"/releases/download/"+tag+"/";
            if(zip!=prefix+name || hash!=prefix+name+".sha256")throw new InvalidDataException("Неожиданный адрес файла релиза.");
            if(best==null || v.CompareTo(best.Version)>0)best=new ReleaseInfo{Version=v,Name=name,ZipUrl=zip,HashUrl=hash,Digest=digest};
        }return best;
    }
    static bool Allowed(Uri u){return u.Scheme=="https" && u.IsDefaultPort && string.IsNullOrEmpty(u.UserInfo) && (u.Host=="github.com" || u.Host=="api.github.com" || u.Host=="release-assets.githubusercontent.com" || u.Host=="objects.githubusercontent.com");}
    public static byte[] Download(string url,int limit,CancellationToken cancel)
    {return Download(url,limit,cancel,DateTime.UtcNow.AddSeconds(30));}
    internal static T RetryNetwork<T>(Func<int,T> attempt,DateTime deadline,CancellationToken cancel,Action<int> pause)
    {
        while(true){
            cancel.ThrowIfCancellationRequested();int remaining=(int)Math.Ceiling((deadline-DateTime.UtcNow).TotalMilliseconds);
            if(remaining<=0)throw new TimeoutException("За 30 секунд соединение не разрешено или сервер недоступен. Разрешите доступ в файрволе и повторите обновление.");
            try{return attempt(Math.Min(remaining,10000));}
            catch(WebException ex){
                cancel.ThrowIfCancellationRequested();
                bool transient=ex.Status==WebExceptionStatus.ConnectFailure || ex.Status==WebExceptionStatus.ConnectionClosed || ex.Status==WebExceptionStatus.Timeout || ex.Status==WebExceptionStatus.NameResolutionFailure || ex.Status==WebExceptionStatus.ProxyNameResolutionFailure || ex.Status==WebExceptionStatus.ReceiveFailure || ex.Status==WebExceptionStatus.SendFailure;
                if(!transient)throw;
                remaining=(int)Math.Ceiling((deadline-DateTime.UtcNow).TotalMilliseconds);if(remaining<=0)throw new TimeoutException("За 30 секунд соединение не разрешено или сервер недоступен. Разрешите доступ в файрволе и повторите обновление.",ex);
                pause(Math.Min(1000,remaining));
            }
        }
    }
    static byte[] Download(string url,int limit,CancellationToken cancel,DateTime deadline)
    {
        using(var budget=CancellationTokenSource.CreateLinkedTokenSource(cancel)){
            double left=(deadline-DateTime.UtcNow).TotalMilliseconds;if(left<=0)throw new TimeoutException("Истекло время ожидания доступа к GitHub (30 секунд).");budget.CancelAfter((int)Math.Min(int.MaxValue,Math.Ceiling(left)));
            try{return RetryNetwork(timeout=>DownloadOnce(url,limit,budget.Token,timeout),deadline,budget.Token,ms=>{if(budget.Token.WaitHandle.WaitOne(ms))budget.Token.ThrowIfCancellationRequested();});}
            catch(OperationCanceledException){cancel.ThrowIfCancellationRequested();throw new TimeoutException("Истекло время ожидания доступа к GitHub (30 секунд). Разрешите доступ в файрволе и повторите обновление.");}
        }
    }
    static byte[] DownloadOnce(string url,int limit,CancellationToken cancel,int timeout)
    {
        ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;Uri uri=new Uri(url);
        for(int hop=0;hop<6;hop++){
            if(!Allowed(uri))throw new InvalidDataException("Адрес загрузки не принадлежит GitHub.");cancel.ThrowIfCancellationRequested();
            var request=(HttpWebRequest)WebRequest.Create(uri);request.AllowAutoRedirect=false;request.Timeout=timeout;request.ReadWriteTimeout=timeout;request.UserAgent="OrbitLayout/"+CurrentTag;request.Accept="application/vnd.github+json";
            using(cancel.Register(()=>request.Abort()))using(var response=(HttpWebResponse)request.GetResponse()){
                int status=(int)response.StatusCode;if(status>=300 && status<400){string next=response.Headers["Location"];if(string.IsNullOrEmpty(next))throw new InvalidDataException("Пустое перенаправление.");uri=new Uri(uri,next);continue;}
                if(status!=200 || response.ContentLength>limit)throw new InvalidDataException("Неверный ответ или слишком большой файл.");
                using(var stream=response.GetResponseStream())using(var result=new MemoryStream()){
                    byte[] buffer=new byte[8192];int n;while((n=stream.Read(buffer,0,buffer.Length))>0){cancel.ThrowIfCancellationRequested();if(result.Length+n>limit)throw new InvalidDataException("Превышен размер загрузки.");result.Write(buffer,0,n);}return result.ToArray();}
            }
        }throw new InvalidDataException("Слишком много перенаправлений.");
    }
    public static ReleaseInfo Check(CancellationToken cancel){return Select(Encoding.UTF8.GetString(Download(ReleasesApi,2*1024*1024,cancel)),ReleaseVersion.Parse(CurrentTag),null);}
    public static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    public static void Verify(byte[] zip,string checksum,ReleaseInfo info)
    {
        var m=Regex.Match(checksum.Trim(),@"^([a-fA-F0-9]{64})\s+\*?([^\r\n]+)$");if(!m.Success || m.Groups[2].Value!=info.Name)throw new InvalidDataException("Некорректная контрольная сумма.");string actual=Hash(zip);
        if(!string.Equals(m.Groups[1].Value,actual,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Контрольная сумма ZIP не совпадает.");
        if(!string.IsNullOrEmpty(info.Digest) && !string.Equals(info.Digest,"sha256:"+actual,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Контрольная сумма GitHub не совпадает.");
    }
    public static byte[] ExtractExecutable(byte[] zip)
    {
        byte[] executable=null;long size=0;
        using(var stream=new MemoryStream(zip))using(var archive=new ZipArchive(stream,ZipArchiveMode.Read)){
            if(archive.Entries.Count>100)throw new InvalidDataException("Слишком много файлов в ZIP.");
            foreach(var entry in archive.Entries){string name=entry.FullName.Replace('\\','/');if(name.StartsWith("/") || name.Contains(":") || Array.IndexOf(name.Split('/'),"..")>=0)throw new InvalidDataException("Недопустимый путь в ZIP.");size+=entry.Length;if(size>20*1024*1024)throw new InvalidDataException("Слишком большой распакованный архив.");
                if(entry.Name=="OrbitLayout.exe"){
                    if(executable!=null || entry.Length>8*1024*1024)throw new InvalidDataException("Неоднозначный исполняемый файл.");
                    using(var input=entry.Open())using(var output=new MemoryStream()){byte[] buffer=new byte[8192];int read;while((read=input.Read(buffer,0,buffer.Length))>0){if(output.Length+read>8*1024*1024)throw new InvalidDataException("Слишком большой исполняемый файл.");output.Write(buffer,0,read);}executable=output.ToArray();}
                }
            }
        }if(executable==null || executable.Length<1024 || executable[0]!='M' || executable[1]!='Z')throw new InvalidDataException("В ZIP отсутствует OrbitLayout.exe.");return executable;
    }
    public static void ValidateExecutable(string path,ReleaseVersion expected){var v=FileVersionInfo.GetVersionInfo(path);if(v.ProductName!="Orbit Layout" || v.FileMajorPart!=expected.Number.Major || v.FileMinorPart!=expected.Number.Minor || v.FileBuildPart!=expected.Number.Build || v.ProductVersion!=expected.Tag.TrimStart('v'))throw new InvalidDataException("Версия программы внутри ZIP не соответствует релизу.");}
    // The package replaces only the self-contained executable. All settings and startup paths stay put.
    public static bool Install(byte[] zip,string target,ReleaseVersion version,Func<string,bool> health)
    {
        string incoming=target+".incoming-"+Guid.NewGuid().ToString("N"),backup=target+".previous.exe";bool replaced=false;
        try{File.WriteAllBytes(incoming,ExtractExecutable(zip));ValidateExecutable(incoming,version);File.Replace(incoming,target,backup);replaced=true;if(!health(target))throw new InvalidOperationException("Новая версия не подтвердила запуск.");return true;}
        catch{if(replaced)File.Copy(backup,target,true);throw;}
        finally{if(File.Exists(incoming))File.Delete(incoming);}
    }
    public static string Stage(ReleaseInfo info,CancellationToken cancel)
    {
        DateTime deadline=DateTime.UtcNow.AddSeconds(30);
        byte[] zip=Download(info.ZipUrl,8*1024*1024,cancel,deadline);string checksum=Encoding.UTF8.GetString(Download(info.HashUrl,4096,cancel,deadline));Verify(zip,checksum,info);
        string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".orbit-update-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        File.WriteAllBytes(Path.Combine(folder,"package.zip"),zip);File.Copy(Application.ExecutablePath,Path.Combine(folder,"OrbitLayout.Update.exe"));return folder;
    }
    public static void Apply(string[] args)
    {
        string stage=AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar),target=null;Process started=null;bool restart=false;
        try{
            if(args.Length!=3 || !Regex.IsMatch(Path.GetFileName(stage),@"^\.orbit-update-[a-f0-9]{32}$"))throw new InvalidOperationException("Неверная папка обновления.");
            target=Path.Combine(Directory.GetParent(stage).FullName,"OrbitLayout.exe");int pid;if(!int.TryParse(args[1],out pid))throw new InvalidOperationException("Неверный процесс.");
            ReleaseVersion version=ReleaseVersion.Parse(args[2]);if(version.CompareTo(ReleaseVersion.Parse(CurrentTag))<=0)throw new InvalidOperationException("Установка старой версии запрещена.");
            try{using(var previous=Process.GetProcessById(pid)){if(!string.Equals(previous.MainModule.FileName,target,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Другой путь процесса.");if(!previous.WaitForExit(30000))throw new InvalidOperationException("Orbit Layout ещё выполняет работу.");}}catch(ArgumentException){}
            restart=true;
            // Re-fetch metadata in the trusted helper instead of trusting command-line hashes.
            byte[] zip=AwaitFirewall((deadline,cancel)=>{
                var info=Select(Encoding.UTF8.GetString(Download(ReleasesApi,2*1024*1024,cancel,deadline)),null,args[2]);if(info==null)throw new InvalidDataException("Релиз больше недоступен.");
                string package=Path.Combine(stage,"package.zip");if(new FileInfo(package).Length>8*1024*1024)throw new InvalidDataException("Слишком большой ZIP.");
                byte[] bytes=File.ReadAllBytes(package);Verify(bytes,Encoding.UTF8.GetString(Download(info.HashUrl,4096,cancel,deadline)),info);return bytes;
            });
            string token=Path.GetFileName(stage).Substring(".orbit-update-".Length),ack=Path.Combine(stage,"healthy");
            Install(zip,target,version,path=>{
                bool healthy=false;try{
                started=Process.Start(new ProcessStartInfo(path,"--updated "+token){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path),CreateNoWindow=true});
                for(int i=0;i<150;i++){Thread.Sleep(100);if(started.HasExited)break;if(File.Exists(ack) && File.ReadAllText(ack)==version.Tag.TrimStart('v')){Thread.Sleep(2000);if(!started.HasExited){healthy=true;return true;}break;}}
                return false;
                }finally{if(!healthy && started!=null && !started.HasExited){started.Kill();started.WaitForExit(5000);}}
            });
            File.WriteAllText(Path.Combine(stage,"result.txt"),"Updated to "+version.Tag,Encoding.UTF8);
        }catch(Exception ex){
            if(restart && target!=null)try{Process.Start(new ProcessStartInfo(target){UseShellExecute=true,WorkingDirectory=Path.GetDirectoryName(target)});}catch{}
            try{File.WriteAllText(Path.Combine(stage,"result.txt"),ex.Message,Encoding.UTF8);}catch{}
            MessageBox.Show("Обновление не установлено. Предыдущая версия сохранена.\n\n"+ex.Message,"Orbit Layout — обновление");Environment.ExitCode=1;
        }
    }
    static T AwaitFirewall<T>(Func<DateTime,CancellationToken,T> operation)
    {
        T result=default(T);Exception error=null;bool completed=false;DateTime deadline=DateTime.UtcNow.AddSeconds(30);
        using(var cancel=new CancellationTokenSource())using(var form=new Form())using(var message=new Label())using(var stop=new Button())using(var timer=new System.Windows.Forms.Timer()){
            form.Text="Orbit Layout — ожидание доступа";form.ClientSize=new Size(530,170);form.StartPosition=FormStartPosition.CenterScreen;form.FormBorderStyle=FormBorderStyle.FixedDialog;form.MinimizeBox=false;form.MaximizeBox=false;
            message.SetBounds(20,20,490,95);stop.Text="Отмена";stop.SetBounds(390,125,120,30);stop.Click+=(s,e)=>cancel.Cancel();
            Action refresh=()=>{message.Text="Устанавливаю обновление. Ожидаю соединение с GitHub.\nЕсли файрвол запросил доступ — разрешите его.\n\nОсталось: "+Math.Max(0,(int)Math.Ceiling((deadline-DateTime.UtcNow).TotalSeconds))+" сек. Повторные попытки выполняются автоматически.";};refresh();
            timer.Interval=200;timer.Tick+=(s,e)=>{refresh();if(DateTime.UtcNow>=deadline)cancel.Cancel();};
            form.FormClosing+=(s,e)=>{if(!completed){e.Cancel=true;cancel.Cancel();stop.Enabled=false;}};
            form.Shown+=async(s,e)=>{timer.Start();try{result=await Task.Run(()=>operation(deadline,cancel.Token));}catch(Exception ex){error=ex;}finally{completed=true;timer.Stop();form.Close();}};
            form.Controls.AddRange(new Control[]{message,stop});form.ShowDialog();
        }
        if(error is OperationCanceledException){if(DateTime.UtcNow>=deadline)throw new TimeoutException("Истекло время ожидания доступа к GitHub (30 секунд). Разрешите доступ в файрволе и повторите обновление.");throw new OperationCanceledException("Обновление отменено пользователем.");}
        if(error!=null)throw error;return result;
    }
    public static void Acknowledge(string token){if(!Regex.IsMatch(token??"",@"^[a-f0-9]{32}$"))return;string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".orbit-update-"+token);if(Directory.Exists(folder))File.WriteAllText(Path.Combine(folder,"healthy"),CurrentTag);}
}

sealed partial class Orbit
{
    readonly System.Windows.Forms.Timer updateTimer=new System.Windows.Forms.Timer();
    CancellationTokenSource updateCancel;bool checkingUpdate,installingUpdate,updateDialogOpen;DateTime nextUpdate=DateTime.UtcNow.AddSeconds(15);
    ReleaseInfo availableUpdate;string updateStatus="Автоматическая проверка выключена.";
    void StartUpdates(){updateTimer.Interval=15000;updateTimer.Tick+=async(s,e)=>{updateTimer.Interval=60000;if(DateTime.UtcNow>=nextUpdate && UpdateSettings.Enabled)await CheckUpdates(false);};updateTimer.Start();tray.BalloonTipClicked+=(s,e)=>{if(availableUpdate!=null)ShowUpdates();};}
    async Task CheckUpdates(bool manual)
    {
        if(checkingUpdate || installingUpdate)return;if(!UpdateSettings.Enabled){updateStatus="Разрешите проверку в Preferences.";return;}
        checkingUpdate=true;nextUpdate=DateTime.UtcNow.AddDays(1);updateCancel=new CancellationTokenSource();updateStatus="Проверяю GitHub…";
        try{var info=await Task.Run(()=>UpdateService.Check(updateCancel.Token));if(!UpdateSettings.Enabled || IsDisposed)return;availableUpdate=info;updateStatus=info==null?"Установлена актуальная версия.":"Доступна версия "+info.Version.Tag;
            if(info!=null && !manual)tray.ShowBalloonTip(6000,"Orbit Layout — обновление",updateStatus+". Нажмите, чтобы открыть окно обновления.",ToolTipIcon.Info);
        }catch(Exception){if(!IsDisposed)updateStatus=UpdateSettings.Enabled?"Не удалось проверить GitHub. Повторите позже.":"Автоматическая проверка выключена.";}
        finally{checkingUpdate=false;if(updateCancel!=null){updateCancel.Dispose();updateCancel=null;}}
    }
    void StopUpdates(){updateTimer.Stop();updateTimer.Dispose();if(updateCancel!=null)updateCancel.Cancel();}
    void ShowUpdates()
    {
        if(updateDialogOpen)return;updateDialogOpen=true;Reset();
        try{using(var dialog=new Form())using(var status=new Label())using(var check=new Button())using(var install=new Button())using(var close=new Button())using(var refreshTimer=new System.Windows.Forms.Timer()){
            dialog.Text="Orbit Layout — обновления";dialog.ClientSize=new Size(560,230);dialog.StartPosition=FormStartPosition.CenterScreen;dialog.FormBorderStyle=FormBorderStyle.FixedDialog;dialog.MaximizeBox=false;dialog.MinimizeBox=false;
            status.SetBounds(20,20,520,125);status.Text=updateStatus+"\n\nТекущая версия: "+UpdateService.CurrentTag+"\nИсточник: GitHub / smitty00000 / orbit-layout\nНовая версия устанавливается только по кнопке «Обновить».";
            check.Text="Проверить";check.SetBounds(20,175,120,32);install.Text="Обновить";install.SetBounds(150,175,120,32);close.Text="Закрыть";close.SetBounds(420,175,120,32);close.DialogResult=DialogResult.Cancel;dialog.CancelButton=close;
            Action refresh=()=>{status.Text=updateStatus+"\n\nТекущая версия: "+UpdateService.CurrentTag+"\nИсточник: GitHub / smitty00000 / orbit-layout\nПосле установки программа перезапустится. Предыдущая версия сохранится.";check.Enabled=UpdateSettings.Enabled && !checkingUpdate && !installingUpdate;install.Enabled=availableUpdate!=null && UpdateSettings.Enabled && !checkingUpdate && !installingUpdate;};refresh();
            check.Click+=async(s,e)=>{check.Enabled=false;install.Enabled=false;status.Text="Проверяю GitHub…";await CheckUpdates(true);if(!dialog.IsDisposed)refresh();};
            install.Click+=async(s,e)=>{
                if(busy){status.Text="Дождитесь завершения исправления текста и нажмите ещё раз.";return;}
                if(availableUpdate==null || !UpdateSettings.Enabled || checkingUpdate || installingUpdate)return;
                installingUpdate=true;bool wasPaused=paused;paused=true;Reset();check.Enabled=false;install.Enabled=false;close.Enabled=false;dialog.ControlBox=false;status.Text="Загружаю и проверяю обновление…\nЕсли файрвол запросил доступ — разрешите его.\nОжидание соединения и повторные попытки — до 30 секунд.";
                try{var info=availableUpdate;string folder=await Task.Run(()=>UpdateService.Stage(info,CancellationToken.None));
                    var helper=Process.Start(new ProcessStartInfo(Path.Combine(folder,"OrbitLayout.Update.exe"),"--apply-update "+Process.GetCurrentProcess().Id+" "+info.Version.Tag){UseShellExecute=false,WorkingDirectory=folder,CreateNoWindow=true});if(helper==null)throw new InvalidOperationException("Не удалось запустить установку.");dialog.Close();Quit("Обновление");
                }catch(UnauthorizedAccessException){updateStatus="Нет права записи в папку программы. Перезапустите Orbit Layout от администратора через меню трея и повторите обновление.";}
                catch(Exception ex){updateStatus="Обновление не установлено: "+ex.Message;}
                finally{installingUpdate=false;paused=wasPaused;if(!dialog.IsDisposed){close.Enabled=true;dialog.ControlBox=true;refresh();}}
            };
            refreshTimer.Interval=250;refreshTimer.Tick+=(s,e)=>{if(!installingUpdate)refresh();};refreshTimer.Start();
            dialog.Controls.AddRange(new Control[]{status,check,install,close});dialog.ShowDialog();
        }}finally{updateDialogOpen=false;}
    }
}
