using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

// The only remote input is a public release on this repository. The native
// confirmation selects a specific asset. No URL or command comes from the game.
internal sealed class TownUpdate
{
    const string Repo="LunarXuan/harbor-light-town";
    const int MiB=1024*1024;
    internal static readonly Version Current=typeof(TownUpdate).Assembly.GetName().Version;
    internal sealed class Asset
    {
        public string name{get;set;}
        public string browser_download_url{get;set;}
        public string digest{get;set;}
        public long size{get;set;}
    }
    internal sealed class Release
    {
        public string tag_name{get;set;}
        public bool draft{get;set;}
        public Asset[] assets{get;set;}
    }
    internal readonly string Tag;
    internal readonly Version Number;
    readonly Asset asset;
    TownUpdate(string tag,Version number,Asset file){Tag=tag;Number=number;asset=file;}

    internal static TownUpdate Find(string json)
    {
        var releases=new JavaScriptSerializer{MaxJsonLength=2*MiB}.Deserialize<Release[]>(json);
        TownUpdate latest=null;
        foreach(var r in releases){
            if(r==null||r.draft||r.tag_name==null||r.assets==null)continue;
            var m=Regex.Match(r.tag_name,@"\Av(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})\.(0|[1-9][0-9]{0,4})(?:-preview)?\z");
            if(!m.Success)continue;
            var number=new Version(int.Parse(m.Groups[1].Value),int.Parse(m.Groups[2].Value),int.Parse(m.Groups[3].Value),0);
            if(number<=Current||number.Major>65534||number.Minor>65534||number.Build>65534||
                (latest!=null&&number<=latest.Number))continue;
            string name="harbor-light-town-"+r.tag_name+"-Windows-x64.zip";
            var file=r.assets.SingleOrDefault(a=>a!=null&&a.name==name);
            if(file==null)continue; // GitHub may still be publishing assets.
            if(file.size<1||file.size>16*MiB||
               file.browser_download_url!="https://github.com/"+Repo+"/releases/download/"+r.tag_name+"/"+name||
               !Regex.IsMatch(file.digest??"",@"\Asha256:[a-fA-F0-9]{64}\z"))throw new InvalidDataException();
            latest=new TownUpdate(r.tag_name,number,file);
        }
        return latest;
    }

    static byte[] ReadBounded(Stream stream,int limit,Stopwatch clock)
    {
        using(var output=new MemoryStream()){
            var buffer=new byte[32768];
            int count;
            while((count=stream.Read(buffer,0,buffer.Length))>0){
                if(output.Length+count>limit)throw new InvalidDataException();
                if(clock!=null&&clock.Elapsed.TotalSeconds>75)throw new TimeoutException();
                output.Write(buffer,0,count);
            }
            return output.ToArray();
        }
    }
    internal static bool AssetHost(Uri uri)
    {
        return uri.IsAbsoluteUri&&uri.Scheme=="https"&&uri.Port==443&&uri.UserInfo==""&&
            (uri.Host=="release-assets.githubusercontent.com"||uri.Host=="objects.githubusercontent.com");
    }
    static byte[] Fetch(string url,int limit,bool downloading)
    {
        // Let Windows negotiate TLS and validate certificates. Never forward
        // credentials, cookies or custom headers to a redirect target.
        ServicePointManager.SecurityProtocol=SecurityProtocolType.SystemDefault;
        var uri=new Uri(url);
        var clock=Stopwatch.StartNew();
        for(int i=0;i<=3;i++){
            var request=(HttpWebRequest)WebRequest.Create(uri);
            request.AllowAutoRedirect=false;
            request.Timeout=request.ReadWriteTimeout=15000;
            request.UserAgent="HarborLightTown/"+Current.ToString(3);
            request.Accept=downloading?"application/octet-stream":"application/vnd.github+json";
            request.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            using(var response=(HttpWebResponse)request.GetResponse()){
                if(response.StatusCode==HttpStatusCode.OK){
                    if(response.ContentLength>limit)throw new InvalidDataException();
                    using(var stream=response.GetResponseStream())return ReadBounded(stream,limit,clock);
                }
                int code=(int)response.StatusCode;
                if(!downloading||(code!=301&&code!=302&&code!=303&&code!=307&&code!=308)||
                   !Uri.TryCreate(response.Headers["Location"],UriKind.Absolute,out uri)||!AssetHost(uri))
                    throw new InvalidDataException();
            }
        }
        throw new InvalidDataException();
    }
    internal static TownUpdate Check()
    {
        return Find(Encoding.UTF8.GetString(Fetch("https://api.github.com/repos/"+Repo+"/releases?per_page=30",2*MiB,false)));
    }

    // Files are written exclusively by these names, never by a path from ZIP.
    // Keep Harbor.exe last so an in-use dependency can fail safely first.
    internal static readonly string[] Files={
        "使用说明.txt","Microsoft.Web.WebView2.Core.dll","Microsoft.Web.WebView2.WinForms.dll",
        "WebView2-LICENSE.txt","WebView2-NOTICE.txt","WebView2Loader.dll",
        "deepseek/harbor.mjs","deepseek/README.md","source/重新编译.ps1",
        "source/CodexReview.cs","source/Connect.cs","source/Consent.cs","source/Harbor.cs",
        "source/Signals.cs","source/town.html","source/town.ico","source/Updater.cs","Harbor.exe"
    };
    internal Dictionary<string,byte[]> Download()
    {
        return Verify(Fetch(asset.browser_download_url,(int)asset.size,true));
    }
    internal Dictionary<string,byte[]> Verify(byte[] bytes)
    {
        if(bytes.LongLength!=asset.size)throw new InvalidDataException();
        using(var sha=SHA256.Create()){
            string actual=BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","");
            if(!actual.Equals(asset.digest.Substring(7),StringComparison.OrdinalIgnoreCase))throw new InvalidDataException();
        }
        var contents=new Dictionary<string,byte[]>(StringComparer.Ordinal);
        const string root="候时小镇/";
        int left=48*MiB;
        using(var archive=new ZipArchive(new MemoryStream(bytes,false),ZipArchiveMode.Read,false,Encoding.UTF8)){
            if(archive.Entries.Count>Files.Length+3)throw new InvalidDataException();
            foreach(var entry in archive.Entries){
                string path=entry.FullName;
                if((path==root||path==root+"source/"||path==root+"deepseek/")&&entry.Length==0)continue;
                if(!path.StartsWith(root,StringComparison.Ordinal))throw new InvalidDataException();
                string file=path.Substring(root.Length);
                if(!Files.Contains(file)||contents.ContainsKey(file)||entry.Length<=0||entry.Length>Math.Min(left,16*MiB))
                    throw new InvalidDataException();
                using(var stream=entry.Open()){
                    var data=ReadBounded(stream,(int)entry.Length,null);
                    if(data.Length!=entry.Length)throw new InvalidDataException();
                    left-=data.Length;
                    contents.Add(file,data);
                }
            }
        }
        if(contents.Count!=Files.Length)throw new InvalidDataException();
        return contents;
    }
}

internal sealed class TownInstallation
{
    const string Handoff="HARBOR_UPDATE_ID";
    readonly string root,id,stage,backup;
    readonly List<string> moved=new List<string>(),added=new List<string>();
    TownInstallation(string folder,string token)
    {
        root=Path.GetFullPath(folder);
        id=token;
        stage=Path.Combine(root,".HarborUpdate-"+id);
        backup=Path.Combine(stage,"old");
    }
    static void CheckLocation(string path)
    {
        try{
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
        }catch(FileNotFoundException){}catch(DirectoryNotFoundException){}
    }
    static void CheckFolder(string folder)
    {
        for(var dir=new DirectoryInfo(folder);dir!=null;dir=dir.Parent)CheckLocation(dir.FullName);
        CheckLocation(Path.Combine(folder,"source"));
        CheckLocation(Path.Combine(folder,"deepseek"));
    }
    static void MakeFolder(string path)
    {
        Directory.CreateDirectory(Path.Combine(path,"source"));
        Directory.CreateDirectory(Path.Combine(path,"deepseek"));
    }
    // Never recursively remove a directory supplied by the environment or user.
    static void RemoveFiles(string folder)
    {
        if(!Directory.Exists(folder))return;
        CheckFolder(folder);
        foreach(string file in TownUpdate.Files){
            string path=Path.Combine(folder,file);
            CheckLocation(path);
            File.Delete(path);
        }
        foreach(string dir in new[]{"source","deepseek",""}){
            string path=Path.Combine(folder,dir);
            if(Directory.Exists(path))Directory.Delete(path,false);
        }
    }
    void Cleanup()
    {
        try{RemoveFiles(backup);RemoveFiles(stage);}catch{}
    }
    internal static TownInstallation Apply(string root,TownUpdate update,Dictionary<string,byte[]> contents)
    {
        var batch=new TownInstallation(root,Guid.NewGuid().ToString("N"));
        batch.Install(update,contents);
        return batch;
    }
    void Install(TownUpdate update,Dictionary<string,byte[]> contents)
    {
        if(root.StartsWith(@"\\",StringComparison.Ordinal)||!File.Exists(Path.Combine(root,"Harbor.exe")))
            throw new InvalidDataException();
        CheckFolder(root);
        foreach(string file in TownUpdate.Files)CheckLocation(Path.Combine(root,file));
        if(Directory.Exists(stage))throw new IOException();
        Directory.CreateDirectory(stage);
        try{
            MakeFolder(stage);
            MakeFolder(backup);
            foreach(string file in TownUpdate.Files)File.WriteAllBytes(Path.Combine(stage,file),contents[file]);
            var assembly=AssemblyName.GetAssemblyName(Path.Combine(stage,"Harbor.exe"));
            if(assembly.Name!="Harbor"||assembly.Version!=update.Number||assembly.ProcessorArchitecture!=ProcessorArchitecture.Amd64)
                throw new InvalidDataException();
            MakeFolder(root);
            foreach(string file in TownUpdate.Files){
                string target=Path.Combine(root,file);
                if(File.Exists(target)){
                    // Avoid moving loaded WebView2 DLLs when they are unchanged.
                    if(new FileInfo(target).Length==contents[file].Length&&
                       File.ReadAllBytes(target).SequenceEqual(contents[file]))continue;
                    File.Move(target,Path.Combine(backup,file));
                    moved.Add(file);
                }
                File.Move(Path.Combine(stage,file),target);
                added.Add(file);
            }
        }catch{
            Rollback();
            throw;
        }
    }
    internal void Rollback()
    {
        bool failed=false;
        foreach(string file in added){
            try{File.Delete(Path.Combine(root,file));}catch{failed=true;}
        }
        foreach(string file in moved){
            try{File.Move(Path.Combine(backup,file),Path.Combine(root,file));}catch{failed=true;}
        }
        if(failed)throw new RecoveryRequired(backup);
        Cleanup();
    }
    internal sealed class RecoveryRequired:IOException
    {
        internal RecoveryRequired(string path):base("部分文件被占用。请关闭小镇，旧文件保存在 "+path){}
    }

    // The previous instance releases the single-instance mutex before restart.
    // The new instance acknowledges that its game page actually reached ready.
    string ReadyName{get{return @"Local\HarborLightTown.Updated."+id;}}
    internal static void Acknowledge(string folder)
    {
        string token=Environment.GetEnvironmentVariable(Handoff);
        Environment.SetEnvironmentVariable(Handoff,null);
        Guid parsed;
        if(!Guid.TryParseExact(token,"N",out parsed))return;
        var installed=new TownInstallation(folder,parsed.ToString("N"));
        try{
            using(var ready=EventWaitHandle.OpenExisting(installed.ReadyName))ready.Set();
            Task.Run(async delegate{await Task.Delay(2000);installed.Cleanup();});
        }catch(WaitHandleCannotBeOpenedException){}catch(UnauthorizedAccessException){}
    }
    internal void Restart()
    {
        var start=new ProcessStartInfo(Path.Combine(root,"Harbor.exe")){UseShellExecute=false,WorkingDirectory=root};
        start.EnvironmentVariables[Handoff]=id;
        try{
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,ReadyName))
            using(var child=Process.Start(start)){
                // A slow first WebView startup must not lose its handoff event.
                // Never terminate a running game or roll it back while it is live.
                while(!child.HasExited)if(ready.WaitOne(250))return;
                if(ready.WaitOne(0))return;
            }
        }catch{}
        try{
            Rollback();
            MessageBox.Show("新版未能启动，已恢复旧版。","候时小镇");
            start.EnvironmentVariables.Remove(Handoff);
            using(var process=Process.Start(start)){}
        }catch(RecoveryRequired ex){MessageBox.Show(ex.Message,"候时小镇");}
        catch{MessageBox.Show("已恢复旧版，请重新打开候时小镇。","候时小镇");}
    }
}

internal sealed partial class Harbor
{
    static TownInstallation installedUpdate;
    static string OptOut{get{return Path.Combine(DataDir,"updates-disabled");}}
    static string LastCheck{get{return Path.Combine(DataDir,"updates-checked");}}
    Task<TownUpdate> updateRequest;
    readonly System.Windows.Forms.Timer updateTimer=new System.Windows.Forms.Timer{Interval=3600000};
    async Task<TownUpdate> CheckForUpdates()
    {
        if(updateRequest==null||updateRequest.IsCompleted){
            updateRequest=Task.Run(delegate{
                try{File.WriteAllText(LastCheck,"");}catch{}
                return TownUpdate.Check();
            });
        }
        TownUpdate found=await updateRequest;
        if(!IsDisposed&&!Disposing)Post(new{kind="update",value=found==null?"":found.Tag});
        return found;
    }
    async void AutomaticCheck()
    {
        try{
            if(consentOpen||File.Exists(OptOut))return;
            DateTime last=File.GetLastWriteTimeUtc(LastCheck),now=DateTime.UtcNow;
            if(last<=now&&now-last<TimeSpan.FromDays(1))return;
            await CheckForUpdates();
        }catch{} // Offline play must remain silent. Manual checks show errors.
    }
    void StartUpdates()
    {
        TownInstallation.Acknowledge(BaseDir);
        updateTimer.Tick+=delegate{AutomaticCheck();};
        FormClosed+=delegate{updateTimer.Dispose();};
        updateTimer.Start();
        AutomaticCheck();
    }
    void ShowUpdates()
    {
        consentOpen=true;
        try{
            using(var dialog=new UpdateDialog(this)){
                dialog.TopMost=TopMost;
                if(dialog.ShowDialog(this)==DialogResult.OK&&installedUpdate!=null)Close();
            }
        }finally{consentOpen=false;}
    }

    sealed class UpdateDialog:Form
    {
        readonly Harbor town;
        readonly Label message=new Label();
        readonly Button action=new Button(),dismiss=new Button();
        readonly CheckBox automatic=new CheckBox();
        TownUpdate available;
        bool installing;
        void Place(Control item,string caption,int x,int y,int width,int height)
        {
            item.Text=caption;
            item.Bounds=new Rectangle(town.Px(x),town.Px(y),town.Px(width),town.Px(height));
            Controls.Add(item);
        }
        internal UpdateDialog(Harbor owner)
        {
            town=owner;
            Text="候时小镇 · 软件更新";
            ShowInTaskbar=false;ShowIcon=false;MaximizeBox=false;MinimizeBox=false;
            FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;
            AutoScaleMode=AutoScaleMode.None;
            ClientSize=new Size(town.Px(370),town.Px(247));
            Font=new Font("Microsoft YaHei UI",town.Px(14),FontStyle.Regular,GraphicsUnit.Pixel);
            BackColor=Color.FromArgb(24,46,73);ForeColor=Color.FromArgb(235,243,250);
            Place(new Label{ForeColor=Color.FromArgb(255,219,156)},"候时小镇　当前版本 "+TownUpdate.Current.ToString(3),18,16,335,24);
            Place(message,"",18,51,334,64);
            Place(automatic,"每天自动检查更新",18,118,334,25);
            automatic.Checked=!File.Exists(OptOut);
            automatic.CheckedChanged+=ChangePreference;
            Place(new Label{ForeColor=Color.FromArgb(187,205,222)},"检查和下载会连接 GitHub。存档和对话留在本机。",18,149,335,41);
            Place(dismiss,"关闭",18,193,100,38);
            Place(action,"检查更新",128,193,224,38);
            dismiss.DialogResult=DialogResult.Cancel;
            CancelButton=dismiss;
            foreach(var button in new[]{dismiss,action}){
                button.FlatStyle=FlatStyle.Flat;
                button.FlatAppearance.BorderSize=0;
            }
            dismiss.BackColor=Color.FromArgb(52,76,101);
            action.BackColor=Color.FromArgb(255,208,126);
            action.ForeColor=Color.FromArgb(31,39,56);
            action.Enabled=false;
            action.Click+=delegate{if(available==null)CheckNow();else InstallNow();};
            Shown+=delegate{dismiss.Focus();CheckNow();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(installing&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;
            };
        }
        void ChangePreference(object sender,EventArgs e)
        {
            try{
                if(automatic.Checked)File.Delete(OptOut);
                else File.WriteAllText(OptOut,"");
            }catch{
                automatic.CheckedChanged-=ChangePreference;
                automatic.Checked= !File.Exists(OptOut);
                automatic.CheckedChanged+=ChangePreference;
                MessageBox.Show(this,"未能保存设置，请检查小镇数据目录的写入权限。","候时小镇");
            }
        }
        async void CheckNow()
        {
            action.Enabled=false;
            message.Text="正在向 GitHub 查询新版本…";
            try{
                var update=await town.CheckForUpdates();
                if(IsDisposed||!Visible)return;
                available=update;
                if(update==null)message.Text="目前没有更高版本的 Windows 更新包。";
                else{
                    message.Text="发现 "+update.Tag+"。更新会替换原目录中的程序和随附源码，然后重启小镇。存档和 AI 关联会保留。";
                    action.Text="下载并安装";
                }
            }catch{
                if(IsDisposed||!Visible)return;
                message.Text="暂时无法确认最新版本。请检查网络，稍后重试，或到官网手动下载。";
            }
            action.Enabled=true;
        }
        async void InstallNow()
        {
            if(installing||available==null)return;
            using(var user=WindowsIdentity.GetCurrent()){
                if(new WindowsPrincipal(user).IsInRole(WindowsBuiltInRole.Administrator)){
                    message.Text="请关闭小镇，用普通权限重新打开后再更新。";
                    return;
                }
            }
            if(!string.Equals(Path.GetFileName(Application.ExecutablePath),"Harbor.exe",StringComparison.OrdinalIgnoreCase)){
                message.Text="程序已改名，请到官网下载更新包。";
                return;
            }
            installing=true;
            action.Enabled=dismiss.Enabled=automatic.Enabled=false;
            message.Text="正在下载并校验 "+available.Tag+"，请稍候…";
            try{
                var files=await Task.Run(()=>available.Download());
                if(IsDisposed||!Visible||town.IsDisposed||town.Disposing)return;
                installedUpdate=TownInstallation.Apply(BaseDir,available,files);
                installing=false;
                DialogResult=DialogResult.OK;
            }catch(TownInstallation.RecoveryRequired ex){
                MessageBox.Show(this,ex.Message,"候时小镇");
                message.Text="请先恢复旧文件，再重新打开小镇。";
            }catch(InvalidDataException){
                message.Text="更新包未通过校验，已停止安装。请稍后重试或到官网下载。";
            }catch(WebException){
                message.Text="下载中断，游戏仍可继续使用。请检查网络后重试。";
            }catch{
                message.Text="更新未完成。请确认游戏目录可写、文件未被占用，或到官网下载。";
            }finally{
                installing=false;
                if(!IsDisposed)action.Enabled=dismiss.Enabled=automatic.Enabled=true;
            }
        }
    }
}
