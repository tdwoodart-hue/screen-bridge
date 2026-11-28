using System;
using System.IO;
using System.Net;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Text.RegularExpressions;
using System.Threading;

class PilotUpdater {
 const string Repo="tdwoodart-hue/screen-bridge", Origin="chrome-extension://jicnihpeljnfoclifbhoeecocalojmpf/";
 const string Key="MIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEA2aA5FF/RdB33TOWaLIl3+aRPwmA1b23amzgTRrPxZ7IuFpc+tnL2etPqZpMRROvNGX8m+1RRxynSK2UyXsFZLpRkl4qWdiFgfVNUoa+1wrzmbVzMcS8iL5aPkr6jqhq0+6KpfuSloXCcwtGdxZ7TZlpR4tzTnOhX+eaZlSurVNGgegWDB9gghG/80IiSzqdNF6an1jW4zgC9RLh/rxbdbDrCE6IIaVMIQIiUm6un1BTSNjHiNpAKO4ViIzq6mTIk1VMf6H3/F9QXujh1CNXTtMlT91FJu76UOn9+oD0TaBlut93EU6K+Q7eSSSz2NiIH2Yeg9tJSp7OFl4Idwqs/ywIDAQAB";
 static readonly string[] Names={"background.js","pilot.js","manifest.json"};
 static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CustomerScreenBridge","AutoPilot");
 static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=1048576};
 static Dictionary<string,object> Obj(string s){return Json.Deserialize<Dictionary<string,object>>(s);}
 static string Str(Dictionary<string,object> o,string k){object v;return o.TryGetValue(k,out v)?v as string:null;}
 static string Hash(byte[] b){using(SHA256 h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
 static Version Ver(string s){Version v;if(s==null||!Regex.IsMatch(s,@"^\d+\.\d+\.\d+$")||!Version.TryParse(s,out v)||v.ToString()!=s)throw new InvalidDataException("Bad version");return v;}
 static byte[] Get(string url,int max){
  ServicePointManager.SecurityProtocol=(SecurityProtocolType)3072;
  HttpWebRequest q=(HttpWebRequest)WebRequest.Create(url+"?t="+DateTime.UtcNow.Ticks);
  q.UserAgent="ScreenBridge-Pilot/1";q.Accept="application/vnd.github+json";q.AllowAutoRedirect=false;q.Timeout=6000;q.ReadWriteTimeout=6000;
  q.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
  using(HttpWebResponse r=(HttpWebResponse)q.GetResponse())using(Stream st=r.GetResponseStream())using(MemoryStream m=new MemoryStream()){
   byte[] b=new byte[8192];int n;while((n=st.Read(b,0,b.Length))>0){if(m.Length+n>max)throw new IOException("Download too large");m.Write(b,0,n);}return m.ToArray();
  }
 }
 static Dictionary<string,object> Parse(byte[] b){return Obj(Encoding.UTF8.GetString(b).TrimStart('\uFEFF'));}
 static string Commit(byte[] b){string sha=Str(Parse(b),"sha");if(sha==null||!Regex.IsMatch(sha,@"\A[0-9a-f]{40}\z"))throw new InvalidDataException("Bad commit");return sha;}
 static string Base(string sha){return "https://raw.githubusercontent.com/"+Repo+"/"+sha+"/pilot/";}
 static Dictionary<string,object> Release(byte[] bytes,out Version version){
  var m=Parse(bytes);version=Ver(Str(m,"version"));var files=m["files"] as Dictionary<string,object>;
  if(files==null||files.Count!=Names.Length)throw new InvalidDataException("Bad files");
  foreach(string n in Names){string h=Str(files,n);if(h==null||!Regex.IsMatch(h,@"\A[0-9a-f]{64}\z"))throw new InvalidDataException("Bad hash");}return files;
 }
 static void ValidateManifest(byte[] bytes,Version v){
  var m=Parse(bytes);if(Convert.ToInt32(m["manifest_version"])!=3||Ver(Str(m,"version"))!=v||Str(m,"key")!=Key)throw new InvalidDataException("Manifest identity changed");
  var permitted=new HashSet<string>(new[]{"activeTab","scripting","alarms","storage","nativeMessaging"});
  var permissions=m["permissions"] as System.Collections.ArrayList;
  // JavaScriptSerializer may return object[] or ArrayList, accept only the exact permission set.
  var enumerable=m["permissions"] as System.Collections.IEnumerable;
  if(enumerable==null)throw new InvalidDataException("Permissions missing");
  foreach(object p in enumerable){if(!(p is string)||!permitted.Remove((string)p))throw new InvalidDataException("Permission changed");}
  if(permitted.Count!=0)throw new InvalidDataException("Permission changed");
  var allowed=new HashSet<string>(new[]{"manifest_version","name","version","description","key","permissions","action","background"});
  foreach(string k in m.Keys)if(!allowed.Contains(k))throw new InvalidDataException("Unexpected manifest field "+k);
  var bg=m["background"] as Dictionary<string,object>;if(bg==null||bg.Count!=1||Str(bg,"service_worker")!="background.js")throw new InvalidDataException("Bad service worker");
 }
 static Version Installed(string target){string p=Path.Combine(target,"manifest.json");return File.Exists(p)?Ver(Str(Parse(File.ReadAllBytes(p)),"version")):new Version(0,0,0);}
 static void Apply(string root,Version v,Dictionary<string,object> hashes,Dictionary<string,byte[]> contents){
  string target=Path.Combine(root,"extension"),stage=Path.Combine(root,"stage-"+Guid.NewGuid().ToString("N")),backup=Path.Combine(root,"backup");
  foreach(string n in Names){if(!contents.ContainsKey(n)||Hash(contents[n])!=Str(hashes,n))throw new InvalidDataException("SHA256 mismatch: "+n);}
  ValidateManifest(contents["manifest.json"],v);
  Directory.CreateDirectory(root);Directory.CreateDirectory(stage);
  try{
   foreach(string n in Names)File.WriteAllBytes(Path.Combine(stage,n),contents[n]);
   if(Directory.Exists(backup))Directory.Delete(backup,true);
   Directory.CreateDirectory(backup);Directory.CreateDirectory(target);
   foreach(string n in Names){string p=Path.Combine(target,n);if(File.Exists(p))File.Copy(p,Path.Combine(backup,n));}
   try{
    foreach(string n in Names){string p=Path.Combine(target,n),src=Path.Combine(stage,n);if(File.Exists(p))File.Replace(src,p,null);else File.Move(src,p);}
   }catch{foreach(string n in Names){string p=Path.Combine(target,n),old=Path.Combine(backup,n);if(File.Exists(old))File.Copy(old,p,true);else if(File.Exists(p))File.Delete(p);}throw;}
  }finally{if(Directory.Exists(stage))Directory.Delete(stage,true);}
 }
 static string Update(string root){
  Directory.CreateDirectory(root);
  using(Mutex m=new Mutex(false,"Local\\ScreenBridgePilotUpdater")){
   if(!m.WaitOne(1000))throw new IOException("Update busy");
   try{
    string target=Path.Combine(root,"extension");Version installed=Installed(target);
    string sha=Commit(Get("https://api.github.com/repos/"+Repo+"/commits/main",1048576)),url=Base(sha);
    Version v;var hashes=Release(Get(url+"release.json",8192),out v);
    if(v<=installed)return installed.ToString();
    var content=new Dictionary<string,byte[]>();foreach(string n in Names)content[n]=Get(url+n,262144);
    Apply(root,v,hashes,content);Log("Installed "+v+" from "+sha);return v.ToString();
   }finally{m.ReleaseMutex();}
  }
 }
 static void Log(string s){try{Directory.CreateDirectory(Root);File.AppendAllText(Path.Combine(Root,"update.log"),DateTime.Now.ToString("s")+" "+s+Environment.NewLine);}catch{}}
 static byte[] ReadExact(Stream s,int count){byte[] b=new byte[count];int offset=0;while(offset<count){int n=s.Read(b,offset,count-offset);if(n<=0)throw new EndOfStreamException();offset+=n;}return b;}
 static void Respond(object value){byte[] b=Encoding.UTF8.GetBytes(Json.Serialize(value));using(Stream s=Console.OpenStandardOutput()){byte[] l=BitConverter.GetBytes(b.Length);s.Write(l,0,l.Length);s.Write(b,0,b.Length);s.Flush();}}
 static int Main(string[] args){
  if(args.Length==1&&args[0]=="--install"){try{Console.WriteLine("Installed "+Update(Root));return 0;}catch(Exception e){Log(e.Message);Console.Error.WriteLine(e.Message);return 1;}}
  if(args.Length==1&&args[0]=="--self-test")return SelfTest();
  if(args.Length<1||args[0]!=Origin)return 2;
  try{
   using(Stream s=Console.OpenStandardInput()){int n=BitConverter.ToInt32(ReadExact(s,4),0);if(n<=0||n>1024)throw new InvalidDataException("Bad request");var req=Parse(ReadExact(s,n));if(req.Count!=1||Str(req,"op")!="check")throw new InvalidDataException("Unsupported request");}
   Respond(new{ok=true,version=Update(Root)});return 0;
  }catch(Exception e){Log(e.Message);Respond(new{ok=false,error=e.Message});return 1;}
 }
 static int SelfTest(){
  string dir=Path.Combine(Path.GetTempPath(),"sb-pilot-test-"+Guid.NewGuid().ToString("N"));
  try{
   var data=new Dictionary<string,byte[]>();var hashes=new Dictionary<string,object>();
   data["background.js"]=Encoding.UTF8.GetBytes("test");data["pilot.js"]=Encoding.UTF8.GetBytes("test2");
   var m=new Dictionary<string,object>{{"manifest_version",3},{"version","0.1.2"},{"key",Key},{"permissions",new[]{"activeTab","scripting","alarms","storage","nativeMessaging"}},{"background",new Dictionary<string,object>{{"service_worker","background.js"}}}};
   data["manifest.json"]=Encoding.UTF8.GetBytes(Json.Serialize(m));foreach(string n in Names)hashes[n]=Hash(data[n]);
   Apply(dir,new Version(0,1,2),hashes,data);if(Installed(Path.Combine(dir,"extension"))!=new Version(0,1,2))throw new Exception("Install failed");
   data["pilot.js"]=Encoding.UTF8.GetBytes("wrong");try{Apply(dir,new Version(0,1,2),hashes,data);throw new Exception("Bad hash accepted");}catch(InvalidDataException){}
   if(File.ReadAllText(Path.Combine(dir,"extension","pilot.js"))!="test2")throw new Exception("Old file changed");
   m["version"]="0.1.3";data["manifest.json"]=Encoding.UTF8.GetBytes(Json.Serialize(m));foreach(string n in Names)hashes[n]=Hash(data[n]);
   Apply(dir,new Version(0,1,3),hashes,data);if(File.ReadAllText(Path.Combine(dir,"backup","pilot.js"))!="test2")throw new Exception("Backup failed");
   m["permissions"]=new[]{"tabs"};try{ValidateManifest(Encoding.UTF8.GetBytes(Json.Serialize(m)),new Version(0,1,3));throw new Exception("Privilege escalation accepted");}catch(InvalidDataException){}
   Console.WriteLine("PASS: install, bad hash, preserve old files, update backup, reject permission change");return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{if(Directory.Exists(dir))Directory.Delete(dir,true);}
 }
}
