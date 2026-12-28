using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
using System.Windows.Automation;
using System.Windows.Forms;
using Microsoft.Win32;

static class Native
{
    public delegate IntPtr Hook(int code, IntPtr w, IntPtr l);
    public delegate void FocusEvent(IntPtr hook,uint kind,IntPtr hwnd,int obj,int child,uint thread,uint time);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,FocusEvent callback,uint process,uint thread,uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
    [StructLayout(LayoutKind.Sequential)] public struct Key { public uint vk, scan, flags, time; public UIntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct Gui { public int size; public uint flags; public IntPtr active, focus, capture, menu, move, caret; public int left, top, right, bottom; }
    [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public UNION u; }
    [StructLayout(LayoutKind.Explicit)] public struct UNION { [FieldOffset(0)] public KI key; [FieldOffset(0)] public MI mouse; }
    [StructLayout(LayoutKind.Sequential)] public struct KI { public ushort vk, scan; public uint flags, time; public UIntPtr extra; }
    [StructLayout(LayoutKind.Sequential)] public struct MI { public int x,y; public uint data,flags,time; public UIntPtr extra; }
    [DllImport("user32.dll",SetLastError=true)] public static extern IntPtr SetWindowsHookEx(int id, Hook hook, IntPtr module, uint thread);
    [DllImport("user32.dll",SetLastError=true)] public static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr h,int c,IntPtr w,IntPtr l);
    [DllImport("kernel32.dll", CharSet=CharSet.Auto)] public static extern IntPtr GetModuleHandle(string s);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr w);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr w,int command);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr w, out uint p);
    [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint t, ref Gui g);
    [DllImport("user32.dll")] public static extern IntPtr GetKeyboardLayout(uint t);
    [DllImport("user32.dll")] public static extern int GetKeyboardLayoutList(int size,[Out] IntPtr[] layouts);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern IntPtr LoadKeyboardLayout(string id, uint flags);
    [DllImport("user32.dll")] public static extern short GetKeyState(int k);
    [DllImport("user32.dll")] public static extern uint MapVirtualKeyEx(uint k,uint type,IntPtr layout);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int ToUnicodeEx(uint vk,uint scan,byte[] state,StringBuilder b,int size,uint flags,IntPtr layout);
    [DllImport("user32.dll")] public static extern uint SendInput(uint n,INPUT[] items,int size);
    [DllImport("user32.dll")] public static extern bool PostMessage(IntPtr w,uint msg,IntPtr a,IntPtr b);
    [DllImport("user32.dll", CharSet=CharSet.Auto)] public static extern int GetClassName(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr w,StringBuilder s,int n);
    [DllImport("user32.dll", EntryPoint="GetWindowLongW")] public static extern int GetWindowLong(IntPtr w,int index);
    public static readonly UIntPtr Marker = new UIntPtr(0x4F524254);
    public static void Send(List<INPUT> items) { if(SendInput((uint)items.Count,items.ToArray(),Marshal.SizeOf(typeof(INPUT))) != items.Count) throw new InvalidOperationException("Windows заблокировала отправку клавиш. Возможно, окно запущено от администратора."); }
    public static void Add(List<INPUT> a,int vk,bool up) { bool extended=(vk>=0x21 && vk<=0x28)||vk==0x2D||vk==0x2E||vk==0xA3||vk==0xA5; a.Add(new INPUT { type=1,u=new UNION { key=new KI { vk=(ushort)vk, flags=(uint)((up?2:0)|(extended?1:0)),extra=Marker } } }); }
    public static void Chord(int modifier,int key) { var a=new List<INPUT>(); Add(a,modifier,false); Add(a,key,false); Add(a,key,true); Add(a,modifier,true); Send(a); }
    public static void SelectLeft(int count) { var a=new List<INPUT>(); Add(a,0x10,false); for(int i=0;i<count;i++){Add(a,0x25,false);Add(a,0x25,true);} Add(a,0x10,true); Send(a); }
    public static void Tap(int key) { var a=new List<INPUT>(); Add(a,key,false);Add(a,key,true);Send(a); }
    public static void TypeUnicode(string text,int erase=0){var a=new List<INPUT>();for(int i=0;i<erase;i++){Add(a,8,false);Add(a,8,true);}foreach(char c in text)for(int i=0;i<2;i++)a.Add(new INPUT{type=1,u=new UNION{key=new KI{scan=c,flags=(uint)(4|(i==1?2:0)),extra=Marker}}});Send(a);}
}

sealed class Segment
{
    public string Text="";
    public void Clear() { Text=""; }
    public void Append(string s) { Text+=s; if(Text.Length>12000) Clear(); }
    public void Backspace() { if(Text.Length>0) Text=Text.Substring(0,Text.Length-1); }
}

static class StartupConfig
{
    public static string Sid {get {using(var id=System.Security.Principal.WindowsIdentity.GetCurrent())return id.User.Value;}}
    public static string TaskName {get{return "OrbitLayout-"+Sid;}}
    public static dynamic Service(){dynamic service=Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service",true));service.Connect();return service;}
    public static dynamic Find(dynamic folder,string name){try{return folder.GetTask(name);}catch(FileNotFoundException){return null;}catch(COMException ex){if((uint)ex.ErrorCode==0x80070002 || (uint)ex.ErrorCode==0x8004130F)return null;throw;}}
    public static bool HasTask(){dynamic service=Service();return Find(service.GetFolder("\\"),TaskName)!=null;}
    public static string Mode(){dynamic service=Service();dynamic task=Find(service.GetFolder("\\"),TaskName);if(task!=null && task.Enabled)return task.Definition.Principal.RunLevel==1?"elevated":"normal";using(var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))return key!=null && key.GetValue("OrbitLayout")!=null?"normal":"off";}
    public static void Register(dynamic service,string name,string executable)
    {
        dynamic task=service.NewTask(0);task.RegistrationInfo.Description="Orbit Layout — исправление раскладки; запуск при входе текущего пользователя.";
        task.Principal.UserId=Sid;task.Principal.LogonType=3;task.Principal.RunLevel=1;
        dynamic trigger=task.Triggers.Create(9);trigger.UserId=Sid;trigger.Enabled=true;trigger.Delay="PT3S";
        task.Settings.Enabled=true;task.Settings.AllowDemandStart=true;task.Settings.DisallowStartIfOnBatteries=false;task.Settings.StopIfGoingOnBatteries=false;task.Settings.ExecutionTimeLimit="PT0S";task.Settings.MultipleInstances=2;task.Settings.StartWhenAvailable=true;
        dynamic action=task.Actions.Create(0);action.Path=executable;action.WorkingDirectory=Path.GetDirectoryName(executable);action.Arguments="";
        service.GetFolder("\\").RegisterTaskDefinition(name,task,6,Sid,null,3,null);
    }
    public static void Apply(string mode,string executable)
    {
        if(mode!="off" && mode!="normal" && mode!="elevated")throw new ArgumentException("Неверный режим автозагрузки.");
        dynamic service=Service();dynamic folder=service.GetFolder("\\");dynamic previous=Find(folder,TaskName);string oldXml=previous==null?null:(string)previous.Xml;
        using(var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run")){
            object oldRun=key.GetValue("OrbitLayout");
            try{
                if(mode=="elevated")Register(service,TaskName,executable);else if(previous!=null)folder.DeleteTask(TaskName,0);
                if(mode=="normal")key.SetValue("OrbitLayout","\""+executable+"\"");else key.DeleteValue("OrbitLayout",false);
            }catch{
                try{if(oldXml!=null)folder.RegisterTask(TaskName,oldXml,6,Sid,null,3,null);else if(Find(folder,TaskName)!=null)folder.DeleteTask(TaskName,0);if(oldRun==null)key.DeleteValue("OrbitLayout",false);else key.SetValue("OrbitLayout",oldRun);}catch{}
                throw;
            }
        }
    }
}

sealed partial class Orbit : Form
{
    readonly NotifyIcon tray = new NotifyIcon();
    readonly Segment segment = new Segment();
    readonly System.Windows.Forms.Timer fieldTimer = new System.Windows.Forms.Timer();
    readonly Dictionary<long,Dictionary<char,char>> maps = new Dictionary<long,Dictionary<char,char>>();
    Native.Hook keyboard,mouse;
    IntPtr kh,mh,window,focus,layout,preferredFarLayout;
    readonly IntPtr russian=Native.LoadKeyboardLayout("00000419",0), english=Native.LoadKeyboardLayout("00000409",0);
    bool paused,busy,interrupted,passwordChecking,remoteInput;
    enum FieldState { Unknown, Plain, Protected }
    FieldState fieldState;
    static int probes;
    internal static bool RemoteEnabled {
        get { try {return Equals(Registry.GetValue(@"HKEY_CURRENT_USER\Software\Orbit Layout","RemoteInput",0),1);} catch {return false;} }
        set { Registry.SetValue(@"HKEY_CURRENT_USER\Software\Orbit Layout","RemoteInput",value?1:0,RegistryValueKind.DWord); }
    }
    internal static bool IgnoreInput(Native.Key key,bool allowRemote,bool converting)
    {
        const uint Injected=0x10, LowerIntegrity=0x02;
        if(key.extra==Native.Marker || (key.flags&LowerIntegrity)!=0)return true;
        return (key.flags&Injected)!=0 && (!allowRemote || converting);
    }
    int contextVersion;
    int lastPasswordCheck;
    bool fieldPending, retryField, inputEventsStarted;
    Native.FocusEvent focusCallback;
    IntPtr focusHook,foregroundHook;
    readonly System.Windows.Forms.Timer renewTimer=new System.Windows.Forms.Timer();
    int taps; long lastTap,shiftDown;
    bool shiftUsed,rightShiftHeld;
    readonly bool integration;
    public string LastError="";
    public string LastNotice="";
    public int Conversions;
    public string LastReset="";
    static Recovery recovery;
    string quitReason;
    void Quit(string reason){quitReason=reason;Close();}
    protected override void OnFormClosing(FormClosingEventArgs e){
        base.OnFormClosing(e);
        if(!e.Cancel && recovery!=null)recovery.Stop(quitReason??e.CloseReason.ToString());
    }
    public Orbit(bool test)
    {
        integration=test; ShowInTaskbar=false; FormBorderStyle=FormBorderStyle.FixedToolWindow; Opacity=0; Width=0;Height=0;if(test)return;
        remoteInput=RemoteEnabled;
        var menu=new ContextMenuStrip();
        var pause=new ToolStripMenuItem("Приостановить"); pause.CheckOnClick=true; pause.CheckedChanged+=(s,e)=>{SetPaused(pause.Checked);}; menu.Items.Add(pause);
        menu.Items.Add("Preferences / Настройки…",null,(s,e)=>Preferences());
        menu.Items.Add("Обновления…",null,(s,e)=>ShowUpdates());
        if(!Elevated())menu.Items.Add("Перезапустить от администратора…",null,(s,e)=>RestartElevated());
        menu.Items.Add("Как пользоваться",null,(s,e)=> MessageBox.Show("Три коротких нажатия правого Shift: русский ↔ английский; румынский → русский.\n\nИсправляется непрерывный фрагмент, набранный после последнего перехода в поле. Пробелы и знаки препинания входят в него. После исправления можно продолжать печатать и исправить фрагмент ещё раз.\n\nЩелчок, навигация, Enter, сочетания Ctrl/Alt, вставка и смена поля сбрасывают фрагмент. Обычный Backspace учитывается. Уже существующий текст не захватывается.\n\nИсправление не использует буфер обмена. Если сверить текст напрямую не удаётся, замена отменяется. Перед заменой программа проверяет выделенный текст. Защищённые поля пропускаются, если Windows сообщает, что это пароль.\n\nВыход полностью прекращает наблюдение за клавиатурой. Набранный текст не записывается на диск и не передаётся в сеть. Проверка обновлений обращается к GitHub только с вашего разрешения.","Orbit Layout"));
        menu.Items.Add("Восстановить обработку клавиш",null,(s,e)=>{
            if(busy || installingUpdate){Notice("Дождитесь завершения текущей операции.");return;}
            if(RenewInput(true))Notice(paused?"Обработка восстановлена. Снимите паузу в меню.":"Обработка восстановлена. Наберите пробное слово заново.");
            else Notice("Не удалось восстановить обработку. Подробности в журнале.");
        });
        menu.Items.Add("Открыть журнал",null,(s,e)=>HealthLog.Open());
        menu.Items.Add("Выход",null,(s,e)=>Quit("Выход из трея"));tray.ContextMenuStrip=menu;Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.Icon=Icon;tray.Text="Orbit Layout — правый Shift × 3";tray.Visible=!test;
        keyboard=Keyboard;mouse=Mouse;
        if(!RenewInput(false))throw new InvalidOperationException("Не удалось включить обработку клавиатуры и мыши.");
        StartInputEvents();StartUpdates();
        Shown+=(s,e)=>Hide();
        if(!test)tray.ShowBalloonTip(3500,"Orbit Layout работает","Для исправления нажмите правый Shift три раза. Меню — правой кнопкой по значку.",ToolTipIcon.Info);
    }
    void StartInputEvents()
    {
        // Out-of-context events are delivered on the message loop. Never ask
        // UI Automation for the focused element inside an input callback.
        focusCallback=FocusChanged;
        focusHook=Native.SetWinEventHook(0x8005,0x8005,IntPtr.Zero,focusCallback,0,0,2); // EVENT_OBJECT_FOCUS
        foregroundHook=Native.SetWinEventHook(3,3,IntPtr.Zero,focusCallback,0,0,2); // EVENT_SYSTEM_FOREGROUND
        if(focusHook==IntPtr.Zero || foregroundHook==IntPtr.Zero)
            HealthLog.Write("Не все уведомления фокуса доступны. Проверка при вводе.");
        fieldTimer.Interval=120;
        fieldTimer.Tick+=(s,e)=>{fieldTimer.Stop();CheckPendingField();};
        renewTimer.Interval=30000;
        renewTimer.Tick+=(s,e)=>{
            MonitorInput(Environment.TickCount);
            renewTimer.Interval=pendingRenew?2000:30000;
        };
        renewTimer.Start();
        inputEventsStarted=true;
        InvalidateField();
    }
    void SetPaused(bool value)
    {
        paused=value;
        if(recovery!=null)recovery.MarkPaused(paused);
        Reset();InvalidateField();rightShiftHeld=false;shiftUsed=false;
        if(paused){fieldTimer.Stop();renewTimer.Stop();}
        else {pendingRenew=true;renewTimer.Interval=2000;renewTimer.Start();}
        tray.Text=paused?"Orbit Layout — пауза":"Orbit Layout — правый Shift × 3";
    }
    void FocusChanged(IntPtr hook,uint kind,IntPtr hwnd,int obj,int child,uint thread,uint time)
    {
        if(paused || busy || IsDisposed || hwnd==IntPtr.Zero)return;
        uint source,active;
        Native.GetWindowThreadProcessId(hwnd,out source);
        Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out active);
        if(source==0 || source!=active)return;
        Reset();InvalidateField();
    }
    void ScheduleField()
    {
        // Coalesce keystrokes and focus changes. There is no idle field timer.
        if(!fieldPending || paused || passwordChecking || IsDisposed || fieldTimer.Enabled || !inputEventsStarted)return;
        fieldTimer.Interval=120;
        fieldTimer.Start();
    }
    void CheckPendingField()
    {
        if(!fieldPending || paused || passwordChecking || IsDisposed || installingUpdate)return;
        if(busy){ScheduleField();return;}
        if(Native.GetForegroundWindow()==IntPtr.Zero){fieldPending=false;return;}
        RefreshContext();
        fieldTimer.Stop(); // Context changes during RefreshContext are covered by this request.
        if(!fieldPending)return;
        int delay=retryField?800:400;
        uint elapsed=unchecked((uint)(Environment.TickCount-lastPasswordCheck));
        if(elapsed<(uint)delay){
            fieldTimer.Interval=Math.Max(20,delay-(int)elapsed);
            fieldTimer.Start();
            return;
        }
        fieldPending=false;
        CheckPasswordAsync();
    }
    int lastRenew,lastPoll,lastKeyEvent;
    bool pendingRenew;
    void MonitorInput(int now)
    {
        if(Due(now,lastPoll,renewTimer.Interval+1100))pendingRenew=true;
        lastPoll=now;
        if(busy || paused || installingUpdate || IsDisposed)return;
        // An invalidated hook cannot report its own failure. Renew quiet bindings
        // periodically and after UI stalls, never halfway through a correction.
        if(!pendingRenew && !Due(now,lastRenew,29900))return;
        pendingRenew=true;
        if(!Due(now,lastKeyEvent,1400) || !Due(now,lastRenew,2000))return;
        RenewInput(false);
    }
    bool RenewInput(bool manual)
    {
        lastRenew=lastPoll=Environment.TickCount;pendingRenew=false;
        IntPtr module=Native.GetModuleHandle(null);
        IntPtr newKeyboard=Native.SetWindowsHookEx(13,keyboard,module,0);
        if(newKeyboard==IntPtr.Zero){
            HealthLog.Write("Ошибка подключения клавиатуры "+Marshal.GetLastWin32Error());return false;
        }
        IntPtr newMouse=Native.SetWindowsHookEx(14,mouse,module,0);
        if(newMouse==IntPtr.Zero){
            int error=Marshal.GetLastWin32Error();Native.UnhookWindowsHookEx(newKeyboard);
            HealthLog.Write("Ошибка подключения мыши "+error);return false;
        }
        IntPtr oldKeyboard=kh,oldMouse=mh;
        kh=newKeyboard;mh=newMouse;
        int ke=0,me=0;
        if(oldKeyboard!=IntPtr.Zero && !Native.UnhookWindowsHookEx(oldKeyboard))ke=Marshal.GetLastWin32Error();
        if(oldMouse!=IntPtr.Zero && !Native.UnhookWindowsHookEx(oldMouse))me=Marshal.GetLastWin32Error();
        if(manual || ke!=0 || me!=0){
            Reset();InvalidateField();rightShiftHeld=false;shiftUsed=false;
            HealthLog.Write((manual?"Ручное":"Автоматическое")+" переподключение ввода. Клавиатура="+ke+" мышь="+me);
        }
        return true;
    }
    static bool Elevated(){using(var identity=System.Security.Principal.WindowsIdentity.GetCurrent())return new System.Security.Principal.WindowsPrincipal(identity).IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);}
    void RestartElevated(){try{Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--wait-for-exit "+Process.GetCurrentProcess().Id){UseShellExecute=true,Verb="runas"});Quit("Перезапуск от администратора");}catch(System.ComponentModel.Win32Exception ex){if(ex.NativeErrorCode!=1223)MessageBox.Show(ex.Message,"Orbit Layout");}}
    static bool IsFar(IntPtr w){var title=new StringBuilder(1024);Native.GetWindowText(w,title,title.Capacity);return Regex.IsMatch(title.ToString(),@"\bFar(?:\s+(?:Manager|\d)|-Test\b)",RegexOptions.IgnoreCase);}
    void Preferences()
    {
        Reset();
        using(var settings=new Form())using(var startup=new CheckBox())using(var admin=new CheckBox())using(var updates=new CheckBox())using(var apply=new Button())using(var close=new Button())using(var note=new Label())using(var updateHint=new Label())using(var about=new GroupBox())using(var credits=new Label())using(var updateButton=new Button())using(var github=new LinkLabel()){
            settings.Text="Orbit Layout "+UpdateService.CurrentTag+" — Preferences";settings.ClientSize=new Size(610,570);settings.FormBorderStyle=FormBorderStyle.FixedDialog;settings.MaximizeBox=false;settings.MinimizeBox=false;settings.StartPosition=FormStartPosition.CenterScreen;
            var remote=new CheckBox{Text="Разрешить программный ввод (Radmin и другие программы)",Checked=remoteInput,AutoSize=true,Location=new Point(20,310)};
            var hint=new Label{Text="Включайте при удалённой работе. Windows так же помечает нажатия,\nкоторые имитируют другие программы."};
            hint.SetBounds(40,336,550,44);settings.Controls.AddRange(new Control[]{remote,hint});
            startup.Text="Запускать вместе с Windows";startup.AutoSize=true;startup.Location=new Point(20,22);
            string current;try{current=StartupConfig.Mode();}catch(Exception ex){MessageBox.Show(ex.Message,"Проверка автозапуска");return;}startup.Checked=current!="off";
            admin.Text="С правами администратора (для FAR)";admin.AutoSize=true;admin.Location=new Point(40,54);admin.Checked=current!="normal";admin.Enabled=startup.Checked;startup.CheckedChanged+=(s,e)=>admin.Enabled=startup.Checked;
            note.Text="Для настройки повышенного автозапуска Windows может попросить\nподтверждение. При следующих входах ручной перезапуск не нужен.\nСначала поместите программу в постоянную папку.";note.SetBounds(20,90,570,65);
            updates.Text="Разрешить проверку обновлений на GitHub";updates.AutoSize=true;updates.Location=new Point(20,170);updates.Checked=UpdateSettings.Enabled;
            updateHint.Text="При запуске и раз в сутки, включая новые beta-версии.\nЗагрузка и установка — только по кнопке «Обновить».\nНабранный текст и содержимое буфера обмена не отправляются.";updateHint.SetBounds(40,200,550,65);
            updateButton.Text="Открыть обновления…";updateButton.SetBounds(20,270,200,30);updateButton.Click+=(s,e)=>ShowUpdates();
            about.Text="About / О программе";about.SetBounds(20,390,570,110);
            credits.Text="Orbit Layout "+UpdateService.CurrentTag+"\nИдея и тестирование — Олег\nПрограммирование — Орбит (ChatGPT, OpenAI)\nСделано вместе, чтобы печатать было удобнее · MIT";credits.SetBounds(15,20,540,65);about.Controls.Add(credits);
            github.Text="GitHub: smitty00000/orbit-layout";github.AutoSize=true;github.Location=new Point(15,87);github.LinkClicked+=(s,e)=>Process.Start(new ProcessStartInfo(UpdateService.Repository){UseShellExecute=true});about.Controls.Add(github);
            apply.Text="Применить";apply.SetBounds(380,520,100,30);close.Text="Закрыть";close.SetBounds(490,520,100,30);close.DialogResult=DialogResult.Cancel;
            apply.Click+=async(s,e)=>{
                string desired=startup.Checked?(admin.Checked?"elevated":"normal"):"off";apply.Enabled=false;close.Enabled=false;startup.Enabled=false;admin.Enabled=false;updates.Enabled=false;
                remote.Enabled=false;
                try{
                    if(desired!=current){
                        if(!Elevated() && (desired=="elevated" || StartupConfig.HasTask())){
                            using(var process=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--configure-startup "+desired+" "+StartupConfig.Sid){UseShellExecute=true,Verb="runas"})){await Task.Run(()=>process.WaitForExit());if(process.ExitCode!=0)throw new InvalidOperationException("Windows не применила настройку автозагрузки.");}
                        }else StartupConfig.Apply(desired,Application.ExecutablePath);current=desired;
                    }
                    if(remoteInput!=remote.Checked){RemoteEnabled=remote.Checked;remoteInput=remote.Checked;rightShiftHeld=false;Reset();}
                    bool changed=UpdateSettings.Enabled!=updates.Checked;UpdateSettings.Enabled=updates.Checked;
                    if(!updates.Checked){if(updateCancel!=null)updateCancel.Cancel();availableUpdate=null;updateStatus="Автоматическая проверка выключена.";}
                    note.Text="Настройки сохранены.";
                    if(changed && updates.Checked){nextUpdate=DateTime.UtcNow;await CheckUpdates(false);}
                }catch(System.ComponentModel.Win32Exception ex){note.Text=ex.NativeErrorCode==1223?"Подтверждение отменено. Настройка не изменена.":ex.Message;}catch(Exception ex){MessageBox.Show(settings,ex.Message,"Настройки");}
                finally{if(!settings.IsDisposed){remote.Enabled=true;apply.Enabled=true;close.Enabled=true;startup.Enabled=true;admin.Enabled=startup.Checked;updates.Enabled=true;}}
            };
            settings.AcceptButton=apply;settings.CancelButton=close;settings.Controls.AddRange(new Control[]{startup,admin,note,updates,updateHint,updateButton,about,apply,close});settings.ShowDialog();
        }
    }
    void Reset([System.Runtime.CompilerServices.CallerMemberName]string reason=""){LastReset=reason;segment.Clear();taps=0;}
    void RefreshContext()
    {
        IntPtr w=Native.GetForegroundWindow();uint p;uint thread=Native.GetWindowThreadProcessId(w,out p);var g=new Native.Gui();g.size=Marshal.SizeOf(g);Native.GetGUIThreadInfo(thread,ref g);
        var next=IsFar(w)?Native.GetKeyboardLayout(thread):ReadInputLayout(w,g.focus);
        if(w!=window || g.focus!=focus) {Reset("Context: "+window+"/"+focus+" -> "+w+"/"+g.focus);preferredFarLayout=IntPtr.Zero;window=w;focus=g.focus;InvalidateField();}
        bool nativePassword;
        if(TryNativeEditPassword(focus,out nativePassword)){
            fieldPending=retryField=false;
            fieldState=nativePassword?FieldState.Protected:FieldState.Plain;
            if(nativePassword)segment.Clear();
        }
        if(next!=layout) {if(preferredFarLayout==next && IsFar(w))segment.Text=Transform(segment.Text,layout,next);else {Reset("Layout: "+layout+" -> "+next);preferredFarLayout=IntPtr.Zero;}layout=next;}
    }
    // Standard Win32 Edit controls expose password state synchronously through ES_PASSWORD.
    // In-place Explorer rename fields must be ready for the very first typed character.
    static bool TryNativeEditPassword(IntPtr f,out bool isPassword)
    {
        isPassword=true;if(f==IntPtr.Zero)return false;
        var cls=new StringBuilder(256);if(Native.GetClassName(f,cls,256)==0)return false;
        string name=cls.ToString();
        if(!name.Equals("Edit",StringComparison.OrdinalIgnoreCase) && !name.StartsWith("WindowsForms10.EDIT.",StringComparison.OrdinalIgnoreCase))return false;
        isPassword=(Native.GetWindowLong(f,-16)&0x20)!=0;return true;
    }
    static bool Due(int now,int last,int interval) { return unchecked((uint)(now-last)) >= (uint)interval; }
    void InvalidateField()
    {
        contextVersion++;
        fieldState=FieldState.Unknown;
        fieldPending=true;retryField=false;
        lastPasswordCheck=unchecked(Environment.TickCount-500);
        ScheduleField();
    }
    static FieldState ReadField(IntPtr f)
    {
        bool secret;
        if(TryNativeEditPassword(f,out secret))return secret?FieldState.Protected:FieldState.Plain;
        var cls=new StringBuilder(256);Native.GetClassName(f,cls,256);
        if(cls.ToString().IndexOf("edit",StringComparison.OrdinalIgnoreCase)>=0 && (Native.GetWindowLong(f,-16)&0x20)!=0)return FieldState.Protected;
        var element=AutomationElement.FocusedElement;
        if(element==null)return FieldState.Unknown;
        return element.Current.IsPassword?FieldState.Protected:FieldState.Plain;
    }
    static async Task<FieldState> Probe(Func<FieldState> read,int limit)
    {
        // A stalled provider must not block the tray thread or create unlimited workers.
        if(Interlocked.Increment(ref probes)>2){Interlocked.Decrement(ref probes);return FieldState.Unknown;}
        var task=Task.Run(()=>{
            try{
                for(int i=0;i<3;i++){
                    if(i>0)Thread.Sleep(55);
                    FieldState result;
                    try{result=read();}catch{result=FieldState.Unknown;}
                    if(result!=FieldState.Unknown)return result;
                }
                return FieldState.Unknown;
            }finally{Interlocked.Decrement(ref probes);}
        });
        if(await Task.WhenAny(task,Task.Delay(limit))!=task)return FieldState.Unknown;
        return await task;
    }
    static Task<FieldState> Inspect(IntPtr f)
    {
        bool secret;
        if(TryNativeEditPassword(f,out secret))return Task.FromResult(secret?FieldState.Protected:FieldState.Plain);
        return Probe(()=>ReadField(f),900);
    }
    void ApplyField(int version,FieldState result)
    {
        if(version!=contextVersion)return;
        fieldState=result;
        if(result!=FieldState.Plain)segment.Clear();
    }
    async void CheckPasswordAsync()
    {
        if(passwordChecking || IsDisposed)return;
        passwordChecking=true;lastPasswordCheck=Environment.TickCount;int version=contextVersion;
        try {
            var result=await Inspect(focus);
            if(!IsDisposed && !paused && !busy && version==contextVersion){
                ApplyField(version,result);
                // One delayed retry for transient provider failure. Unknown
                // never enables capture and does not cause a permanent loop.
                if(result==FieldState.Unknown && !retryField)fieldPending=retryField=true;
                else retryField=false;
            }
        }catch {if(!busy)ApplyField(version,FieldState.Unknown);}
        finally{passwordChecking=false;ScheduleField();}
    }
    IntPtr Mouse(int code,IntPtr w,IntPtr l)
    {if(code>=0 && !paused && (w.ToInt32()==0x201 || w.ToInt32()==0x204 || w.ToInt32()==0x207 || w.ToInt32()==0x20A || w.ToInt32()==0x20B)){if(busy)interrupted=true;else {Reset();InvalidateField();}}return Native.CallNextHookEx(mh,code,w,l);}
    IntPtr Keyboard(int code,IntPtr w,IntPtr l)
    {
        if(code<0)return Native.CallNextHookEx(kh,code,w,l);
        lastKeyEvent=Environment.TickCount;
        var k=(Native.Key)Marshal.PtrToStructure(l,typeof(Native.Key));
        if(IgnoreInput(k,integration || remoteInput,busy))return Native.CallNextHookEx(kh,code,w,l);
        bool down=w.ToInt32()==0x100 || w.ToInt32()==0x104;int vk=(int)k.vk;
        if(busy){if(down && vk!=0x10 && vk!=0x11 && vk!=0x12 && vk!=0xA0 && vk!=0xA1 && vk!=0xA2 && vk!=0xA3 && vk!=0xA4 && vk!=0xA5 && vk!=0x5B && vk!=0x5C)interrupted=true;return Native.CallNextHookEx(kh,code,w,l);}
        if(paused)return Native.CallNextHookEx(kh,code,w,l);
        try {
            if(!down && vk!=0xA1)return Native.CallNextHookEx(kh,code,w,l);
            if(down)fieldPending=true;
            RefreshContext();
            ScheduleField();
            if(vk==0xA1){
                if(down){if(!rightShiftHeld){rightShiftHeld=true;shiftDown=Environment.TickCount & 0x7fffffff;shiftUsed=false;}}
                else {rightShiftHeld=false;long now=Environment.TickCount & 0x7fffffff;if(!shiftUsed && now-shiftDown<450){taps=now-lastTap<=550?taps+1:1;lastTap=now;if(taps==3){taps=0;BeginInvoke(new Action(async ()=>await RunCorrection()));}}else taps=0;}
            } else if(down) {
                shiftUsed=true;taps=0;
                bool ctrl=Held(0x11),alt=Held(0x12);
                if(vk==0x10 || vk==0xA0 || vk==0x14) { }
                else if(vk==0x11 || vk==0x12 || vk==0xA2 || vk==0xA3 || vk==0xA4 || vk==0xA5) { }
                else if(ctrl || (alt && !(IsFar(window) && ((vk>=0x30 && vk<=0x5A)||vk==0x20))) || Held(0x5B) || Held(0x5C))Reset();
                else if(vk==9){Reset();InvalidateField();}
                else if(fieldState!=FieldState.Plain)Reset();
                else if(vk==8){if(Held(0x10))Reset();else segment.Backspace();}
                else if(vk==13 || vk==27 || (vk>=0x21 && vk<=0x2F) || (vk>=0x70 && vk<=0x87)){Reset();}
                else {string s=integration && vk==0xE7?new string((char)k.scan,1):Translate(vk,layout,Held(0x10),(Native.GetKeyState(0x14)&1)!=0);if(s.Length>0){segment.Append(s);}}
            }
        }catch {Reset();}
        return Native.CallNextHookEx(kh,code,w,l);
    }
    static bool Held(int key){return (Native.GetKeyState(key)&0x8000)!=0;}
    static string Translate(int vk,IntPtr h,bool shift,bool caps)
    {
        var state=new byte[256];if(shift)state[0x10]=128;if(caps)state[0x14]=1;
        var b=new StringBuilder(16);int n=Native.ToUnicodeEx((uint)vk,Native.MapVirtualKeyEx((uint)vk,0,h),state,b,16,4,h);
        return n>0?b.ToString(0,n):"";
    }
    Dictionary<char,char> Map(IntPtr source,IntPtr target)
    {
        long id=(source.ToInt64()<<32)^target.ToInt64();Dictionary<char,char> map;
        if(maps.TryGetValue(id,out map))return map;map=new Dictionary<char,char>();
        for(int vk=0x20;vk<=0xE2;vk++) {if(vk!=0x20 && !(vk>=0x30 && vk<=0x5A) && !(vk>=0xBA && vk<=0xC0) && !(vk>=0xDB && vk<=0xDF) && vk!=0xE2)continue;for(int s=0;s<2;s++) {string a=Translate(vk,source,s==1,false),b=Translate(vk,target,s==1,false);if(a.Length==1 && b.Length==1 && !map.ContainsKey(a[0]))map.Add(a[0],b[0]);}}
        maps[id]=map;return map;
    }
    public string Transform(string text,IntPtr source,IntPtr target)
    {var map=Map(source,target);var b=new StringBuilder();foreach(char c in text){char d;b.Append(map.TryGetValue(c,out d)?d:c);}return b.ToString();}
    bool FarMatches(string actual,string expected,out IntPtr source)
    {
        var candidates=new List<IntPtr>();if(preferredFarLayout!=IntPtr.Zero)candidates.Add(preferredFarLayout);candidates.Add(layout);candidates.Add(russian);candidates.Add(english);
        int count=Native.GetKeyboardLayoutList(0,null);var all=new IntPtr[count];Native.GetKeyboardLayoutList(count,all);foreach(var h in all)if((h.ToInt64()&0x3ff)==0x18)candidates.Add(h);
        foreach(var h in candidates)if(actual==Transform(expected,layout,h)){source=h;return true;}source=IntPtr.Zero;return false;
    }
    bool SameContext(){uint p;uint t=Native.GetWindowThreadProcessId(Native.GetForegroundWindow(),out p);var g=new Native.Gui();g.size=Marshal.SizeOf(g);Native.GetGUIThreadInfo(t,ref g);return Native.GetForegroundWindow()==window && g.focus==focus;}
    static IntPtr ReadInputLayout(IntPtr root,IntPtr field)
    {
        uint process;uint thread=Native.GetWindowThreadProcessId(field!=IntPtr.Zero?field:root,out process);
        return thread!=0?Native.GetKeyboardLayout(thread):IntPtr.Zero;
    }
    async Task<bool> SwitchInputLayout(IntPtr target)
    {
        // Console input has its own layout reporting behavior; retain the tested FAR path.
        if(IsFar(window)){Native.PostMessage(window,0x50,IntPtr.Zero,target);return true;}
        IntPtr originalWindow=window,originalFocus=focus;
        for(int attempt=0;attempt<2;attempt++){
            if(interrupted || !SameContext())return false;
            IntPtr destination=attempt==0 && originalFocus!=IntPtr.Zero?originalFocus:originalWindow;
            if(!Native.PostMessage(destination,0x50,new IntPtr(1),target))continue;
            for(int wait=0;wait<10;wait++){
                await Task.Delay(35);
                if(!SameContext())return false;
                if(ReadInputLayout(originalWindow,originalFocus)==target)return true;
                if(interrupted)return false;
            }
        }
        return false;
    }
    async Task RunCorrection()
    {
        if(busy || paused || IsDisposed)return;
        try {
            if(recovery!=null)recovery.MarkConversion(true);
            await ConvertSegment();
        }catch(Exception ex){
            HealthLog.Error("Ошибка исправления",ex);
            busy=false;Reset();InvalidateField();
        }finally{if(recovery!=null)recovery.MarkConversion(false);}
    }
    async Task ConvertSegment()
    {
        if(busy || paused)return;
        int version=contextVersion;
        await Task.Delay(60);
        if(busy || paused || IsDisposed)return;
        RefreshContext();
        if(version!=contextVersion)return;
        version=++contextVersion; // Ignore a slower background check that started before the gesture.
        // Always ask again, even when the cached state was protected or pending.
        busy=true;interrupted=false;
        try {
            var result=await Inspect(focus);
            if(IsDisposed || paused || interrupted || !SameContext() || version!=contextVersion){
                Reset();InvalidateField();return;
            }
            ApplyField(version,result);
            if(result==FieldState.Protected){Notice("В поле пароля исправление отключено.");return;}
            if(result==FieldState.Unknown){Notice("Не удалось проверить тип поля. Щёлкните в поле, подождите секунду и наберите текст заново.");return;}
        }finally{busy=false;}
        int lang=(int)(layout.ToInt64()&0xffff);IntPtr target=lang==0x419?english:russian;
        if(lang!=0x419 && (lang&0x3ff)!=9 && (lang&0x3ff)!=0x18){Notice("Поддерживаются русская, английская и румынская раскладки.");return;}
        if(segment.Text.Length==0){busy=true;interrupted=false;try{bool switched=await SwitchInputLayout(target);if(switched)Notice("Раскладка переключена. Нет непрерывного набранного фрагмента для замены.");else Notice("Окно не подтвердило смену раскладки. Переключите её вручную.");}finally{busy=false;}return;}
        string original=segment.Text,replacement=Transform(original,layout,target);
        bool far=IsFar(window),selected=false;
        busy=true;interrupted=false;
        try {
            if(!CanChange()){Notice("Отпустите клавиши Shift, Ctrl и Alt перед исправлением.");return;}
            if(far){
                string actual=FarSuffix(window,original.Length);
                if(actual==null){Decline(Verification.Unsupported);return;}
                IntPtr source;
                if(!FarMatches(actual,original,out source)){Decline(Verification.Mismatch);return;}
                target=(source.ToInt64()&0xffff)==0x419?english:russian;
                replacement=Transform(actual,source,target);
                if(!CanChange() || actual!=FarSuffix(window,original.Length) || !CanChange())return;
                Native.TypeUnicode(replacement,original.Length);
                await Task.Delay(240);
                if(!CanChange() || FarSuffix(window,replacement.Length)!=replacement){
                    Reset();Notice("FAR не подтвердил результат. Проверьте текст у курсора.");return;
                }
            }else{
                int end;
                var state=NativeMatch(focus,original,out end);
                if(state==Verification.Ready){
                    if(!ReplaceNative(original,replacement,end)){
                        Reset();Notice("Поле не подтвердило замену. Проверьте текст у курсора.");return;
                    }
                }else{
                    if(state!=Verification.Unsupported){Decline(state);return;}
                    state=await CheckRange(original,false);
                    if(!CanChange())return;
                    if(state!=Verification.Ready){Decline(state);return;}
                    Native.SelectLeft(original.Length);selected=true;
                    await Task.Delay(90);
                    if(!CanChange())return;
                    state=await CheckRange(original,true);
                    if(!CanChange())return;
                    if(state!=Verification.Ready){Decline(state);return;}
                    selected=false;
                    Native.TypeUnicode(replacement);
                    await Task.Delay(180);
                }
            }
            if(!CanChange()){Reset();return;}
            bool switched=await SwitchInputLayout(target);
            if(interrupted || !SameContext()){Reset();return;}
            if(far){preferredFarLayout=target;segment.Text=original;}
            else if(switched){layout=target;segment.Text=replacement;}
            else {Reset();Notice("Текст исправлен, но окно не подтвердило смену раскладки. Переключите её вручную.");}
            Conversions++;
        }catch(Exception ex){HealthLog.Error("Замена",ex);LastError=ex.Message;Notice("Замена не выполнена. Проверьте текст у курсора.");Reset();}
        finally {
            try{if(selected && CanChange())Native.Tap(0x27);}catch{Reset();}
            busy=false;
        }
    }
    void Notice(string s){LastNotice=s;if(!integration)tray.ShowBalloonTip(3500,"Orbit Layout",s,ToolTipIcon.Info);}
    protected override void Dispose(bool disposing)
    {
        inputEventsStarted=false;
        if(foregroundHook!=IntPtr.Zero){Native.UnhookWinEvent(foregroundHook);foregroundHook=IntPtr.Zero;}
        if(focusHook!=IntPtr.Zero){Native.UnhookWinEvent(focusHook);focusHook=IntPtr.Zero;}
        if(kh!=IntPtr.Zero){Native.UnhookWindowsHookEx(kh);kh=IntPtr.Zero;}
        if(mh!=IntPtr.Zero){Native.UnhookWindowsHookEx(mh);mh=IntPtr.Zero;}
        if(disposing){StopUpdates();fieldTimer.Dispose();renewTimer.Dispose();tray.Visible=false;tray.Dispose();}
        base.Dispose(disposing);
    }
    [STAThread] static void Main(string[] args)
    {
        if(args.Length>0 && args[0]=="--watch"){Recovery.Watch(args);return;}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length>0 && args[0]=="--apply-update"){UpdateService.Apply(args);return;}
        if((args.Length==2 || args.Length==3) && args[0]=="--configure-startup") {try{if(args.Length==3 && args[2]!=StartupConfig.Sid)throw new InvalidOperationException("Подтвердите повышение прав для той же учётной записи Windows.");StartupConfig.Apply(args[1],Application.ExecutablePath);Environment.ExitCode=0;}catch(Exception ex){MessageBox.Show(ex.Message,"Orbit Layout — автозагрузка");Environment.ExitCode=1;}return;}
        if(args.Length==2 && args[0]=="--wait-for-exit"){int pid;if(int.TryParse(args[1],out pid)){try{Process.GetProcessById(pid).WaitForExit(7000);}catch(ArgumentException){}}}
        bool test=args.Length==1 && args[0]=="--self-test";
        using(var singleton=new Mutex(false,test?"Local\\OrbitLayout-PublicSelfTest":"Local\\OrbitLayout-1")) {
            int attempts=0;
            bool restored=args.Length==2 && args[0]=="--recovered" && int.TryParse(args[1],out attempts);
            if(!restored || attempts<0 || attempts>2)attempts=0;
            bool owner;
            try{owner=singleton.WaitOne(0,false);}catch(AbandonedMutexException){owner=true;}
            if(!owner){if(!test && !restored)MessageBox.Show("Orbit Layout уже работает. Значок находится в трее.");Environment.ExitCode=1;return;}
            try {
                if(test){using(var testApp=new Orbit(true))SelfTest(testApp);return;}
                HealthLog.Write(restored?"Запуск после сбоя":"Запуск");
                AppDomain.CurrentDomain.UnhandledException+=(s,e)=>{var ex=e.ExceptionObject as Exception;if(ex!=null)HealthLog.Error("Авария",ex);};
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
                using(recovery=new Recovery()){
                    bool armed=recovery.Start(attempts);
                    using(var app=new Orbit(false)){
                        if(args.Length==2 && args[0]=="--updated")app.Shown+=(s,e)=>UpdateService.Acknowledge(args[1]);
                        if(!armed)app.Shown+=(s,e)=>app.Notice("Автовосстановление недоступно. Проверьте журнал.");
                        if(restored && armed)app.Shown+=(s,e)=>app.Notice("Программа восстановлена после сбоя. Подробности в журнале.");
                        HealthLog.Write("Готово");
                        Application.Run(app);
                    }
                }
            }
            catch(Exception ex){
                Environment.ExitCode=1;
                if(test)Console.Error.WriteLine(ex);
                else {HealthLog.Error("Завершение с ошибкой",ex);if(recovery==null || !recovery.Armed)MessageBox.Show(ex.Message,"Orbit Layout");}
            }
            finally{singleton.ReleaseMutex();}
        }
    }
    static void SelfTest(Orbit app)
    {
        var en=Native.LoadKeyboardLayout("00000409",0);var ru=Native.LoadKeyboardLayout("00000419",0);var ro=Native.LoadKeyboardLayout("00010418",0);
        var report=new StringBuilder();int failed=0;
        Action<string,string,string> check=(name,actual,expected)=>{bool ok=actual==expected;report.AppendLine((ok?"PASS ":"FAIL ")+name+" | "+actual+" | expected "+expected);if(!ok)failed++;};
        check("EN -> RU",app.Transform("Ghbdtn? vbh!",en,ru),"Привет, мир!");
        check("RU -> EN",app.Transform("Руддщ цщкдв!",ru,en),"Hello world!");
        check("spaces",app.Transform("a b  c",en,ru),"ф и  с");
        check("round trip",app.Transform(app.Transform("Test 123! @#$%^&*()",en,ru),ru,en),"Test 123! @#$%^&*()");
        check("Romanian letters",app.Transform("asdf",ro,ru),"фыва");
        check("Romanian diacritics",app.Transform("ăîșțâ",ro,ru),"хъжэ\\");
        var segment=new Segment();segment.Append("abc");segment.Backspace();check("Backspace",segment.Text,"ab");segment.Clear();check("Reset",segment.Text,"");
        report.AppendLine("Failures: "+failed);File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.txt"),report.ToString(),Encoding.UTF8);Environment.ExitCode=failed==0?0:1;
    }

}




