using System;

namespace PagefileMonitor
{
 // Cleared also means "no alert is active".
 public enum AlertLevel {Cleared,Warning,Critical}
 public sealed class Alert
 {
  public long Time {get;set;}
  public AlertLevel Level {get;set;}
  public double Percent {get;set;}
  public string Message {get;set;}
 }
 public static class AlertFeed
 {
  public const int Keep=20;
  public static void Add(System.Collections.Generic.List<Alert> log,Alert alert){log.Add(alert);if(log.Count>Keep)log.RemoveRange(0,log.Count-Keep);}
  // The newest alert raised after `seen`, or null. Advances `seen` past everything returned, so one refresh shows one notification.
  public static Alert Unseen(System.Collections.Generic.IEnumerable<Alert> log,ref long seen)
  {
   Alert newest=null;
   if(log!=null)foreach(var a in log)if(a!=null && a.Time>seen && (newest==null || a.Time>=newest.Time))newest=a;
   if(newest!=null)seen=newest.Time;
   return newest;
  }
 }
 // Turns one-second commit samples into early warnings. Pure state machine: no clock, no I/O.
 public sealed class AlertTracker
 {
  public const double WarnPercent=85,CriticalPercent=95,ClearPercent=80;
  // A level must hold this many consecutive one-second samples before it is shown.
  public const int SustainSamples=5;
  // The same level is not shown twice within this window, so memory hovering at a threshold does not nag.
  public const long QuietSeconds=15*60;
  // Samples further apart than this are not consecutive.
  const long MaxStep=2;

  public AlertLevel Level {get;private set;}
  long lastTime=long.MinValue,warnSince=long.MinValue,criticalSince=long.MinValue,lastWarnShown=long.MinValue,lastCriticalShown=long.MinValue;
  bool shownThisEpisode;

  public Alert Observe(long time,long commit,long limit)
  {
   // A clock set backwards starts a new timeline instead of silencing alerts until it catches up.
   if(time<=lastTime){Reset();lastTime=time;return null;}
   if(limit<=0 || commit<0){Reset();lastTime=time;return null;}
   if(time-lastTime>MaxStep)Reset();
   lastTime=time;
   double percent=commit*100.0/limit;

   warnSince=percent>=WarnPercent?(warnSince==long.MinValue?time:warnSince):long.MinValue;
   criticalSince=percent>=CriticalPercent?(criticalSince==long.MinValue?time:criticalSince):long.MinValue;
   bool critical=criticalSince!=long.MinValue && time-criticalSince+1>=SustainSamples;
   bool warning=warnSince!=long.MinValue && time-warnSince+1>=SustainSamples;

   if(critical && Level!=AlertLevel.Critical)
   {
    Level=AlertLevel.Critical;
    if(Recent(lastCriticalShown,time))return null;
    lastCriticalShown=lastWarnShown=time;shownThisEpisode=true;
    return Make(time,AlertLevel.Critical,percent,"Committed memory is "+Whole(percent)+" of the commit limit. Programs can fail or crash at 100%. Save your work and close what you can.");
   }
   if(Level==AlertLevel.Critical && percent<CriticalPercent)Level=AlertLevel.Warning;
   if(warning && Level==AlertLevel.Cleared)
   {
    Level=AlertLevel.Warning;
    if(Recent(lastWarnShown,time))return null;
    lastWarnShown=time;shownThisEpisode=true;
    return Make(time,AlertLevel.Warning,percent,"Committed memory is "+Whole(percent)+" of the commit limit. Programs can fail or crash if it reaches 100%.");
   }
   if(Level!=AlertLevel.Cleared && percent<ClearPercent)
   {
    Level=AlertLevel.Cleared;bool shown=shownThisEpisode;shownThisEpisode=false;
    return shown?Make(time,AlertLevel.Cleared,percent,"Committed memory is back to "+Whole(percent)+" of the commit limit."):null;
   }
   return null;
  }
  void Reset(){warnSince=criticalSince=long.MinValue;}
  static bool Recent(long shown,long time)=>shown!=long.MinValue && time>=shown && time-shown<QuietSeconds;
  static string Whole(double percent)=>Math.Floor(percent).ToString("F0")+"%";
  static Alert Make(long time,AlertLevel level,double percent,string message)=>new Alert{Time=time,Level=level,Percent=percent,Message=message};
 }
}
