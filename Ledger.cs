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
 long lastMinute=-1,remainder;
 public long TodayExpenses,Handling,Upkeep;
 public struct DayReport { public long income,cost,count; public int day; }
 public readonly List<DayReport> history=new List<DayReport>();
 public long WeekCosts,MonthCosts,WeekCount,MonthCount,Capital,Fines;
 public void Spend(int amount){Capital+=amount;Charge(amount);}
 void Charge(long amount){Expenses+=amount;TodayExpenses+=amount;WeekCosts+=amount;MonthCosts+=amount;}
 public int Handle(bool manual){
  int charge=manual?2:1;Charge(charge);Handling+=charge;return charge;
 }
 public int Cycle(DateTime date,int cost){
  int day=(int)(date.Ticks/TimeSpan.TicksPerDay),month=date.Year*12+date.Month;
  long minute=date.Ticks/TimeSpan.TicksPerMinute;
  if(Day!=day){
   if(Day>=0){
    history.Add(new DayReport{day=Day,count=TodayCount,income=Today,cost=TodayExpenses});
    if(history.Count>30)history.RemoveAt(0);
   }
   if(day/7!=Day/7)Week=WeekCount=WeekCosts=0;
   if(YearMonth!=month){Month=MonthCosts=MonthCount=0;YearMonth=month;Visits.Clear();paidMonth.Clear();}
   TodayCount=Today=TodayExpenses=0;Day=day;
  }
  if(lastMinute==minute)return 0;
  long elapsed=lastMinute<0?0:Math.Max(0,Math.Min(1440,minute-lastMinute));lastMinute=minute;
  remainder+=elapsed*cost;
  int charge=(int)(remainder/1440);remainder%=1440;
  Charge(charge);Upkeep+=charge;return -charge;
 }
 readonly Dictionary<long,int> paidMonth=new Dictionary<long,int>();
 public int Pay(long vehicle,int type,int hour,bool failed,Gate site,bool resident,bool ev,bool returning,int distance,bool busy){
  WeekCount++;MonthCount++;
  Volume++;TodayCount++;
  if(type==6||Prices[type]==0){Free++;return 0;}
  if(failed){Failures++;if(!site.enforce)return 0;}
  int fee=Prices[type]+distance;
  if(site.adaptive)fee=(fee*(100+site.pricePercent)+50)/100;else if(site.congestion&&busy)fee=(fee*3+1)/2;
  if(site.locals&&resident)fee=(fee*4+4)/5;
  if(site.green&&ev)fee=(fee*3+3)/4;
  if(site.returns&&returning)fee=(fee+1)/2;
  if(Rush&&((hour>=7&&hour<10)||(hour>=16&&hour<19)))fee=(fee*5+3)/4;
  if(Discount&&type<=1){
   int n;Visits.TryGetValue(vehicle,out n);
   if(n>=4){fee=(fee+1)/2;Passes++;}
   if(Visits.Count<8192||n>0)Visits[vehicle]=Math.Min(4,n+1);
  }
  if(site.pass&&type<=1){
   int paid;paidMonth.TryGetValue(vehicle,out paid);
   if(paidMonth.Count<32768||paid>0){
    fee=Math.Min(fee,Math.Max(0,Prices[type]*10-paid));
    paidMonth[vehicle]=paid+fee;if(fee==0)Passes++;
   }
  }
  if(failed&&fee>0){fee+=25;Fines+=25;}
  Total+=fee;Today+=fee;Week+=fee;Month+=fee;ByType[type]+=fee;return fee;
 }
}
public class Visit {
 public int seen,start=-1;
 public bool paid,reverse,ready,screened,inspect;public int recovery;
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




