using System;
using System.Web.Script.Serialization;
using System.Diagnostics;
using System.Reflection;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.IO;
using System.Drawing;
using System.Collections.Generic;
using System.Text;
using System.Media;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

[assembly:AssemblyTitle("候时小镇")]
[assembly:AssemblyDescription("群岛手记 · 桌面游戏与本地任务提醒")]
[assembly:AssemblyVersion("3.1.1.0")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

internal sealed partial class Harbor : Form
{
    const string AppPage = "https://harbor.invalid/town";
    const string WndName = "候时小镇 · 群岛手记";
    const int GameWidth=400, GameHeight=704, PillWidth=244, PillHeight=49;
    static readonly string BaseDir=AppDomain.CurrentDomain.BaseDirectory;
    static string DataDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"HarborLightTown");
    static string Home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string[] Tools={"codex","claude","antigravity","deepseek"};
    static readonly JavaScriptSerializer Json=new JavaScriptSerializer();
    readonly WebView2 web=new WebView2();
    readonly Queue<object> pending=new Queue<object>();
    bool loaded, small, scenic;
    Rectangle beforeVista;
    const int VistaWidth=1000, VistaHeight=756;
    int ViewWidth(bool mini){return Px(mini?PillWidth:scenic?VistaWidth:GameWidth);}
    int ViewHeight(bool mini){return Px(mini?PillHeight:scenic?VistaHeight:GameHeight);}
    double scale=1;
    bool geometryReady;
    [StructLayout(LayoutKind.Sequential)] struct WinRect { public int Left,Top,Right,Bottom; }
    static int result;
    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr value);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromPoint(Point pt,uint flags);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr monitor,int kind,out uint dx,out uint dy);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindow(string className,string title);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int pv,int size);
    const int Reveal=0x8000+39;
    int Px(int value){return (int)Math.Round(value*scale);}
    static void EnableDpi(){
        try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}
        catch(EntryPointNotFoundException){}
        SetProcessDPIAware();
    }
    static double ScaleAt(Point pos){
        try{
            uint dx,dy;
            if(GetDpiForMonitor(MonitorFromPoint(pos,2),0,out dx,out dy)==0&&dx>0)return dx/96d;
        }catch(EntryPointNotFoundException){}catch(DllNotFoundException){}
        using(Graphics graphics=Graphics.FromHwnd(IntPtr.Zero))return graphics.DpiX/96d;
    }
    [STAThread] static int Main(string[] args)
    {
#if TEST
        TestInit();
#endif
        if(args.Length>0&&args[0]=="--signal")return Signals.Send(args);
        bool settings=args.Length==1&&args[0]=="--settings";
        if(args.Length>0&&!settings)return 0;
        bool first;
        string name=@"Local\HarborLightTown.Mini." + Signals.ChannelSuffix;
        using(var mutex=new Mutex(true,name,out first))
        {
            if(!first)
            {
#if TEST
                IntPtr other=FindWindow(null,WndName+" Tests");
#else
                IntPtr other=FindWindow(null,WndName);
                if(other==IntPtr.Zero)other=FindWindow(null,"候时小镇 · 暮港点灯");
#endif
                if(other!=IntPtr.Zero)PostMessage(other,Reveal,settings?new IntPtr(1):IntPtr.Zero,IntPtr.Zero);
                return 0;
            }
            try
            {
                Directory.CreateDirectory(DataDir);
                EnableDpi();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Harbor(settings));
            }
            catch(Exception err){Fatal(err);}
            finally{mutex.ReleaseMutex();}
        }
#if !TEST
        if(installedUpdate!=null)installedUpdate.Restart();
#endif
        return result;
    }
    static void Fatal(Exception err)
    {
        result=1;
#if TEST
        File.AppendAllText(Path.Combine(DataDir,"test.log"),err.ToString()+Environment.NewLine);
#else
        MessageBox.Show("请确认 Windows 已安装 Microsoft Edge WebView2 运行时，并保留程序旁的三个 DLL。\n\n"+err.Message,"小镇未能启动",MessageBoxButtons.OK,MessageBoxIcon.Information);
#endif
    }
    Harbor(bool settings)
    {
        if(settings)pending.Enqueue(new{kind="settings"});
        Text=WndName; FormBorderStyle=FormBorderStyle.None; StartPosition=FormStartPosition.Manual;
        AutoScaleMode=AutoScaleMode.None; BackColor=Color.FromArgb(16,30,50);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Point anchor=Cursor.Position;
        Rectangle area=Screen.FromPoint(anchor).WorkingArea;
        bool savedPosition=false;
        bool pin=true;
        try
        {
            var parts=File.ReadAllLines(Path.Combine(DataDir,"window.txt"));
            int a=int.Parse(parts[0]),b=int.Parse(parts[1]);
            Rectangle oldScreen=Screen.FromPoint(new Point(a,b)).WorkingArea;
            if(oldScreen.Contains(a,b)){anchor=new Point(a,b);area=oldScreen;savedPosition=true;}
            pin=parts[2]=="1";
        }catch{}
        scale=ScaleAt(anchor);
        int x=savedPosition?anchor.X:area.Right-Px(GameWidth+18);
        int y=savedPosition?anchor.Y:area.Top+(area.Height-Px(GameHeight))/2;
        TopMost=pin;
        Bounds=Fit(area,x,y,false);
        geometryReady=true;
        web.DefaultBackgroundColor=BackColor;web.Dock=DockStyle.Fill;
        Controls.Add(web);
#if TEST
        ShowInTaskbar=false; TopMost=false; Opacity=0; Text+=" Tests";
#endif
        Shown+=ShownAsync;
        FormClosing+=delegate
        {
            loaded=false;
            try{
                Rectangle target=scenic?beforeVista:small?ExpandedBounds():Bounds;
                File.WriteAllLines(Path.Combine(DataDir,"window.txt"),new[]{target.X.ToString(),target.Y.ToString(),TopMost?"1":"0"});
            }catch{}
        };
        FormClosed+=delegate{web.Dispose();};
    }
    Rectangle Fit(Rectangle a,int x,int y,bool mini)
    {
        int w=Math.Min(a.Width,ViewWidth(mini));
        int h=Math.Min(a.Height,ViewHeight(mini));
        return new Rectangle(Math.Max(a.Left,Math.Min(x,a.Right-w)),Math.Max(a.Top,Math.Min(y,a.Bottom-h)),w,h);
    }
    Rectangle ResizeAroundEdge(bool mini)
    {
        Rectangle a=Screen.FromRectangle(Bounds).WorkingArea;
        int x=Left+Width/2>a.Left+a.Width/2?Right-ViewWidth(mini):Left;
        int y=Top+Height/2>a.Top+a.Height/2?Bottom-ViewHeight(mini):Top;
        return Fit(a,x,y,mini);
    }
    Rectangle ExpandedBounds(){return ResizeAroundEdge(false);}
    void SetVista(bool on)
    {
        if(on==scenic||small)return;
        if(on)beforeVista=Bounds;
        scenic=on;
        var area=Screen.FromRectangle(Bounds).WorkingArea;
        if(on){
            PositionSilently(Fit(area,Left+(Width-ViewWidth(false))/2,Top+(Height-ViewHeight(false))/2,false));
        }else{
            var target=area.IntersectsWith(beforeVista)?Fit(area,beforeVista.Left,beforeVista.Top,false):ExpandedBounds();
            PositionSilently(target);
        }
    }
    void Compact(bool flag)
    {
        if(flag==small)return;
        var b=ResizeAroundEdge(flag);
        small=flag;
        PositionSilently(b);
    }
    void PositionSilently(Rectangle b)
    {
        // Neither receiving a task event nor crossing monitors should take focus.
        if(Bounds!=b)SetWindowPos(Handle,IntPtr.Zero,b.X,b.Y,b.Width,b.Height,0x0004|0x0010);
    }
    void FitToMonitor()
    {
        if(!geometryReady||IsDisposed||Disposing||!IsHandleCreated||WindowState!=FormWindowState.Normal)return;
        try{
            uint dpi=GetDpiForWindow(Handle);
            if(dpi>0)scale=dpi/96d;
        }catch(EntryPointNotFoundException){}
        PositionSilently(Fit(Screen.FromRectangle(Bounds).WorkingArea,Left,Top,small));
    }
    protected override void WndProc(ref Message m)
    {
        if(m.Msg==Reveal)
        {
            if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
            Post(new{kind=m.WParam==IntPtr.Zero?"expand":"settings"}); Activate();return;
        }
        if(geometryReady&&m.Msg==0x02E0&&m.LParam!=IntPtr.Zero) // WM_DPICHANGED
        {
            var next=(WinRect)Marshal.PtrToStructure(m.LParam,typeof(WinRect));
            int dpi=(int)(m.WParam.ToInt64()&0xffff);
            if(dpi>0)scale=dpi/96d;
            base.WndProc(ref m);
            var screen=Screen.FromRectangle(Rectangle.FromLTRB(next.Left,next.Top,next.Right,next.Bottom));
            PositionSilently(Fit(screen.WorkingArea,next.Left,next.Top,small));
            return;
        }
        base.WndProc(ref m);
        if(m.Msg==0x0232||m.Msg==0x007E||(m.Msg==0x001A&&m.WParam.ToInt64()==0x002F))
            FitToMonitor(); // End of drag, display change, or a changed work area.
    }
    async void ShownAsync(object sender,EventArgs evt)
    {
        try{
            FitToMonitor();
            int round=2;
            try{DwmSetWindowAttribute(Handle,33,ref round,4);}catch{}
            Signals.Listen((tool,phase,session)=>{
                if(IsDisposed||!IsHandleCreated)return;
                try{BeginInvoke((Action)(()=>Post(new{kind="signal",tool,phase,session})));}catch(InvalidOperationException){}
            });
            var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(DataDir,"View"));
            if(IsDisposed)return;
            await web.EnsureCoreWebView2Async(env);
            if(IsDisposed)return;
            var core=web.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled=false;
            core.Settings.AreDevToolsEnabled=false;
            core.Settings.IsZoomControlEnabled=false;
            core.Settings.IsPinchZoomEnabled=false;
            core.Settings.IsStatusBarEnabled=false;
            core.Settings.AreBrowserAcceleratorKeysEnabled=false;
            core.Settings.AreHostObjectsAllowed=false;
            core.Settings.IsWebMessageEnabled=true;
            web.AllowExternalDrop=false;
            core.NewWindowRequested+=(s,e)=>e.Handled=true;
            core.NavigationStarting+=(s,e)=>{if(e.Uri!=AppPage)e.Cancel=true;};
            core.PermissionRequested+=(s,e)=>e.State=CoreWebView2PermissionState.Deny;
            core.AddWebResourceRequestedFilter("*",CoreWebView2WebResourceContext.All);
            core.WebResourceRequested+=(s,e)=>{
                if(e.Request.Uri==AppPage){
                    var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("town.html");
                    e.Response=env.CreateWebResourceResponse(stream,200,"OK","Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
                }else e.Response=env.CreateWebResourceResponse(null,404,"Not Found","");
            };
            core.WebMessageReceived+=(s,e)=>{
                if(e.Source!=AppPage)return;
                string command;
                try{command=e.TryGetWebMessageAsString();}catch{return;}
                if(command!=null&&command.Length<=60)BeginInvoke((Action)(()=>HandleCommand(command)));
            };
#if TEST
            await InitTestPage(core);
#endif
            core.Navigate(AppPage);
#if TEST
            TestWatchdog();
#endif
        }catch(Exception err){if(!IsDisposed){Fatal(err);Close();}}
    }
    void Post(object msg)
    {
        if(IsDisposed||Disposing)return;
        if(!loaded){if(pending.Count>=128)pending.Dequeue();pending.Enqueue(msg);return;}
        web.CoreWebView2.PostWebMessageAsJson(Json.Serialize(msg));
    }
    void Note(string text){Post(new{kind="note",text});}
    int statusRevision;
    string reviewState="unknown";
    bool checking;
    void ConfigStatus(bool openIfNeeded=false)
    {
        var states=new Dictionary<string,string>();
        foreach(string tool in Tools)states[tool]=Connect.Status(tool,Application.ExecutablePath,Home);
        ++statusRevision;
        bool configured=states["codex"]=="connected";
        if(!configured){reviewState="unknown";checking=false;}
        Post(new{kind="config",states,codex=configured&&reviewState=="unknown"?"checking":reviewState});
        if(configured)CheckReview(openIfNeeded);
    }
    async void CheckReview(bool openIfNeeded)
    {
        var current=statusRevision;
        var exe=Application.ExecutablePath;
        checking=true;
        string state="unknown";
        var events=new Dictionary<string,string>();
        try{
#if TEST
            await Task.Delay(45);
            state=TestReview;
            if(state!="unknown"){
                events.Add("userPromptSubmit","ready");
                events.Add("permissionRequest",state);
                events.Add("stop",state);
            }
#else
            state=await Task.Run(()=>CodexReview.Check(exe,Home,events));
#endif
        }catch{}
        if(Disposing||IsDisposed||current!=statusRevision)return;
        checking=false;
        reviewState=state;
        bool open=openIfNeeded&&state!="ready";
        Post(new{kind="reviewed",value=state,opened=open,events});
        if(open)OpenReview();
    }
    void OpenReview()
    {
        if(Connect.Status("codex",Application.ExecutablePath,Home)!="connected"){ConfigStatus();return;}
#if TEST
        ++reviewRequests;
#else
        try{
            // Codex owns the review UI. Its published URI opens Settings, not an approval action.
            Process.Start(new ProcessStartInfo("codex://settings"){UseShellExecute=true});
        }catch{
            Note("没能打开设置。请在 Codex 设置左上角搜索「钩子」（Hooks），或在 Codex 终端内输入 /hooks。");
        }
#endif
    }
    void HandleCommand(string command)
    {
        if(Disposing||IsDisposed)return;
        try{
            switch(command){
                case "ready":
                    if(loaded)return;
                    loaded=true;
                    Post(new{kind="pin",value=TopMost});
                    while(pending.Count>0)Post(pending.Dequeue());
#if TEST
                    RunTests();
#else
                    StartUpdates();
#endif
                    return;
#if !TEST
                case "check-update":
                    if(!consentOpen)ShowUpdates();
                    return;
#endif
                case "drag":
                    ReleaseCapture();SendMessage(Handle,0x00A1,new IntPtr(2),IntPtr.Zero);return;
                case "close":Close();return;
                case "vista":SetVista(true);return;
                case "town":SetVista(false);return;
                case "fold":Compact(true);return;
                case "expand":Compact(false);return;
                case "pin":TopMost=!TopMost;Post(new{kind="pin",value=TopMost});return;
                case "beep":SystemSounds.Asterisk.Play();return;
                case "status":ConfigStatus();return;
                case "recheck":
                    if(!checking&&!consentOpen)ConfigStatus();
                    return;
                case "review codex":
                    if(!consentOpen)OpenReview();
                    return;
                case "help":
                    string help=Path.Combine(BaseDir,"使用说明.txt");
                    if(File.Exists(help))Process.Start(Path.Combine(Environment.SystemDirectory,"notepad.exe"),"\""+help+"\"");
                    else Note("请把使用说明和程序放在同一目录。");
                    return;
            }
            var parts=command.Split(' ');
            if(parts.Length!=2||Array.IndexOf(Tools,parts[1])<0)return;
            string tool=parts[1],exe=Application.ExecutablePath;
            if(consentOpen||(parts[0]!="install"&&parts[0]!="remove"))return;
            bool add=parts[0]=="install";
            if(!ConfirmLink(tool,add,Connect.ConfigPath(tool,Home),exe)){Note("已取消，设置未改动。");return;}
            Connect.Change(tool,add,exe,Home);
            if(tool=="codex")reviewState="unknown";
            ConfigStatus(add&&tool=="codex");
            if(!add)Note("已解除 "+ToolName(tool)+" 的关联。重启该工具后生效。");
            else if(tool=="codex")Note("");
            else Note("已关联 "+ToolName(tool)+"。"+(tool=="deepseek"?"下次在终端运行 dsh web 时，Web 版会自动加载小镇插件。":"请重开工具，再发起一次任务验证提醒。"));
        }catch(Exception err){Note("操作未完成。"+err.Message);}
    }
}
