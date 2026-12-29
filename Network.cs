using UnityEngine;
using System.Collections.Generic;
namespace SmartTollPlaza {
public partial class Desk {
 bool operations;
 int chosen;
 void TrafficPanel(Gate g){
  if(Btn(20,169,205,"Approach",!operations))operations=false;
  if(Btn(235,169,209,"Simulation",operations))operations=true;
  if(!operations){
   Text(20,208,260,"Approach   "+g.limit+" km/h",15,true);
   if(Btn(290,207,70,"-"))g.limit=Mathf.Max(10,g.limit-10);
   if(Btn(370,207,74,"+"))g.limit=Mathf.Min(100,g.limit+10);
   g.weather=Switch(246,"Wet weather   /   slow by 30%",g.weather);
   g.smart=Switch(286,"Smart queue relief",g.smart);
   g.peakExpress=Switch(326,"Peak auto pass by direction",g.peakExpress);
   g.maintenance=Switch(366,"Rotate a free lane at 02:00",g.maintenance);
   Text(20,406,420,"Peak hours 07-10 and 16-19    /    Queue "+g.queue,13);
   if(Btn(20,447,424,"Copy traffic report for feedback")){
    try{GUIUtility.systemCopyBuffer=g.Report(sys.tick);sys.note="Report copied. Paste it in the mod discussion.";}
    catch(System.Exception){sys.note="Clipboard unavailable.";}
   }
   return;
  }
  g.routing=Switch(205,"Route cost by fare and queue (beta)",g.routing);
  g.adaptive=Switch(241,"Adaptive fare   +"+g.pricePercent+"%",g.adaptive);
  g.incidents=Switch(277,"Breakdowns   /   "+(sys.tick<g.breakdownEnd?"Recovering":g.incidentsSeen+" events"),g.incidents);
  g.priority=Switch(313,"Emergency priority   /   "+g.priorityCalls,g.priority);
  g.calendar=Switch(349,"Weekend and holiday relief",g.calendar);
  g.inspection=Switch(385,"Freight checks   /   "+g.inspected,g.inspection);
  if(g.lanes.Count==0)return;
  chosen=Mathf.Clamp(chosen,0,g.lanes.Count-1);
  if(Btn(20,424,118,"Lane "+(chosen+1)+"  >"))chosen=(chosen+1)%g.lanes.Count;
  if(Btn(144,424,300,g.closed<0?"Request closure (beta)":"Reopen lane "+(g.closed+1)))g.closed=g.closed<0?chosen:-1;
  Text(20,460,424,g.closed<0?"Closure requires a parallel lane. Session only.":g.lanes[g.closed].blocked?"Merge requested. Remaining traffic passes free.":"Waiting for a safe parallel lane or priority to end.",12,false,true);
 }
 bool more;
 int report,rank;
 readonly Color[] paints={teal,new Color(.15f,.38f,.15f),new Color(.09f,.22f,.55f),new Color(.62f,.17f,.08f),ink};
 readonly string[] designs={"Arch","FAST","Turnpike","Urban","Scanner"};
 readonly string[] numbers={"111101101101111","010110010010111","111001111100111","111001111001111","101101111001001","111100111001111","111100111101111","111001001001001","111101111101111","111101111001111"};
 void Details(Gate g,Lane l,Transform t,float left,float right,float z,float rise,bool edgeL,bool edgeR,ref bool placed){
  var paint=paints[g.color==0?g.style:g.color];
  if(g.solar){
   for(int i=-2;i<=2;i++){
    float q=i*.35f;
    var rot=Quaternion.Euler(Mathf.Atan2(2*rise*q,z)*Mathf.Rad2Deg,0,0);
    Part(t,new Vector3(0,6.49f+rise*(1-q*q),z*q),new Vector3((left+right)*.82f,.07f,z*.33f),new Color(.025f,.069f,.19f),rot);
    for(int j=-2;j<=2;j++)Part(t,new Vector3(j*(left+right)*.15f,6.54f+rise*(1-q*q),z*q),new Vector3(.016f,.02f,z*.33f),silver,rot);
   }
  }
  if(g.style==2)for(int i=0;i<6;i++){
   float x=-left+(left+right)*i/6;
   Beam(t,new Vector3(x,6.36f,-z),new Vector3(x+(left+right)/12,6.93f,-z),.06f,silver);
   Beam(t,new Vector3(x+(left+right)/12,6.93f,-z),new Vector3(x+(left+right)/6,6.36f,-z),.06f,silver);
  }
  if(g.style==1)Box(t,new Vector3(0,6.52f,-z),new Vector3(left+right,.24f,.14f),new Color(1,.36f,.02f));
  if(!g.compact){
   foreach(float x in new[]{-left+.14f,right-.14f})
    for(int i=0;i<6;i++)Box(t,new Vector3(x,.045f,-8+i*1.35f),new Vector3(.12f,.025f,.88f),new Color(.76f,.755f,.71f));
   if(l.mode==1||l.mode==2)Box(t,new Vector3(0,.052f,-5),new Vector3((left+right)*.73f,.025f,.24f),Color.white);
  }
  if(!placed&&g.office&&!g.compact&&(edgeL||edgeR)){
   placed=true;
   var p=new GameObject("Road office").transform;p.SetParent(t,false);
   p.localPosition=new Vector3(edgeL?-left-3.5f:right+3.5f,0,0);
   Box(p,new Vector3(0,1.6f,0),new Vector3(3.8f,3.2f,6),concrete);
   Box(p,new Vector3(0,3.25f,0),new Vector3(4.3f,.32f,6.6f),paint);
   Box(p,new Vector3(0,3.65f,.8f),new Vector3(1.3f,.55f,1.5f),ink);
   for(int side=-1;side<=1;side+=2){
    for(int i=-1;i<=1;i++)Box(p,new Vector3(1.91f*side,1.84f,i*1.75f),new Vector3(.05f,1.35f,1.51f),teal);
    Box(p,new Vector3(.63f,1.1f,3.02f*side),new Vector3(1.05f,2.2f,.1f),ink);
    Box(p,new Vector3(-.82f,1.74f,3.02f*side),new Vector3(1.25f,1.12f,.1f),teal);
   }
   Box(p,new Vector3(0,3.92f,-2),new Vector3(.1f,1.3f,.1f),ink);
   Box(p,new Vector3(0,4.52f,-2.22f),new Vector3(.28f,.24f,.56f),silver);
   Box(p,new Vector3(0,4.52f,-2.53f),new Vector3(.16f,.14f,.08f),ink);
  }
  Box(t,new Vector3(-1.03f,5.65f,-z-.28f),new Vector3(.68f,.49f,.08f),ink);
  var digits=(l.mode==3?0:g.cash.Prices[0]).ToString();
  for(int i=0;i<digits.Length;i++)for(int k=0;k<15;k++)if(numbers[digits[i]-'0'][k]=='1')
   Box(t,new Vector3(-1.03f+(i*4+k%3-2*digits.Length+1)*.055f,5.8f-k/3*.075f,-z-.34f),new Vector3(.05f,.067f,.025f),warm);
  movable=true;
  l.arrow=new GameObject("Go");l.cross=new GameObject("Stop");
  foreach(var obj in new[]{l.arrow,l.cross}){
   var p=obj.transform;p.SetParent(t,false);p.localPosition=new Vector3(1.05f,5.69f,-z-.36f);
   bool go=obj==l.arrow;var col=go?new Color(.01f,5,.25f):new Color(6,.02f,.01f);
   foreach(int sign in new[]{-1,1}){
    var r=Box(p,new Vector3(go?.084f*sign:0,go?-.08f:0,0),new Vector3(.077f,go?.29f:.5f,.04f),col);
    r.transform.localRotation=Quaternion.Euler(0,0,-45*sign);
   }
   if(go)Box(p,new Vector3(0,.05f,0),new Vector3(.08f,.32f,.05f),col);
  }
  movable=false;
 }
 void Extra(Gate g){
  var a=g.cash;
  if(page==0){
   Text(20,172,85,"Name",14,true);
   g.name=GUI.TextField(new Rect(107,172,337,31),g.name,22);
   for(int i=0;i<5;i++)if(Btn(20+86*i,215,80,designs[i],g.style==i)){
    g.style=i;if(i==4)g.Preset(5);else g.Change(null,0);
   }
   string[] colors={"Default","Green","Blue","Rust","Black"};
   for(int i=0;i<5;i++)if(Btn(20+86*i,255,80,colors[i],g.color==i)){g.color=i;g.Change(null,0);}
   bool solar=Switch(298,"Solar roof   /   save $3 per lane daily",g.solar);
   bool office=!g.compact&&Switch(339,"Office + security   /   $24 daily",g.office);
   if(g.solar!=solar||office!=g.office){g.solar=solar;g.office=office;g.Change(null,0);}
   Text(20,376,424,"Office needs 6 m of clear roadside space.",13,false,true);
   Text(20,403,424,"Scanner selects express lanes. Lane count follows road.",13,false,true);
   if(Btn(20,448,424,"Move to another road    /    $250")){
    sys.moving=g;picking=true;sys.note="Click the new road and choose its payment layout.";
   }
  }else if(page==1){
   TrafficPanel(g);
  }else if(page==2){
   g.pass=Switch(172,"Monthly car/taxi cap   /   10 base fares",g.pass);
   g.locals=Switch(213,"Resident discount   /   20%",g.locals);
   g.green=Switch(254,"Electric vehicles   /   25%",g.green);
   g.returns=Switch(295,"Opposite return within 24 h   /   50%",g.returns);
   g.distance=Switch(336,"Odometer $1/km   /   direct fallback "+g.fallback,g.distance);
   g.congestion=Switch(377,g.adaptive?"Fixed surcharge (overridden)":"Queue of 3 or more   /   +50%",g.congestion);
   g.enforce=Switch(418,"Simulated failed payment   /   fine $25",g.enforce);
   Text(20,458,420,"Failures "+a.Failures+"     Fines "+Cash(a.Fines)+"     Pass uses "+a.Passes,13,false,true);
  }else if(page==3){
   string[] names={"Day","Week","Month","Session"};
   for(int i=0;i<4;i++)if(Btn(20+i*108,173,100,names[i],i==report))report=i;
   long rev=new[]{a.Today,a.Week,a.Month,a.Total}[report],cost=new[]{a.TodayExpenses,a.WeekCosts,a.MonthCosts,a.Expenses}[report];
   Row(212,"In "+Cash(rev)+"    Out "+Cash(cost),"Net "+Cash(rev-cost),true);
   Text(20,248,420,"Last 30 days    •    receipts / expenses / traffic",13,true,true);
   long high=1,top=1;
   foreach(var h in a.history){high=System.Math.Max(high,System.Math.Max(h.income,h.cost));top=System.Math.Max(top,h.count);}
   int x=20;
   foreach(var h in a.history){
    float b=72f*h.income/high,c=72f*h.cost/high,d=72f*h.count/top;
    Fill(x,353-b,4,b,mint);Fill(x+4,353-c,4,c,gold);Fill(x+8,353-d,4,d,Color.cyan);x+=14;
   }
   if(a.history.Count==0)Text(20,292,422,"First bars appear after midnight.",14,false,true);
   Text(20,355,424,"Staff "+Cash(g.Staff)+"   Power "+Cash(g.Power)+"   Maintenance "+Cash(g.Maintenance)+" / day",13);
   long net=a.Total-a.Expenses;double days=a.history.Count;
   Row(390,"Construction recovery",a.Capital==0?"No new build":net>=0?"Recovered":days>0&&net+a.Capital>0?(-net*days/(net+a.Capital)).ToString("0.0")+" days left":"Pending");
   Text(20,436,424,"Vehicles "+new[]{a.TodayCount,a.WeekCount,a.MonthCount,a.Volume}[report]+"    /    Session stops "+g.stops,14,true);
  }else Network();
 }
 void Network(){
  var list=new List<Gate>(sys.gates);
  list.Sort((a,b)=>(b.cash.Total-b.cash.Expenses).CompareTo(a.cash.Total-a.cash.Expenses));
  float xmin=list[0].center.x,xmax=xmin,min=list[0].center.z,max=min;long sum=0;
  foreach(var g in list){xmin=Mathf.Min(g.center.x,xmin);xmax=Mathf.Max(g.center.x,xmax);min=Mathf.Min(g.center.z,min);max=Mathf.Max(g.center.z,max);sum+=g.cash.Total-g.cash.Expenses;}
  Fill(20,174,424,128,card);
  for(int i=0;i<list.Count;i++){
   var g=list[i];float x=219+372*(g.center.x-(xmin+xmax)/2)/Mathf.Max(1,xmax-xmin),y=224-88*(g.center.z-(min+max)/2)/Mathf.Max(1,max-min);
   Fill(x-3,y-2,24,24,Color.Lerp(teal,Color.red,g.queue/5f));Text(x,y-4,26,(i+1).ToString(),13,true);
  }
  Text(20,304,425,"Session net "+Cash(sum)+"    /    Red = 5+ waiting",13,true);
  if(rank>=list.Count)rank=0;
  for(int i=rank;i<Mathf.Min(rank+3,list.Count);i++){
   var g=list[i];if(Btn(20,336+(i-rank)*37,424,(i+1)+"   "+g.name+"     "+Cash(g.cash.Total-g.cash.Expenses)+"    /    "+g.queue+" queued",sys.gates[sys.current]==g)){
    sys.current=sys.gates.IndexOf(g);sys.command=7;offset=0;
   }
  }
  if(list.Count>3&&Btn(20,452,424,"Next by profit"))rank=rank+3>=list.Count?0:rank+3;
 }
}
}

