using Microsoft.Win32;
using System;
using System.Threading;
namespace PagefileMonitor
{
 // Opt-in "start in the tray when I sign in", stored in the user's own Run key. No administrator rights needed.
 public static class TrayStartup
 {
  public const string RunPath=@"Software\Microsoft\Windows\CurrentVersion\Run",ValueName="PagefileMonitor",Switch="--tray";
  public static string Command(string exe)=>"\""+exe+"\" "+Switch;
  public static bool IsEnabled(RegistryKey run,string exe)=>string.Equals(run.GetValue(ValueName) as string,Command(exe),StringComparison.OrdinalIgnoreCase);
  public static void Set(RegistryKey run,string exe,bool on)
  {
   if(on)run.SetValue(ValueName,Command(exe),RegistryValueKind.String);
   else run.DeleteValue(ValueName,false);
  }
 }
 // Several dashboards may run at once (one in the tray, one opened by hand). Only the first shows notifications.
 public sealed class NotificationOwner:IDisposable
 {
  public const string DefaultName="Local\\PagefileMonitor.Notifications";
  readonly Mutex mutex;
  public bool Owns {get;}
  public NotificationOwner(string name=DefaultName){bool created;mutex=new Mutex(true,name,out created);Owns=created;}
  public void Dispose(){if(Owns)try{mutex.ReleaseMutex();}catch(ApplicationException){}mutex.Dispose();}
 }
}
