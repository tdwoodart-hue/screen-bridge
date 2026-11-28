using System;
using System.Reflection;
using System.Windows.Forms;
using System.IO;
class SmokeTests {
 [STAThread] static int Main(string[] args) {
  string stage=Path.Combine(Path.GetTempPath(),"ScreenBridgeTests-"+Guid.NewGuid().ToString("N"));
  try {
   Assembly a=Assembly.LoadFrom(args[0]); Type t=a.GetType("CustomerScreenBridge.Bridge",true);
   MethodInfo m=t.GetMethod("SelfCheck",BindingFlags.Static|BindingFlags.NonPublic);
   string report=(string)m.Invoke(null,null);Console.WriteLine(report);
   if(!report.StartsWith("10/10")||report.Contains("FAIL"))return 1;
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   using(Form f=(Form)Activator.CreateInstance(t,true)){
    if(!f.Text.Contains("0.8.0"))return 2;
    Console.WriteLine("PASS: constructor and version");
   }
   byte[] embedded=Convert.FromBase64String((string)t.GetField("LauncherUpgradeSource",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null));
   if(Convert.ToBase64String(embedded)!=Convert.ToBase64String(File.ReadAllBytes("Launcher.cs")))throw new Exception("Embedded launcher differs");
   Console.WriteLine("PASS: embedded launcher source matches repository");
   string compiled=(string)t.GetMethod("CompileLauncherUpgrade",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{stage});
   if(AssemblyName.GetAssemblyName(compiled).Version!=new Version(0,7,1,0))throw new Exception("Wrong launcher version");
   Console.WriteLine("PASS: app launcher migration compilation");
   string installedDir=Path.Combine(stage,"installed");Directory.CreateDirectory(installedDir);
   string installed=Path.Combine(installedDir,"ScreenBridgeLauncher.exe");
   byte[] legacy=File.ReadAllBytes(Assembly.GetExecutingAssembly().Location);
   File.WriteAllBytes(installed,legacy);
   using(Form f=(Form)Activator.CreateInstance(t,true)){
    MethodInfo migrate=t.GetMethod("EnsureLauncherUpgrade",BindingFlags.Instance|BindingFlags.NonPublic);
    migrate.Invoke(f,new object[]{installed});
    if(AssemblyName.GetAssemblyName(installed).Version!=new Version(0,7,1,0))throw new Exception("Migration failed");
    string[] backups=Directory.GetFiles(installedDir,"ScreenBridgeLauncher.exe.bak-*");
    if(backups.Length!=1||Convert.ToBase64String(File.ReadAllBytes(backups[0]))!=Convert.ToBase64String(legacy))throw new Exception("Migration backup failed");
    migrate.Invoke(f,new object[]{installed});
    if(Directory.GetFiles(installedDir,"ScreenBridgeLauncher.exe.bak-*").Length!=1)throw new Exception("Repeated migration");
    FieldInfo pending=t.GetField("pricePending",BindingFlags.Instance|BindingFlags.NonPublic);
    pending.SetValue(f,true);
    t.GetMethod("InvalidateReply",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,null);
    if((bool)pending.GetValue(f))throw new Exception("Price reminder did not clear");
   }
   Console.WriteLine("PASS: replace legacy launcher, preserve backup, repeated migration no-op, clear price reminder");
   Type lt=Assembly.LoadFrom(compiled).GetType("Launcher",true);
   MethodInfo parse=lt.GetMethod("ParseCommit",BindingFlags.Static|BindingFlags.NonPublic),url=lt.GetMethod("PinnedUrl",BindingFlags.Static|BindingFlags.NonPublic);
   string sha="0123456789abcdef0123456789abcdef01234567";
   string actual=(string)parse.Invoke(null,new object[]{"{\"sha\":\""+sha.ToUpperInvariant()+"\",\"commit\":{}}" });
   if(actual!=sha)throw new Exception("Commit parse failed");
   if((string)url.Invoke(null,new object[]{sha,"ScreenBridge.cs"})!="https://raw.githubusercontent.com/tdwoodart-hue/screen-bridge/"+sha+"/ScreenBridge.cs")throw new Exception("Pinned URL mismatch");
   Console.WriteLine("PASS: parse commit and pinned source URL");
   try{parse.Invoke(null,new object[]{"{\"message\":\"rate limit\"}"});throw new Exception("Invalid response accepted");}catch(TargetInvocationException ex){if(!(ex.InnerException is InvalidDataException))throw;}
   try{url.Invoke(null,new object[]{"main","update.txt"});throw new Exception("Unpinned URL accepted");}catch(TargetInvocationException ex){if(!(ex.InnerException is InvalidDataException))throw;}
   try{url.Invoke(null,new object[]{sha,"../Launcher.cs"});throw new Exception("Unexpected filename accepted");}catch(TargetInvocationException ex){if(!(ex.InnerException is InvalidDataException))throw;}
   Console.WriteLine("PASS: reject invalid commit, branch and filename");
   MethodInfo can=t.GetMethod("CanStage",BindingFlags.Static|BindingFlags.NonPublic);
   object[][] gates={new object[]{true,false,(uint)12,(uint)13,true},new object[]{false,false,(uint)12,(uint)13,true},new object[]{true,true,(uint)12,(uint)13,true},new object[]{true,false,(uint)12,(uint)12,true},new object[]{true,false,(uint)12,(uint)13,false}};
   for(int i=0;i<gates.Length;i++)if((bool)can.Invoke(null,gates[i])!=(i==0))throw new Exception("Stage gate "+i);
   using(Form form=(Form)Activator.CreateInstance(t,true)){
    MethodInfo stageReply=t.GetMethod("StageReply",BindingFlags.Instance|BindingFlags.NonPublic);
    FieldInfo pending=t.GetField("pricePending",BindingFlags.Instance|BindingFlags.NonPublic),raw=t.GetField("stagedRaw",BindingFlags.Instance|BindingFlags.NonPublic);
    if(!(bool)stageReply.Invoke(form,new object[]{"Dạ shop gửi bảng giá.\n[BANG_GIA]"})||!(bool)pending.GetValue(form)||!((string)raw.GetValue(form)).Contains("[BANG_GIA]"))throw new Exception("Stage price reply failed");
    if((bool)stageReply.Invoke(form,new object[]{"KHÔNG CẦN TRẢ LỜI"})||(bool)pending.GetValue(form)||(string)raw.GetValue(form)!="")throw new Exception("Skip did not clear");
    if(!(bool)stageReply.Invoke(form,new object[]{"Dạ shop chào bạn."}))throw new Exception("Stage normal failed");
    t.GetMethod("InvalidateReply",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);
    if((string)raw.GetValue(form)!=""||(bool)pending.GetValue(form))throw new Exception("Invalidation failed");
   }
   Console.WriteLine("PASS: 5 receive gates and 3 staged reply cases");
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 3;}
  finally{try{if(Directory.Exists(stage))Directory.Delete(stage,true);}catch{}}
 }
}
