using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Win32;
using System.Windows.Forms;
[assembly:AssemblyTitle("施工方案 AI 审查 · 在线安装与组件管理")]
[assembly:AssemblyVersion("5.1.0.0")]

public class Package {
    public string Id, Digest;
    public long Size;
    public bool Installed, Valid;
    public Dictionary<string,string> Files = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    public string Name { get { return Id + "-v" + Manager.Version + ".component"; } }
}

public class Manager {
    public const string Version = "5.1.0", Title = "施工方案 AI 审查（在线版）";
    public const string BaseUrl = "https://github.com/shanpi990/Ai-Plan-preparation/releases/download/v" + Version + "/";
    public const string Launcher = "施工方案AI审查.exe", Tool = "组件管理.exe";
    const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\AIPlanReviewOnline";
    public static readonly string DefaultRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AIPlanReviewOnline");
    public readonly string Root;
    readonly string url;
    public Dictionary<string,Package> Packages = new Dictionary<string,Package>();
    public Action<string,int> Report = delegate {};
    public volatile bool Cancel;
    public static string Exe { get { return typeof(Manager).Assembly.Location; } }
    public static string Desktop { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Title+".lnk"); } }
    public static string Menu { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), Title); } }
    public string At(string path) { return Path.Combine(Root,path.Replace('/','\\')); }
    public static string Format(long n) { return (n / 1048576.0).ToString("0.0")+" MiB"; }

    static byte[] Resource(string name) {
        using (var s=typeof(Manager).Assembly.GetManifestResourceStream(name))
        using (var buf=new MemoryStream()) { s.CopyTo(buf); return buf.ToArray(); }
    }
    static string Hash(string path) {
        using (var f=File.OpenRead(path))
        using (var h=SHA256.Create()) return BitConverter.ToString(h.ComputeHash(f)).Replace("-","").ToLowerInvariant();
    }
    public Manager(string root, string source) {
        Root=root; url=source;
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        byte[] data=Resource("catalog.gz");
        using (var rsa=new RSACryptoServiceProvider(new CspParameters(24) { Flags=CspProviderFlags.CreateEphemeralKey })) {
            rsa.ImportParameters(new RSAParameters {Modulus=Resource("catalog.key"),Exponent=new byte[]{1,0,1}});
            if (!rsa.VerifyData(data,"SHA256",Resource("catalog.sig"))) throw new InvalidDataException("组件清单签名验证失败。");
        }
        using (var reader=new StreamReader(new GZipStream(new MemoryStream(data), CompressionMode.Decompress))) {
            string row;
            while ((row=reader.ReadLine())!=null) {
                var fields=row.Split('\t');
                var id=fields[1];
                if (!Packages.ContainsKey(id)) Packages.Add(id,new Package { Id=id });
                var p=Packages[id];
                if (fields[0]=="P") {p.Size=long.Parse(fields[3]);p.Digest=fields[2];}
                else p.Files.Add(fields[3], fields[2]);
            }
        }
    }

    public static bool HasEdge() {
        foreach (var hive in new[]{RegistryHive.LocalMachine,RegistryHive.CurrentUser})
        using (var baseKey=RegistryKey.OpenBaseKey(hive,RegistryView.Registry32))
        using (var key=baseKey.OpenSubKey(@"SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}")) {
            System.Version v;
            if (key!=null && System.Version.TryParse(key.GetValue("pv") as string,out v) && v.Major>0) return true;
        }
        return false;
    }
    public void EnsureEdge() {
        if (HasEdge()) return;
        Report("正在通过微软安装 WebView2，请保持联网…",0);
        string setup=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".exe");
        try {
            File.WriteAllBytes(setup, Resource("edge"));
            using (var p=Process.Start(new ProcessStartInfo(setup,"/silent /install") {UseShellExecute=false,CreateNoWindow=true})) p.WaitForExit();
            if (!HasEdge()) throw new IOException("WebView2 安装失败。请检查网络或使用离线安装版。");
        } finally { try {DeleteFile(setup);} catch(IOException) {} }
    }
    public static bool Managed(string path) {return path.StartsWith("程序文件/") || path==Launcher;}
    public void Scan() {
        int count=0,total=Packages.Values.Sum(p=>p.Files.Count);
        foreach (var p in Packages.Values) {
            p.Installed=File.Exists(At(".components/"+p.Id));
            p.Valid=true;
            foreach (var pair in p.Files) {
                if (++count%250==0) Report("正在检查已安装文件…",count*100/total);
                var path=At(pair.Key);
                if (!File.Exists(path) || (Managed(pair.Key) && Hash(path)!=pair.Value)) {p.Valid=false; break;}
            }
            p.Installed |= p.Valid;
        }
    }
    void CheckCancel() { if (Cancel) throw new OperationCanceledException("已暂停。重新安装时会继续下载。"); }

    // Never append a full response to a partial file when a proxy ignores Range.
    void Transfer(Package p, string file) {
        long offset=File.Exists(file)?new FileInfo(file).Length:0;
        if (offset>=p.Size) return;
        var req=(HttpWebRequest)WebRequest.Create(url+p.Name);
        req.UserAgent="AIPlanReview/"+Version;
        req.Timeout=30000; req.ReadWriteTimeout=30000;
        if (offset>0) req.AddRange(offset);
        using (var res=(HttpWebResponse)req.GetResponse()) {
            if (res.StatusCode==HttpStatusCode.OK) offset=0;
            else if (res.StatusCode!=HttpStatusCode.PartialContent ||
                     res.Headers["Content-Range"]!="bytes "+offset+"-"+(p.Size-1)+"/"+p.Size)
                throw new InvalidDataException("服务器返回的下载区间不正确。");
            if (res.ContentLength>=0 && res.ContentLength!=p.Size-offset)
                throw new InvalidDataException("组件大小异常，请检查网络。");
            using (var input=res.GetResponseStream())
            using (var output=new FileStream(file,offset==0?FileMode.Create:FileMode.Append,FileAccess.Write)) {
                byte[] buf=new byte[131072];
                int n,prev=-1;
                while ((n=input.Read(buf,0,buf.Length))>0) {
                    CheckCancel();
                    if (offset+n>p.Size) throw new InvalidDataException("组件超出预期长度。");
                    output.Write(buf,0,n); offset+=n;
                    int percentage=(int)(100*offset/p.Size);
                    if (percentage!=prev) {
                        Report("下载 "+p.Id+"   "+Format(offset)+" / "+Format(p.Size),percentage);
                        prev=percentage;
                    }
                }
                if (offset!=p.Size) throw new EndOfStreamException("下载中断。");
            }
        }
    }
    public string Download(Package p) {
        Directory.CreateDirectory(At(".cache"));
        string file=At(".cache/"+p.Name+".part");
        for (int i=0;;i++) {
            CheckCancel();
            try {
                Transfer(p,file);
                if (new FileInfo(file).Length==p.Size && Hash(file)==p.Digest) return file;
                DeleteFile(file);
                throw new InvalidDataException("组件校验失败，已丢弃损坏的下载。");
            } catch (Exception e) {
                if (i>=2 || !(e is IOException || e is WebException || e is InvalidDataException)) throw;
                Report("下载未完成，正在重试…",0);
                Thread.Sleep(1000*(i+1));
            }
        }
    }
    public string[] Plan(string[] wanted) {
        return Packages.Values.Where(p=>wanted.Contains(p.Id) && !p.Valid).Select(p=>p.Id).ToArray();
    }
    static void MoveIn(string src,string dest) {
        Directory.CreateDirectory(Path.GetDirectoryName(dest));
        if (File.Exists(dest)) File.Replace(src,dest,null);
        else File.Move(src,dest);
    }
    public void Apply(string[] wanted) {
        if (!wanted.Contains("app") || !wanted.Contains("python")) throw new ArgumentException("缺少必选组件。");
        var pending=Plan(wanted).Select(id=>Packages[id]).ToArray();
        var cache=new Dictionary<string,string>();
        foreach (var p in pending) cache[p.Id]=Download(p);
        CheckCancel();
        string temp=At(".cache/"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(temp);
        try {
            foreach (var p in pending) {
                Report("正在解包并校验 "+p.Id+"…",0);
                using (var z=ZipFile.OpenRead(cache[p.Id])) {
                    int n=0;
                    foreach (var pair in p.Files) {
                        CheckCancel();
                        string path=Path.Combine(temp,pair.Key);
                        Directory.CreateDirectory(Path.GetDirectoryName(path));
                        var entry=z.GetEntry(pair.Key);
                        if (entry==null) throw new InvalidDataException("缺少 "+pair.Key);
                        entry.ExtractToFile(path);
                        if (Hash(path)!=pair.Value) throw new InvalidDataException("文件校验失败 "+pair.Key);
                        if (++n%100==0) Report("校验 "+p.Id+"…",100*n/p.Files.Count);
                    }
                }
            }
            CheckCancel();
            Report("正在写入文件，请勿退出…",95);
            foreach (var p in pending) {
                foreach (string name in p.Files.Keys) {
                    if (!Managed(name) && File.Exists(At(name))) continue;
                    MoveIn(Path.Combine(temp,name),At(name));
                }
                Directory.CreateDirectory(At(".components"));
                File.WriteAllText(At(".components/"+p.Id),p.Digest);
                p.Installed=p.Valid=true;
            }
            foreach (var p in Packages.Values.Where(p=>p.Installed && !wanted.Contains(p.Id) && (p.Id=="pages" || p.Id=="ocr"))) {
                RemovePackage(p);
                p.Valid=p.Installed=false;
            }
            Directory.CreateDirectory(At("运行数据"));
            var lines=Packages.Values.Where(p=>p.Installed).SelectMany(p=>p.Files)
                .Where(f=>f.Key.StartsWith("程序文件/")).Select(f=>f.Value+"  "+f.Key.Substring(5).Replace('/','\\'));
            File.WriteAllLines(Path.Combine(temp,"manifest"),lines);
            MoveIn(Path.Combine(temp,"manifest"),At("程序文件/manifest.sha256"));
            foreach (var path in cache.Values) DeleteFile(path);
        } finally { Directory.Delete(temp,true); }
    }
    static void DeleteFile(string file) {
        // Optional packages may never have been installed or already be removed.
        try { File.Delete(file); } catch (DirectoryNotFoundException) {}
    }
    void RemovePackage(Package p) {
        foreach (var path in p.Files.Keys.Where(Managed)) DeleteFile(At(path));
        DeleteFile(At(".components/"+p.Id));
        DeleteFile(At(".cache/"+p.Name+".part"));
        var dirs=new HashSet<string>();
        foreach (var file in p.Files.Keys.Where(Managed)) {
            for (var dir=Path.GetDirectoryName(At(file));dir!=Root && !String.IsNullOrEmpty(dir);dir=Path.GetDirectoryName(dir))
                dirs.Add(dir);
        }
        foreach (var dir in dirs.OrderByDescending(d=>d.Length))
            if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir);
    }
    public void RemoveFiles() {
        DeleteFile(At("程序文件/manifest.sha256"));
        foreach (var p in Packages.Values) RemovePackage(p);
        foreach (var folder in new[]{".cache",".components"}) {
            string path=At(folder);
            if (Directory.Exists(path) && !Directory.EnumerateFileSystemEntries(path).Any()) Directory.Delete(path);
        }
    }

    static void Link(string file,string target,string work) {
        dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
        dynamic link=shell.CreateShortcut(file);
        link.TargetPath=target;
        link.WorkingDirectory=work;
        link.Save();
    }
    public void Register() {
        string tool=At(Tool);
        if (!String.Equals(Exe,tool,StringComparison.OrdinalIgnoreCase)) {
            string staged=At(".components/manager.new");
            File.Copy(Exe,staged,true);
            MoveIn(staged,tool);
        }
        using (var key=Registry.CurrentUser.CreateSubKey(UninstallKey)) {
            key.SetValue("DisplayName",Title);
            key.SetValue("DisplayVersion",Version);
            key.SetValue("InstallLocation",Root);
            key.SetValue("DisplayIcon",At(Launcher));
            key.SetValue("UninstallString","\""+tool+"\" --uninstall");
            key.SetValue("ModifyPath","\""+tool+"\"");
        }
        Directory.CreateDirectory(Menu);
        Link(Desktop,At(Launcher),Root);
        Link(Path.Combine(Menu,Title+".lnk"),At(Launcher),Root);
        Link(Path.Combine(Menu,Tool+".lnk"),tool,Root);
        Link(Path.Combine(Menu,"打开资料目录.lnk"),Root,Root);
    }
    public bool Running() {
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(Launcher))) {
            try { if (String.Equals(p.MainModule.FileName,At(Launcher),StringComparison.OrdinalIgnoreCase)) return true; }
            catch (InvalidOperationException) {}
            catch (System.ComponentModel.Win32Exception) {}
            finally {p.Dispose();}
        }
        return false;
    }
    public void Uninstall() {
        if (Running()) throw new IOException("请先退出在线版客户端。");
        RemoveFiles();
        DeleteFile(Desktop);
        foreach (var name in new[]{Title,Tool,"打开资料目录"}) DeleteFile(Path.Combine(Menu,name+".lnk"));
        if (Directory.Exists(Menu) && !Directory.EnumerateFileSystemEntries(Menu).Any()) Directory.Delete(Menu);
        DeleteFile(At(Tool));
        Registry.CurrentUser.DeleteSubKeyTree(UninstallKey,false);
    }
}
