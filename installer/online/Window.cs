using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows.Forms;

class Window : Form {
    readonly Manager m;
    readonly Label status, total;
    readonly ProgressBar progress;
    readonly Button install, cancel;
    readonly Dictionary<string,CheckBox> checks=new Dictionary<string,CheckBox>();
    bool busy, done, closing;
    static readonly Color Ink=Color.FromArgb(22,47,82), Blue=Color.FromArgb(25,91,201);
    Label TextAt(string s,int x,int y,int w,int h,float size,Color c,bool bold=false) {
        var item=new Label {Text=s,Left=x,Top=y,Width=w,Height=h,ForeColor=c,
            Font=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular),
            TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true};
        Controls.Add(item);
        return item;
    }
    Button ActionButton(string name,int x,int w,bool primary) {
        var b=new Button {Text=name,Top=504,Left=x,Height=40,Width=w,FlatStyle=FlatStyle.Flat,
            BackColor=primary?Blue:Color.White,ForeColor=primary?Color.White:Ink,Cursor=Cursors.Hand};
        b.FlatAppearance.BorderColor=primary?Blue:Color.LightGray;
        Controls.Add(b);
        return b;
    }
    void Row(string id,string title,string hint,int y,bool required) {
        var p=m.Packages[id];
        var c=new CheckBox {Text=title,Top=y,Left=32,Width=360,Height=25,Checked=required||id=="samples",
                            Font=new Font(Font,FontStyle.Bold),ForeColor=Ink,Enabled=false};
        checks.Add(id,c); Controls.Add(c);
        TextAt(hint,52,y+25,464,23,9,Color.DimGray);
        var size=TextAt(Manager.Format(p.Size),490,y,138,27,10,Ink);
        size.TextAlign=ContentAlignment.MiddleRight;
        size.Name=id;
        c.CheckedChanged+=delegate { Summary(); };
    }
    void Summary() {
        var ids=Selection();
        long bytes=m.Plan(ids).Sum(id=>m.Packages[id].Size);
        total.Text="需下载 "+Manager.Format(bytes)+(Manager.HasEdge()?"":"  + WebView2");
    }
    string[] Selection() { return checks.Where(pair=>pair.Value.Checked).Select(pair=>pair.Key).ToArray(); }
    void UpdateStatus(string message,int value) {
        if (IsDisposed) return;
        if (InvokeRequired) {BeginInvoke(new Action<string,int>(UpdateStatus),message,value);return;}
        message=message.Replace(" app", " 审查工作台").Replace(" python"," 基础运行环境")
            .Replace(" samples"," 演示资料").Replace(" ocr"," 图纸 OCR").Replace(" pages"," 文档转换");
        status.Text=message; progress.Value=value;
    }
    void SetBusy(bool state) {
        busy=state;
        foreach (var entry in checks)
            entry.Value.Enabled=!state && !done && entry.Key!="app" && entry.Key!="python" &&
                                !(entry.Key=="samples" && m.Packages["samples"].Installed);
        install.Enabled=!state;
        cancel.Text=state?"暂停":"关闭";
    }
    void DisplayPackages() {
        foreach (var item in m.Packages.Values) {
            if (item.Installed) checks[item.Id].Checked=true;
            var label=Controls[item.Id];
            label.Text=item.Valid?"已安装":(item.Installed?"修复 · ":"")+Manager.Format(item.Size);
            label.ForeColor=item.Valid?Color.SeaGreen:Ink;
        }
        Summary();
    }
    async void Detect(object sender,EventArgs e) {
        SetBusy(true);cancel.Enabled=false;
        try {
            await Task.Run((Action)m.Scan);
            DisplayPackages();
            UpdateStatus(Manager.HasEdge()?"已检测到 WebView2，无需重复下载。":"将通过微软联网安装 WebView2。",0);
            SetBusy(false);cancel.Enabled=true;
        } catch(Exception ex) {busy=false;MessageBox.Show(ex.Message,Text); Close();}
    }
    async void Run(object sender,EventArgs e) {
        if (done) {
            try {Process.Start(m.At(Manager.Launcher)); Close();}
            catch (Exception ex) {MessageBox.Show(ex.Message,Text);}
            return;
        }
        if (m.Running()) {MessageBox.Show("请先保存工作并退出客户端，然后在此窗口继续。",Text);return;}
        string[] wanted=Selection();
        var remove=checks.Where(kv=>!kv.Value.Checked && m.Packages[kv.Key].Installed).Select(kv=>kv.Value.Text).ToArray();
        if (remove.Length>0 && MessageBox.Show("将移除 "+String.Join("、",remove)+"，保留个人资料。是否继续？",Text,
            MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return;
        m.Cancel=false;
        SetBusy(true);
        try {
            await Task.Run(delegate {m.EnsureEdge();m.Apply(wanted);});
            m.Register();
            DisplayPackages();
            UpdateStatus("安装完成。以后可从开始菜单打开组件管理。",100);
            done=true;install.Text="启动客户端";
        } catch (OperationCanceledException) { UpdateStatus("已暂停。再次点击可继续下载。",0); install.Text="继续安装"; }
        catch (Exception ex) {
            UpdateStatus("安装未完成。请检查网络和磁盘空间，或选择离线版。",0);
            install.Text="重试";
            MessageBox.Show(ex.Message+"\n\n可重新运行本程序继续。",Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        } finally { SetBusy(false);if(closing) Close(); }
    }
    public Window(Manager manager) {
        m=manager; m.Report=UpdateStatus;
        Text="施工方案 AI 审查   ·   在线安装与组件管理";
        Font=new Font("Microsoft YaHei UI",10);
        AutoScaleDimensions=new SizeF(96,96); AutoScaleMode=AutoScaleMode.Dpi;
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;BackColor=Color.White;ClientSize=new Size(660,568);
        Icon=Icon.ExtractAssociatedIcon(Manager.Exe);
        TextAt("施工方案 AI 审查",30,17,410,44,19,Ink,true);
        TextAt("Windows x64   /   v"+Manager.Version,455,25,195,30,10,Blue,true);
        TextAt("按需选择组件。已安装的组件会自动检查，取消勾选可移除可选功能。",32,62,610,30,10,Color.DimGray);
        Row("app","审查工作台   ·   必选","方案审查、批注与修订导出、复审对照",108,true);
        Row("python","基础运行环境   ·   必选","独立 Python 和桌面组件，不影响本机已有环境",166,true);
        Row("samples","演示资料","深基坑和 SMW 工法桩样例，无需密钥即可体验",224,false);
        Row("ocr","图纸 OCR","识别图纸和扫描文字，含本地模型",282,false);
        Row("pages","文档转换","将 Word 和 PDF 转为页面图片，含 LibreOffice 和 Poppler",340,false);
        TextAt(@"安装位置   %LOCALAPPDATA%\AIPlanReviewOnline",32,399,600,24,9,Color.DimGray);
        status=TextAt("正在检查本机环境…",32,431,600,30,10,Blue);
        progress=new ProgressBar {Left=35,Top=468,Width=590,Height=9};
        Controls.Add(progress);
        total=TextAt("",31,503,325,40,11,Ink,true);
        cancel=ActionButton("关闭",370,97,false);install=ActionButton("安装 / 修复",481,145,true);
        install.Click+=Run; cancel.Click+=delegate {if (busy) m.Cancel=true;else Close();};
        FormClosing+=delegate(object sender,FormClosingEventArgs e) {if(busy){e.Cancel=true;m.Cancel=true;closing=true;}};
        Shown+=Detect;
    }
    [STAThread] static int Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try {
            var m=new Manager(Manager.DefaultRoot,Manager.BaseUrl);
            if (args.Contains("--uninstall")) {
                if (MessageBox.Show("卸载在线版和已安装的组件？配置、参考文件、审查记录及成果会保留。",Manager.Title,
                    MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes) return 0;
                string tmp=Path.Combine(Path.GetTempPath(),"ReviewRemove-"+Guid.NewGuid().ToString("N")+".exe");
                File.Copy(Manager.Exe,tmp);
                Process.Start(tmp,"--remove-confirmed "+Process.GetCurrentProcess().Id);
                return 0;
            }
            using (var mutex=new Mutex(false,@"Local\AIPlanReviewOnlineInstall")) {
                if (!mutex.WaitOne(0)) throw new IOException("已有组件管理窗口正在运行。");
                try {
                    if (args.Length==2 && args[0]=="--remove-confirmed") {
                        try {using(var p=Process.GetProcessById(int.Parse(args[1]))) p.WaitForExit(5000);}
                        catch(ArgumentException) {}
                        m.Uninstall();
                        MessageBox.Show("在线版已卸载，个人资料保留在\n"+m.Root,Manager.Title);
                    } else Application.Run(new Window(m));
                } finally {mutex.ReleaseMutex();}
            }
            return 0;
        } catch (Exception ex) {MessageBox.Show(ex.Message,Manager.Title,MessageBoxButtons.OK,MessageBoxIcon.Error);return 1;}
    }
}
