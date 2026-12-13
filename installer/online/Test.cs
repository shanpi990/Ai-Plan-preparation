using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Drawing;
using System.Windows.Forms;

class OnlineTest {
    static void Check(bool ok,string msg) {if(!ok) throw new Exception(msg);}
    [STAThread] static int Main(string[] args) {
        try {
            string root=Path.GetFullPath(args[0]);
            var m=new Manager(root,args[1]);
            var minimal=new[]{"app","python","samples"};
            var all=m.Packages.Keys.ToArray();
            if (args[2]=="window") {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var t=typeof(Manager).Assembly.GetType("Window");
                using (var form=(Form)Activator.CreateInstance(t,m)) {
                    form.ShowInTaskbar=false;
                    form.Opacity=0;form.Show();
                    for (int i=0;i<30;i++) {Application.DoEvents();System.Threading.Thread.Sleep(25);}
                    using (var b=new Bitmap(form.Width,form.Height)) {
                        form.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));
                        b.Save(Path.Combine(root,"preview.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    form.Close();
                }
                return 0;
            }
            m.Scan();
            Console.WriteLine("WebView2="+Manager.HasEdge()+"; plan="+String.Join(",",m.Plan(all)));
            if (args[2]=="integration") {
                const string key=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Uninstall\AIPlanReviewOnline";
                Check(!File.Exists(Manager.Desktop) && !Directory.Exists(Manager.Menu)
                      && Microsoft.Win32.Registry.GetValue(key,"InstallLocation",null)==null,"existing installation");
                m.Apply(minimal);
                try {
                    m.Register();
                    Check(File.Exists(Manager.Desktop) && File.Exists(m.At(Manager.Tool))
                          && File.Exists(Path.Combine(Manager.Menu,Manager.Tool+".lnk"))
                          && (string)Microsoft.Win32.Registry.GetValue(key,"InstallLocation",null)==root,"registration");
                } finally {m.Uninstall();}
                Check(!File.Exists(Manager.Desktop) && !Directory.Exists(Manager.Menu)
                      && Microsoft.Win32.Registry.GetValue(key,"InstallLocation",null)==null,"cleanup");
                Console.WriteLine("shortcuts, registration and uninstall passed");
            }
            if (args[2]=="public") {
                m.Apply(minimal);
                m.Scan();
                Check(m.Plan(minimal).Length==0,"public download");
            }
            if (args[2]=="core") {
                Check(m.Plan(minimal).Length==3,"fresh install");
                bool refused=false;
                try {new Manager(root,args[1]+"bad/").Download(m.Packages["app"]);}
                catch(InvalidDataException) {refused=true;}
                Check(refused,"corrupt file was not rejected");
                Console.WriteLine("corrupt package rejected");
                m.Report=delegate(string s,int pc) {if(s.Contains("python") && pc>10) m.Cancel=true;};
                try {m.Apply(minimal);throw new Exception("pause failed");}
                catch(OperationCanceledException) {}
                Check(!File.Exists(m.At(Manager.Launcher)),"incomplete installation");
                m.Report=delegate{};m.Cancel=false;m.Apply(minimal);m.Scan();
                Check(m.Plan(minimal).Length==0 && m.Plan(all).Length==2,"minimal");
                File.WriteAllText(m.At("配置文件/施工术语表_v1.txt"),"test");
                File.WriteAllText(m.At("审查记录/用户文件.keep"),"test");
                File.WriteAllText(m.At("程序文件/客户端界面_v1.js"),"bad");
                m.Scan();
                Check(m.Plan(minimal).SequenceEqual(new[]{"app"}),"repair detection");
                m.Apply(minimal);m.Scan();
                Check(m.Plan(minimal).Length==0,"repair");
                Console.WriteLine("pause, resume and app-only repair passed");
            }
            if (args[2]=="full") {
                m.Apply(all);m.Scan();
                Check(m.Plan(all).Length==0,"optional components");
                Console.WriteLine("all components verified");
            }
            if (args[2]=="remove") {
                m.Apply(minimal);m.Scan();
                Check(m.Plan(all).Length==2 && m.Plan(minimal).Length==0,"remove optional");
                m.RemoveFiles();
                Check(!File.Exists(m.At(Manager.Launcher)) && File.ReadAllText(m.At("配置文件/施工术语表_v1.txt"))=="test" &&
                      File.ReadAllText(m.At("审查记录/用户文件.keep"))=="test","user data");
                Console.WriteLine("removal and data retention passed");
            }
            return 0;
        } catch(Exception ex) {Console.Error.WriteLine(ex);return 1;}
    }
}
