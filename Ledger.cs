using System;
using System.Collections.Generic;
namespace SmartTollPlaza {
public sealed class Account {
 public static readonly string[] Names={"Car","Taxi","Van","Bus","Truck","Heavy","Emergency"};
 public readonly int[] Prices={5,5,8,10,15,25,0};
 public readonly long[] ByType=new long[7];
 public long Total,Expenses,Volume,Today,Week,Month,TodayCount,Passes,Free,Failures;
 public bool Rush,Discount=true,Faults;
 public int Day=-1,YearMonth=-1;
 public readonly Dictionary<long,int> Visits=new Dictionary<long,int>();
 public int Cycle(DateTime date,int cost){
  int day=(int)(date.Ticks/TimeSpan.TicksPerDay),month=date.Year*12+date.Month;
  if(Day==day)return 0;
  int charge=Day>=0&&day>Day?cost:0;
  if(day/7!=Day/7)Week=0;
  if(YearMonth!=month){Month=0;YearMonth=month;Visits.Clear();}
  TodayCount=Today=0;Day=day;Expenses+=charge;return -charge;
 }
 public int Pay(long vehicle,int type,int hour,bool failed){
  Volume++;TodayCount++;
  if(type==6||Prices[type]==0){Free++;return 0;}
  if(failed){Failures++;return 0;}
  int fee=Prices[type];
  if(Rush&&((hour>=7&&hour<10)||(hour>=16&&hour<19)))fee=(fee*5+3)/4;
  if(Discount&&type<=1){
   int n;Visits.TryGetValue(vehicle,out n);
   if(n>=4){fee=(fee+1)/2;Passes++;}
   if(Visits.Count<8192||n>0)Visits[vehicle]=Math.Min(4,n+1);
  }
  Total+=fee;Today+=fee;Week+=fee;Month+=fee;ByType[type]+=fee;return fee;
 }
}
public class Visit {
 public int seen,start=-1;
 public bool paid,reverse,ready;
 public float last;
 public Visit(float d){last=d;paid=d<0;}
 public bool Crossing(float d){
  bool yes=!paid&&last>=0&&d<0;last=d;if(yes)paid=true;return yes;
 }
 public float Limit(float d,int tick,int delay){
  if(ready||paid||d>32||d<0)return float.MaxValue;
  if(d<=5){
   if(start<0)start=tick;
   if(tick-start>=delay){ready=true;return float.MaxValue;}
   return 0;
  }
  return (float)Math.Sqrt(6*(d-5));
 }
}
}

