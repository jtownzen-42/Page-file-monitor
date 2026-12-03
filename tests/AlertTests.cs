using PagefileMonitor;
using System;
using System.Collections.Generic;
using System.Linq;

static partial class Tests
{
 const long Limit=100L*1024*1024*1024;
 // Feeds one sample per second at the given percentages of the commit limit and returns what each sample raised.
 static List<Alert> Feed(AlertTracker t,long start,params double[] percents)
 {
  var raised=new List<Alert>();
  for(int i=0;i<percents.Length;i++)raised.Add(t.Observe(start+i,(long)(Limit*percents[i]/100),Limit));
  return raised;
 }
 static int[] Raised(List<Alert> raised)=>Enumerable.Range(0,raised.Count).Where(i=>raised[i]!=null).ToArray();
 static double[] Run(double percent,int seconds)=>Enumerable.Repeat(percent,seconds).ToArray();

 static void AlertTests()
 {
  Test("Alert: a spike shorter than five seconds stays silent",()=>{
   var r=Feed(new AlertTracker(),1000,90,90,90,90,70,90,90,90,90,70);
   Assert(Raised(r).Length==0);
  });
  Test("Alert: five seconds at 85% or more raises one warning",()=>{
   var r=Feed(new AlertTracker(),1000,Run(90,8));
   Assert(Raised(r).SequenceEqual(new[]{4}),"Raised at "+string.Join(",",Raised(r)));
   Assert(r[4].Level==AlertLevel.Warning && r[4].Time==1004 && Math.Abs(r[4].Percent-90)<0.01);
   Assert(r[4].Message.Contains("90%"),r[4].Message);
  });
  Test("Alert: exactly 85% counts, just under does not",()=>{
   Assert(Raised(Feed(new AlertTracker(),1000,Run(85,5))).SequenceEqual(new[]{4}));
   Assert(Raised(Feed(new AlertTracker(),1000,Run(84.9,20))).Length==0);
  });
  Test("Alert: a collection gap restarts the five-second count",()=>{
   var t=new AlertTracker();long L=Limit,c=(long)(Limit*.9);
   Assert(t.Observe(1000,c,L)==null && t.Observe(1001,c,L)==null && t.Observe(1002,c,L)==null);
   Assert(t.Observe(1010,c,L)==null && t.Observe(1011,c,L)==null && t.Observe(1012,c,L)==null && t.Observe(1013,c,L)==null);
   var a=t.Observe(1014,c,L);Assert(a!=null && a.Level==AlertLevel.Warning);
  });
  Test("Alert: warning stays until below 80%, then one all-clear",()=>{
   var t=new AlertTracker();Feed(t,1000,Run(90,5));
   Assert(Raised(Feed(t,1005,Run(82,30))).Length==0,"82% must not clear or re-warn");
   var r=Feed(t,1035,79,79);
   Assert(Raised(r).SequenceEqual(new[]{0}) && r[0].Level==AlertLevel.Cleared && r[0].Message.Contains("79%"),r[0]?.Message);
   Assert(t.Level==AlertLevel.Cleared);
  });
  Test("Alert: 95% or more raises critical, skipping the warning",()=>{
   var r=Feed(new AlertTracker(),1000,Run(97,6));
   Assert(Raised(r).SequenceEqual(new[]{4}) && r[4].Level==AlertLevel.Critical);
  });
  Test("Alert: a warning escalates to critical",()=>{
   var t=new AlertTracker();Assert(Feed(t,1000,Run(90,5))[4].Level==AlertLevel.Warning);
   var r=Feed(t,1005,Run(96,5));Assert(Raised(r).SequenceEqual(new[]{4}) && r[4].Level==AlertLevel.Critical);
  });
  Test("Alert: the same level is not repeated within 15 minutes",()=>{
   var t=new AlertTracker();
   Assert(Feed(t,1000,Run(90,5))[4].Level==AlertLevel.Warning);
   Assert(Feed(t,1005,79)[0].Level==AlertLevel.Cleared);
   // Ten minutes later: back over 85%, silently, and so no all-clear either.
   Assert(Raised(Feed(t,1600,Run(90,10))).Length==0);
   Assert(Raised(Feed(t,1610,Run(79,3))).Length==0);
   // Sixteen minutes after the first warning it may be shown again.
   var r=Feed(t,1000+16*60,Run(90,5));Assert(Raised(r).SequenceEqual(new[]{4}) && r[4].Level==AlertLevel.Warning);
  });
  Test("Alert: a quiet warning still lets a critical through",()=>{
   var t=new AlertTracker();Feed(t,1000,Run(90,5));Feed(t,1005,79);
   var r=Feed(t,1300,Run(97,5));Assert(Raised(r).SequenceEqual(new[]{4}) && r[4].Level==AlertLevel.Critical);
  });
  Test("Alert: critical is not repeated within 15 minutes",()=>{
   var t=new AlertTracker();Assert(Feed(t,1000,Run(97,5))[4].Level==AlertLevel.Critical);
   Assert(Raised(Feed(t,1005,Run(90,60))).Length==0,"Falling back to 90% is silent");
   Assert(Raised(Feed(t,1065,Run(97,10))).Length==0,"Critical again within 15 minutes is silent");
  });
  Test("Alert: a clock set back an hour does not silence alerts",()=>{
   var t=new AlertTracker();Assert(Feed(t,10000,Run(90,5))[4].Level==AlertLevel.Warning);Feed(t,10005,79);
   var r=Feed(t,10005-3600,Run(97,6));Assert(Raised(r).SequenceEqual(new[]{5}) && r[5].Level==AlertLevel.Critical,"Raised at "+string.Join(",",Raised(r)));
  });
  Test("Alert feed keeps the latest 20 and shows only the newest unseen",()=>{
   var log=new List<Alert>();for(int i=1;i<=25;i++)AlertFeed.Add(log,new Alert{Time=i});
   Assert(log.Count==20 && log[0].Time==6 && log[19].Time==25);
   long seen=22;var a=AlertFeed.Unseen(log,ref seen);Assert(a!=null && a.Time==25 && seen==25);
   Assert(AlertFeed.Unseen(log,ref seen)==null && seen==25);
   Assert(AlertFeed.Unseen(null,ref seen)==null);
  });
  Test("Alert: unreadable samples are ignored and break the count",()=>{
   var t=new AlertTracker();long c=(long)(Limit*.9);
   Assert(t.Observe(1000,c,Limit)==null && t.Observe(1001,c,Limit)==null && t.Observe(1002,c,Limit)==null && t.Observe(1003,c,Limit)==null);
   Assert(t.Observe(1004,c,0)==null && t.Observe(1005,-1,Limit)==null && t.Observe(1003,c,Limit)==null);
   Assert(Raised(Feed(t,1006,Run(90,4))).Length==0);
   Assert(t.Observe(1010,c,Limit)?.Level==AlertLevel.Warning);
  });
 }
}
