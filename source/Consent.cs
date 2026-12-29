using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

// A native confirmation stays separate from the game and does not give it file access.
internal sealed partial class Harbor
{
    bool consentOpen;
    static string ToolName(string tool)
    {
        switch(tool){
            case "codex":return "Codex";
            case "claude":return "Claude Code";
            case "antigravity":return "Antigravity";
            case "deepseek":return "DeepSeek Harness";
            default:throw new ArgumentException("未知工具。");
        }
    }
    bool ConfirmLink(string tool,bool add,string path,string exe)
    {
        consentOpen=true;
        try{
            using(var dialog=new LinkDialog(tool,add,path,exe,scale)){
#if TEST
                return TestConsent(dialog,tool,add,path);
#else
                dialog.TopMost=TopMost;
                return dialog.ShowDialog(this)==DialogResult.OK;
#endif
            }
        }finally{consentOpen=false;}
    }
    sealed class LinkDialog:Form
    {
        readonly double factor;
        readonly Color light=Color.FromArgb(221,235,247);
        readonly Color muted=Color.FromArgb(174,196,219);
        readonly Color warm=Color.FromArgb(255,213,143);
        int U(int size){return (int)Math.Round(size*factor);}
        Rectangle Box(int x,int y,int w,int h){return new Rectangle(U(x),U(y),U(w),U(h));}
        Label Line(string text,int y,int height,Color color)
        {
            var l=new Label{Text=text,AutoSize=false,UseMnemonic=false,Bounds=Box(21,y,354,height),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft};
            Controls.Add(l);return l;
        }
        Button Choice(string text,int x,int w,DialogResult resultCode)
        {
            var b=new Button{Text=text,DialogResult=resultCode,Bounds=Box(x,345,w,36),FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false};
            b.BackColor=resultCode==DialogResult.OK?warm:Color.FromArgb(39,60,84);
            b.ForeColor=resultCode==DialogResult.OK?Color.FromArgb(23,36,57):light;
            b.FlatAppearance.BorderSize=0;
            b.Cursor=Cursors.Hand;Controls.Add(b);return b;
        }
        internal LinkDialog(string tool,bool add,string path,string exe,double scale)
        {
            factor=scale;
            string title=ToolName(tool);
            AutoScaleMode=AutoScaleMode.None;
            BackColor=Color.FromArgb(22,40,63);
            Text="候时小镇";ShowInTaskbar=false;FormBorderStyle=FormBorderStyle.FixedDialog;
            MinimizeBox=MaximizeBox=false;ShowIcon=false;
            StartPosition=FormStartPosition.CenterParent;
            Font=new Font("Microsoft YaHei UI",U(13),FontStyle.Regular,GraphicsUnit.Pixel);
            ClientSize=new Size(U(396),U(399));
            var question=Line((add?"允许关联 ":"解除与 ")+title+(add?"？":" 的关联？"),14,32,warm);
            question.Font=new Font("Microsoft YaHei UI",U(18),FontStyle.Bold,GraphicsUnit.Pixel);
            string detail="任务开始、请求审批或结束时，小镇会收到本机通知。";
            string next="授权后请重新打开 "+title+"，新任务会自动发送提醒。";
            if(tool=="codex")next="在 Codex 设置左上角搜「钩子」（Hooks）。核对指向 Harbor.exe 的 3 条命令，再点「信任」。";
            if(tool=="antigravity")detail="模型运行、结束、异常或取消时，小镇会收到本机通知。";
            if(tool=="deepseek"){
                detail="只关联本机 dsh web。它会加载小镇插件，报告任务的运行、等待、结束、异常和取消状态。";
                next="下次启动 dsh web 时生效。请保留插件和程序的位置，移动前先解除关联。";
            }
            if(!add){
                detail="将移除这个工具为候时小镇发送的提醒。你的其他设置、游戏进度和正在运行的任务都会保留。";
                next="重新打开 "+title+" 后，新的任务将不再通知小镇。";
            }
            Line(detail,51,44,light);
            string privacy=add?"不保存对话，不代替你审批。":"只移除小镇写入的通知配置。";
            Line(privacy+"\r\n修改前会在原目录完整备份已有配置。\r\n备份可能含密钥，请勿分享。备份需手动清理。",95,62,muted);
            var details=new TextBox{
                Bounds=Box(21,162,354,116),Multiline=true,ReadOnly=true,WordWrap=true,ScrollBars=ScrollBars.Vertical,TabStop=false,
                BorderStyle=BorderStyle.FixedSingle,BackColor=Color.FromArgb(15,29,48),ForeColor=muted,
                Font=new Font("Microsoft YaHei UI",U(12),FontStyle.Regular,GraphicsUnit.Pixel),
                Text="配置文件\r\n"+path+"\r\n"+(tool=="deepseek"?"加载插件\r\n"+Path.Combine(Path.GetDirectoryName(exe),"deepseek","harbor.mjs"):"提醒程序\r\n"+exe)
                    +"\r\n同目录备份（如有）\r\n"+Path.GetFileName(path)+".HarborLight-时间戳.bak"
            };
            Controls.Add(details);
            Line(next,287,46,light);
            var cancel=Choice("取消",150,88,DialogResult.Cancel);
            Choice(add?"允许关联":"确认解除",248,127,DialogResult.OK);
            CancelButton=cancel;ActiveControl=cancel;
        }
    }
}
