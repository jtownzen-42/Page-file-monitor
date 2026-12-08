using Microsoft.Win32;
using PagefileMonitor;
using System;

static partial class Tests
{
 static void WithRunKey(Action<RegistryKey> action)
 {
  string path=@"Software\PagefileMonitorTests\"+Guid.NewGuid().ToString("N");
  try{using(var key=Registry.CurrentUser.CreateSubKey(path))action(key);}
  finally{Registry.CurrentUser.DeleteSubKeyTree(@"Software\PagefileMonitorTests",false);}
 }
 static void StartupTests()
 {
  const string exe=@"C:\Program Files\PagefileMonitor\PagefileMonitor.exe";
  Test("Start in tray: the command quotes the path and adds --tray",()=>Assert(TrayStartup.Command(exe)=="\""+exe+"\" --tray"));
  Test("Start in tray: off until set, on after set, off after clear",()=>WithRunKey(run=>{
   Assert(!TrayStartup.IsEnabled(run,exe));
   TrayStartup.Set(run,exe,true);Assert(TrayStartup.IsEnabled(run,exe));Assert((string)run.GetValue(TrayStartup.ValueName)=="\""+exe+"\" --tray");
   TrayStartup.Set(run,exe,false);Assert(!TrayStartup.IsEnabled(run,exe) && run.GetValue(TrayStartup.ValueName)==null);
   TrayStartup.Set(run,exe,false);
  }));
  Test("Start in tray: an entry for another copy of the app does not count as on",()=>WithRunKey(run=>{
   TrayStartup.Set(run,@"D:\Downloads\PagefileMonitor.exe",true);
   Assert(!TrayStartup.IsEnabled(run,exe));
   Assert(TrayStartup.IsEnabled(run,@"d:\downloads\pagefilemonitor.exe"),"Paths compare without case");
  }));
  Test("Start in tray: other startup entries are left alone",()=>WithRunKey(run=>{
   run.SetValue("SomethingElse","x.exe");TrayStartup.Set(run,exe,true);TrayStartup.Set(run,exe,false);
   Assert((string)run.GetValue("SomethingElse")=="x.exe");
  }));
  Test("Start in tray: closing the window keeps the tray only while the setting is on",()=>{
   Assert(TrayStartup.KeepInTrayOnClose(true,false,false),"Setting on, window closed: stay in the tray");
   Assert(!TrayStartup.KeepInTrayOnClose(false,false,false),"Setting off: closing exits as before");
   Assert(!TrayStartup.KeepInTrayOnClose(true,true,false),"Exit dashboard from the tray menu exits");
   Assert(!TrayStartup.KeepInTrayOnClose(true,false,true),"Sign-out and shutdown are never blocked");
  });
  Test("Start in tray: only the first dashboard shows notifications",()=>{
   string name="Local\\PagefileMonitorTest."+Guid.NewGuid().ToString("N");
   using(var first=new NotificationOwner(name))using(var second=new NotificationOwner(name))
   {Assert(first.Owns && !second.Owns);}
   using(var again=new NotificationOwner(name))Assert(again.Owns,"Ownership is released on dispose");
  });
 }
}
