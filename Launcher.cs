using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyVersion("0.7.1.0")]
internal static class Launcher {
 const string ApiUrl="https://api.github.com/repos/tdwoodart-hue/screen-bridge/commits/main";
 const string RawBase="https://raw.githubusercontent.com/tdwoodart-hue/screen-bridge/";
 static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CustomerScreenBridge");
 static string LauncherPath {get{return Path.Combine(Root,"ScreenBridgeLauncher.exe");}}
 static string Pointer {get{return Path.Combine(Root,"current.txt");}}
 static string Versions {get{return Path.Combine(Root,"versions");}}
 static string LogPath {get{return Path.Combine(Root,"update.log");}}
 sealed class Release { public Version Version; public string Hash; }
 [STAThread] static void Main(string[] args){
  try { Directory.CreateDirectory(Root); Directory.CreateDirectory(Versions); bool first;
   using(Mutex m=new Mutex(true,"Local\\CustomerScreenBridgeLauncher",out first)){
    if(!first)return;
    if(args.Length==1 && args[0]=="--startup-on"){Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.Startup),true);return;}
    if(args.Length==1 && args[0]=="--startup-off"){Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.Startup),false);return;}
    if(AppRunning()){MessageBox.Show("Screen Bridge đang chạy. Đóng cửa sổ hiện tại rồi mở lại để cập nhật.","Screen Bridge");return;}
    if(args.Length==2 && args[0]=="--install"){Install(args[1]);return;}
    LaunchUpdate();
   }
  }catch(Exception e){Log("Error: "+e.Message);MessageBox.Show("Không mở được Screen Bridge: "+e.Message+"\nNhật ký: "+LogPath,"Screen Bridge");}
 }
 static bool AppRunning(){try{using(Mutex m=Mutex.OpenExisting("Local\\CustomerScreenBridge-v02")){bool free;try{free=m.WaitOne(0);}catch(AbandonedMutexException){free=true;}if(free){m.ReleaseMutex();return false;}return true;}}catch(WaitHandleCannotBeOpenedException){return false;}}
 static Release Parse(byte[] bytes){string[] lines=Encoding.UTF8.GetString(bytes).Trim().Split('|');Version v; if(lines.Length!=2||!Version.TryParse(lines[0],out v)||v.Revision<0||v.Major<0||v.ToString()!=lines[0]||lines[1].Length!=64)throw new InvalidDataException("Manifest không hợp lệ.");foreach(char c in lines[1])if(!Uri.IsHexDigit(c))throw new InvalidDataException("SHA256 không hợp lệ.");return new Release{Version=v,Hash=lines[1].ToLowerInvariant()};}
 static string Sha(byte[] b){using(SHA256 h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
 static string ParseCommit(string json){
  System.Text.RegularExpressions.Match m=System.Text.RegularExpressions.Regex.Match(json??"","^\\s*\\{\\s*\"sha\"\\s*:\\s*\"([0-9a-fA-F]{40})\"");
  if(!m.Success)throw new InvalidDataException("GitHub API không trả mã commit hợp lệ.");
  return m.Groups[1].Value.ToLowerInvariant();
 }
 static string PinnedUrl(string commit,string file){
  if(!System.Text.RegularExpressions.Regex.IsMatch(commit??"","\\A[0-9a-f]{40}\\z")||(file!="update.txt"&&file!="ScreenBridge.cs"))throw new InvalidDataException("Đường dẫn cập nhật không hợp lệ.");
  return RawBase+commit+"/"+file;
 }
 static byte[] Download(string url,int limit){
  ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;HttpWebRequest req=(HttpWebRequest)WebRequest.Create(url+"?t="+DateTime.UtcNow.Ticks);
  req.AllowAutoRedirect=false;req.Timeout=8000;req.ReadWriteTimeout=8000;req.UserAgent="CustomerScreenBridge-Updater/2";req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  if(url.StartsWith(ApiUrl,StringComparison.Ordinal))req.Accept="application/vnd.github+json";
  using(HttpWebResponse r=(HttpWebResponse)req.GetResponse()){if(r.StatusCode!=HttpStatusCode.OK||r.ContentLength>limit)throw new IOException("Tải cập nhật thất bại.");using(Stream st=r.GetResponseStream())using(MemoryStream ms=new MemoryStream()){byte[] buf=new byte[8192];int n;while((n=st.Read(buf,0,buf.Length))>0){if(ms.Length+n>limit)throw new IOException("Tệp vượt giới hạn.");ms.Write(buf,0,n);}return ms.ToArray();}}
 }
 sealed class Package {public Release Release;public byte[] Source;}
 static Package FetchLatest(Version old){
  Exception last=null;
  for(int attempt=1;attempt<=3;attempt++){
   try{
    string commit=ParseCommit(Encoding.UTF8.GetString(Download(ApiUrl,1048576)));
    Release r=Parse(Download(PinnedUrl(commit,"update.txt"),1024));
    Log("Checked commit "+commit+" version "+r.Version+"; installed "+old);
    if(r.Version<=old)return new Package{Release=r};
    byte[] source=Download(PinnedUrl(commit,"ScreenBridge.cs"),524288);
    if(Sha(source)!=r.Hash)throw new InvalidDataException("SHA256 không khớp.");
    return new Package{Release=r,Source=source};
   }catch(Exception ex){last=ex;Log("Update attempt "+attempt+": "+ex.Message);if(attempt<3)Thread.Sleep(1000*attempt);}
  }
  throw new IOException("Không tải được bản cập nhật sau 3 lần: "+(last==null?"":last.Message),last);
 }
 static Version Current(){try{Version v;if(Version.TryParse(File.ReadAllText(Pointer).Trim(),out v)&&v.Revision>=0&&File.Exists(Exe(v)))return v;}catch{}return null;}
 static string Exe(Version v){return Path.Combine(Versions,v.ToString(),"ScreenBridge.exe");}
 static void SetCurrent(Version v){string tmp=Pointer+".new";File.WriteAllText(tmp,v.ToString());if(File.Exists(Pointer))File.Replace(tmp,Pointer,Pointer+".bak");else File.Move(tmp,Pointer);}
 static void Compile(Release r,byte[] source){
  if(Sha(source)!=r.Hash)throw new InvalidDataException("SHA256 không khớp; không chạy bản tải về.");
  string stage=Path.Combine(Versions,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  try{string cs=Path.Combine(stage,"ScreenBridge.cs"),exe=Path.Combine(stage,"ScreenBridge.exe");File.WriteAllBytes(cs,source);
   string win=Environment.GetFolderPath(Environment.SpecialFolder.Windows);string csc=Path.Combine(win,"Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe");if(!File.Exists(csc))csc=Path.Combine(win,"Microsoft.NET\\Framework\\v4.0.30319\\csc.exe");if(!File.Exists(csc))throw new IOException("Không tìm thấy trình biên dịch .NET Framework.");
   string args="/nologo /target:winexe /codepage:65001 /out:\""+exe+"\" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll \""+cs+"\"";
   ProcessStartInfo pi=new ProcessStartInfo(csc,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
   using(Process p=Process.Start(pi)){StringBuilder output=new StringBuilder();p.OutputDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)lock(output)output.AppendLine(e.Data);};p.ErrorDataReceived+=delegate(object sender,DataReceivedEventArgs e){if(e.Data!=null)lock(output)output.AppendLine(e.Data);};p.BeginOutputReadLine();p.BeginErrorReadLine();if(!p.WaitForExit(30000)){try{p.Kill();}catch{}throw new IOException("Biên dịch quá thời gian.");}p.WaitForExit();if(p.ExitCode!=0)throw new IOException("Biên dịch lỗi: "+output.ToString());}
   if(AssemblyName.GetAssemblyName(exe).Version!=r.Version)throw new InvalidDataException("Phiên bản ứng dụng không khớp manifest.");
   string final=Path.Combine(Versions,r.Version.ToString());if(Directory.Exists(final))Directory.Delete(final,true);Directory.Move(stage,final);
  }finally{if(Directory.Exists(stage))try{Directory.Delete(stage,true);}catch{}}
 }
 static bool StartHealthy(Version v){string marker=Path.Combine(Root,"ready-"+Guid.NewGuid().ToString("N")+".txt");try{using(Process p=Process.Start(new ProcessStartInfo(Exe(v),"--ready \""+marker+"\""){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(Exe(v))})){Stopwatch sw=Stopwatch.StartNew();while(sw.ElapsedMilliseconds<15000){if(p.HasExited)return false;if(File.Exists(marker)){Thread.Sleep(600);return !p.HasExited;}Thread.Sleep(100);}if(!p.HasExited){try{p.Kill();p.WaitForExit(3000);}catch{}}return false;}}catch(Exception e){Log("Launch error: "+e.Message);return false;}finally{try{File.Delete(marker);}catch{}}}
 static void LaunchUpdate(){Version old=Current();if(old==null)throw new IOException("Chưa cài bản ứng dụng hợp lệ. Chạy Install.cmd lần đầu.");
  string warning=null;
  try{Package p=FetchLatest(old);Release r=p.Release;if(r.Version>old){Log("Downloading "+r.Version);Compile(r,p.Source);if(StartHealthy(r.Version)){SetCurrent(r.Version);Log("Updated to "+r.Version);return;}warning="Bản "+r.Version+" không khởi động được.";Log("New version did not start; using "+old);}}
  catch(Exception e){warning=e.Message;Log("Update skipped: "+e.Message);}
  if(!AppRunning()&&!StartHealthy(old))throw new IOException("Bản đang cài không khởi động được. Xem update.log.");
  if(warning!=null)MessageBox.Show("Đang dùng bản "+old+".\r\n"+warning+"\r\nCó thể thử lại bằng nút Khởi động lại / Cập nhật.\r\nNhật ký: "+LogPath,"Screen Bridge — Cập nhật",MessageBoxButtons.OK,MessageBoxIcon.Warning);
 }
 static void Install(string folder){Version old=Current();Release r=Parse(File.ReadAllBytes(Path.Combine(folder,"update.txt")));if(old!=null&&old>=r.Version){Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),true);LaunchUpdate();return;}
  Compile(r,File.ReadAllBytes(Path.Combine(folder,"ScreenBridge.cs")));
  string here=Assembly.GetExecutingAssembly().Location;if(!string.Equals(here,LauncherPath,StringComparison.OrdinalIgnoreCase))File.Copy(here,LauncherPath,true);
  Shortcut(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),true);
  string programs=Environment.GetFolderPath(Environment.SpecialFolder.Programs);if(Directory.Exists(programs))Shortcut(programs,true);
  if(!StartHealthy(r.Version)){if(old!=null&&StartHealthy(old)){Log("Install startup failed; kept "+old);return;}throw new IOException("Bản mới không khởi động được.");}
  SetCurrent(r.Version);Log("Installed "+r.Version);
 }
 static void Shortcut(string dir,bool enabled){if(string.IsNullOrEmpty(dir)||!Directory.Exists(dir))return;string path=Path.Combine(dir,"Screen Bridge.lnk");if(!enabled){if(File.Exists(path))File.Delete(path);return;}Type t=Type.GetTypeFromProgID("WScript.Shell");object shell=Activator.CreateInstance(t);object link=t.InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{path});Type lt=link.GetType();lt.InvokeMember("TargetPath",BindingFlags.SetProperty,null,link,new object[]{LauncherPath});lt.InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,link,new object[]{Root});lt.InvokeMember("Description",BindingFlags.SetProperty,null,link,new object[]{"Screen Bridge - customer reply assistant"});lt.InvokeMember("Save",BindingFlags.InvokeMethod,null,link,null);}
 static void Log(string s){try{if(File.Exists(LogPath)&&new FileInfo(LogPath).Length>131072)File.Delete(LogPath);File.AppendAllText(LogPath,DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
}
