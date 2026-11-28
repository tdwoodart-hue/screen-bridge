using System;
using System.Reflection;
using System.Windows.Forms;
class SmokeTests {
 [STAThread] static int Main(string[] args) {
  try {
   Assembly a=Assembly.LoadFrom(args[0]); Type t=a.GetType("CustomerScreenBridge.Bridge",true);
   MethodInfo m=t.GetMethod("SelfCheck",BindingFlags.Static|BindingFlags.NonPublic);
   string report=(string)m.Invoke(null,null);Console.WriteLine(report);
   if(!report.StartsWith("10/10")||report.Contains("FAIL"))return 1;
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   using(Form f=(Form)Activator.CreateInstance(t,true)){
    if(!f.Text.Contains("0.7.0"))return 2;
    Console.WriteLine("PASS: constructor and version");
   }
   return 0;
  }catch(Exception e){Console.Error.WriteLine(e);return 3;}
 }
}
