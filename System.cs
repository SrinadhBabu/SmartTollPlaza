using System;
using System.Collections.Generic;
using Game;
using Unity.Entities;
using Unity.Collections;
using UnityEngine;
using N=Game.Net;
using V=Game.Vehicles;
using Money=Game.City.PlayerMoney;
[assembly:System.Reflection.AssemblyVersion("0.9.9.0")]
namespace SmartTollPlaza {
public class Mod:Game.Modding.IMod{
 public void OnLoad(UpdateSystem u){
  u.UpdateBefore<BeforeTraffic,Game.Simulation.CarNavigationSystem>(SystemUpdatePhase.GameSimulation);
  u.UpdateAfter<AfterTraffic,Game.Simulation.CarNavigationSystem>(SystemUpdatePhase.GameSimulation);
  u.UpdateAt<TollControls>(SystemUpdatePhase.UIUpdate);
  u.UpdateBefore<Tolls,Game.Simulation.CarMoveSystem>(SystemUpdatePhase.GameSimulation);
  u.UpdateAfter<Release,Game.Simulation.CarMoveSystem>(SystemUpdatePhase.GameSimulation);
 }
 public void OnDispose(){Tolls.Hide();}
}
public partial class TollControls:GameSystemBase{
 protected override void OnUpdate(){World.GetExistingSystemManaged<Tolls>()?.Controls();}
}
public partial class Release:GameSystemBase{
 protected override void OnUpdate(){World.GetExistingSystemManaged<Tolls>()?.Undo();}
}
public class Lane { public float fraction;public bool blocked;
 public Renderer reader;public int paidUntil;public bool? state; public bool relief,service;public int until; public GameObject arrow,cross,rearGo,rearStop;
 public int oldIndex; public bool manualOK;public bool both;public Entity id;public Vector3 center,forward;public int mode,queue,openUntil,traffic;public Transform arm;public Renderer lamp;public Light downlight;
}
public partial class Gate {
 public string name="Plaza";public int fallback,style,color,limit=30,pending;
 public bool solar,office,pass,locals,green,returns,distance,congestion,enforce,weather=true,smart=true,peakExpress,maintenance;
 public int Staff{get{int staff=office?24:0;foreach(var l in lanes)if(l.mode==1||l.mode==2)staff+=24;return staff;}}
 public int Power=>lanes.Count*(solar?1:4);
 public int Maintenance=>lanes.Count*8+(upgrade&&canopy?12:0);
 public void Configure(Gate src){
  adaptive=src.adaptive;routing=src.routing;incidents=src.incidents;priority=src.priority;calendar=src.calendar;inspection=src.inspection;name=src.name;style=src.style;color=src.color;limit=src.limit;
  solar=src.solar;office=src.office;pass=src.pass;locals=src.locals;green=src.green;returns=src.returns;
  distance=src.distance;congestion=src.congestion;enforce=src.enforce;weather=src.weather;smart=src.smart;
  peakExpress=src.peakExpress;maintenance=src.maintenance;upgrade=src.upgrade;
 }
 public int oldCount;public Vector3 axis;public Entity road;public Vector3 center;public List<Lane> lanes=new List<Lane>();public Account cash=new Account();
 public Dictionary<Entity,Visit> visits=new Dictionary<Entity,Visit>();public List<Entity> expired=new List<Entity>();
 public bool canopy,upgrade, compact;public int queue,peak,stops;public long wait;
 public GameObject model;
 public long credited,debited;
 public int Cost=>Staff+Power+Maintenance;
 public void Change(Lane lane,int mode){
  if(lane!=null){lane.mode=lane.manualOK||mode==3||mode>=4?mode:0;lane.openUntil=0;}
  if(style==4&&lanes.Exists(l=>l.mode==1||l.mode==2))style=0;
  canopy=lanes.Exists(l=>l.mode==1||l.mode==2);
  if(model!=null){UnityEngine.Object.Destroy(model);model=null;}
 }
 public void Preset(int mode){
  int n=0;foreach(var l in lanes){
   l.mode=mode==5?5:l.manualOK?(mode==4?(n++%2==0?1:0):mode):0;l.openUntil=0;
  }
  Change(null,0);
 }
}
public partial class Tolls:GameSystemBase{
 static Desk ui;
 EntityQuery roads;
 internal List<Gate> gates=new List<Gate>();
 internal Gate moving;
 internal bool wet,night;
 struct Trip {public float meter;public Entity road;public Vector3 point;public long minute; public Vector3 direction;}
 readonly Dictionary<Entity,Trip> trips=new Dictionary<Entity,Trip>();
 bool Local(Entity e){
  Entity h=Entity.Null;
  if(EntityManager.HasComponent<Game.Common.Owner>(e))h=EntityManager.GetComponentData<Game.Common.Owner>(e).m_Owner;
  if(!EntityManager.HasComponent<Game.Citizens.Household>(h)&&EntityManager.HasComponent<V.PersonalCar>(e)){
   var driver=EntityManager.GetComponentData<V.PersonalCar>(e).m_Keeper;
   if(EntityManager.HasComponent<Game.Citizens.HouseholdMember>(driver))h=EntityManager.GetComponentData<Game.Citizens.HouseholdMember>(driver).m_Household;
  }
  return EntityManager.HasComponent<Game.Citizens.Household>(h)&&(EntityManager.GetComponentData<Game.Citizens.Household>(h).m_Flags&Game.Citizens.HouseholdFlags.MovedIn)!=0;
 }
 bool Electric(Entity e){
  if(!EntityManager.HasComponent<Game.Prefabs.PrefabRef>(e))return false;
  var p=EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(e).m_Prefab;
  return EntityManager.HasComponent<Game.Prefabs.CarData>(p)&&EntityManager.GetComponentData<Game.Prefabs.CarData>(p).m_EnergyType==V.EnergyTypes.Electricity;
 }
 internal Gate preview;internal int current,tick,detail=1;internal bool live;
 internal string note="Choose Pick road, then click a road.";
 internal int command;internal long deposited;internal string bankStatus="Waiting for simulation";internal int balance;
 struct Cap {public Entity e;public float before,limit;}
 List<Cap> caps=new List<Cap>();
 void ClearModels(){foreach(var g in gates)if(g.model!=null)UnityEngine.Object.Destroy(g.model);}
 bool fault;
 protected override void OnCreate(){
  base.OnCreate();
  roads=GetEntityQuery(ComponentType.ReadOnly<N.Road>(),ComponentType.ReadOnly<N.Curve>(),ComponentType.ReadOnly<N.SubLane>(),ComponentType.Exclude<Game.Tools.Temp>(),ComponentType.Exclude<Game.Common.Deleted>());

 }
 public static void Hide(){if(ui!=null)UnityEngine.Object.Destroy(ui.gameObject);ui=null;}
 protected override void OnGameLoadingComplete(Colossal.Serialization.Entities.Purpose p,GameMode m){
  base.OnGameLoadingComplete(p,m);playing=m==GameMode.Game;note="Choose Pick road, then click a road.";ClearModels();applied.Clear();patches.Clear();cityName="";Hide();caps.Clear();gates.Clear();moving=null;trips.Clear();preview=null;current=tick=command=0;live=true;fault=false;bankStatus="Waiting for simulation";balance=0;deposited=0;
 }
 protected override void OnDestroy(){RestoreBlocks();Undo();ClearModels();Hide();base.OnDestroy();}
 internal void Undo(){
  foreach(var x in caps)if(EntityManager.HasComponent<V.CarNavigation>(x.e)){
   var n=EntityManager.GetComponentData<V.CarNavigation>(x.e);
   if(n.m_MaxSpeed==x.limit){n.m_MaxSpeed=x.before;EntityManager.SetComponentData(x.e,n);}
  }
  caps.Clear();
 }
 bool Valid(Entity e){return EntityManager.Exists(e)&&!EntityManager.HasComponent<Game.Common.Deleted>(e)&&!EntityManager.HasComponent<Game.Tools.Temp>(e);}
 static Vector3 Mid(N.Curve c){var b=c.m_Bezier;return (Vector3)((b.a+3f*b.b+3f*b.c+b.d)*.125f);}
 static Vector3 Direction(N.Curve c){var b=c.m_Bezier;return ((Vector3)(b.d+b.c-b.b-b.a)).normalized;}
 Gate Inspect(Entity e){
  if(!Valid(e)||!EntityManager.HasComponent<N.Curve>(e)||!EntityManager.HasBuffer<N.SubLane>(e)||EntityManager.HasComponent<Game.Objects.UnderConstruction>(e))return null;
  var curve=EntityManager.GetComponentData<N.Curve>(e);if(curve.m_Length<6)return null;
  var g=new Gate{road=e,center=Mid(curve),compact=curve.m_Length<44};var buffer=EntityManager.GetBuffer<N.SubLane>(e,true);
  for(int i=0;i<buffer.Length;i++){
   var l=buffer[i].m_SubLane;
   if(!Valid(l)||!EntityManager.HasComponent<N.CarLane>(l)||!EntityManager.HasComponent<N.Curve>(l)||!EntityManager.HasBuffer<N.LaneObject>(l))continue;
   var flags=EntityManager.GetComponentData<N.CarLane>(l).m_Flags;
   if((flags&(N.CarLaneFlags.SideConnection|N.CarLaneFlags.Forbidden|N.CarLaneFlags.Runway))!=0)continue;
   var c=EntityManager.GetComponentData<N.Curve>(l);if(c.m_Length<5)continue;
   var d=Direction(c);var mid=Mid(c);
   if(d.sqrMagnitude<.5f||Vector3.Distance(mid,g.center)>75)continue;
   bool both=(flags&N.CarLaneFlags.Twoway)!=0;
   bool passOnly=both||(flags&(N.CarLaneFlags.Roundabout|N.CarLaneFlags.PublicOnly))!=0;
   bool ok=!passOnly&&c.m_Length>=23&&Mathf.Abs(d.y)<.14f&&Mathf.Abs(Vector3.Dot(d,Direction(curve)))>.92f;
   g.lanes.Add(new Lane{both=both,manualOK=ok,id=l,center=mid,forward=d});
  }
  if(g.lanes.Count==0)return null;
  // Retain the old lateral order to read saved mode arrays from 0.9.4–6.
  g.axis=Direction(curve);
  if(g.axis.sqrMagnitude<.9f)return null;
  var right=Vector3.Cross(Vector3.up,g.axis).normalized;
  g.lanes.Sort((x,y)=>Vector3.Dot(x.center-y.center,right).CompareTo(0f));
  var candidates=g.lanes;g.oldCount=candidates.Count;
  for(int i=0;i<candidates.Count;i++)candidates[i].oldIndex=i;
  candidates.RemoveAll(l=>!MotorLane(l.id));
  // Every lane must intersect the same plane. Offset it if a lane splits at the midpoint.
  var best=new List<Lane>();int score=0;
  foreach(float shift in new[]{0f,9f,-9f}){
   if(shift!=0&&curve.m_Length<44)break;
   var row=new List<Lane>();int points=0;
   foreach(var original in candidates){
    var c=EntityManager.GetComponentData<N.Curve>(original.id);
    float a=Vector3.Dot((Vector3)c.m_Bezier.a-g.center,g.axis)-shift;
    float b=Vector3.Dot((Vector3)c.m_Bezier.d-g.center,g.axis)-shift;
    if(a*b>=0||Mathf.Min(Mathf.Abs(a),Mathf.Abs(b))<1.5f)continue;
    float lo=0,hi=1;
    for(int k=0;k<16;k++){
     float t=(lo+hi)*.5f;
     if((Vector3.Dot(Point(c,t)-g.center,g.axis)-shift)*a>0)lo=t;else hi=t;
    }
    float f=(lo+hi)*.5f;
    var p=Point(c,f);var tangent=(Point(c,f+.001f)-Point(c,f-.001f)).normalized;
    float dir=Vector3.Dot(tangent,g.axis);
    if(Mathf.Abs(dir)<.85f||Mathf.Abs(p.y-g.center.y)>5||row.Exists(x=>x.id==original.id||Vector3.Distance(x.center,p)<1.4f))continue;
    bool manual=original.manualOK&&Mathf.Min(Mathf.Abs(a),Mathf.Abs(b))>=8;
    row.Add(new Lane{fraction=f,id=original.id,oldIndex=original.oldIndex,center=p,forward=dir<0?-g.axis:g.axis,both=original.both,manualOK=manual});
    points+=100+(manual?1:0);
   }
   if(points>score){score=points;best=row;}
   if(row.Count==candidates.Count&&row.TrueForAll(x=>x.manualOK))break;
  }
  if(best.Count==0)return null;
  g.lanes=best;g.compact=!best.Exists(l=>l.manualOK);
  g.center=Vector3.zero;foreach(var l in best)g.center+=l.center;g.center/=best.Count;
  best.Sort((x,y)=>Vector3.Dot(x.center-y.center,right).CompareTo(0f));return g;
 }
 static Vector3 Point(N.Curve c,float t){
  var b=c.m_Bezier;float u=1-t;
  return (Vector3)(u*u*u*b.a+3*u*u*t*b.b+3*u*t*t*b.c+t*t*t*b.d);
 }
 bool MotorLane(Entity l){
  if(EntityManager.HasComponent<N.MasterLane>(l))return false;
  if(!EntityManager.HasComponent<Game.Prefabs.PrefabRef>(l))return false;
  var p=EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(l).m_Prefab;
  if(EntityManager.HasComponent<Game.Prefabs.NetLaneData>(p)){
   var flags=EntityManager.GetComponentData<Game.Prefabs.NetLaneData>(p).m_Flags;
   if((flags&(Game.Prefabs.LaneFlags.BicyclesOnly|Game.Prefabs.LaneFlags.Master|Game.Prefabs.LaneFlags.Virtual))!=0)return false;
  }
  return EntityManager.HasComponent<Game.Prefabs.CarLaneData>(p)&&(EntityManager.GetComponentData<Game.Prefabs.CarLaneData>(p).m_RoadTypes&N.RoadTypes.Car)!=0;
 }
 bool Conflict(Gate a,Gate b){
  if(a.road==b.road)return true;
  var delta=a.center-b.center;
  if(delta.sqrMagnitude>=10000)return false;
  if(EntityManager.HasComponent<N.Edge>(a.road)&&EntityManager.HasComponent<N.Edge>(b.road)){
   var x=EntityManager.GetComponentData<N.Edge>(a.road);var y=EntityManager.GetComponentData<N.Edge>(b.road);
   if((x.m_Start==y.m_Start||x.m_Start==y.m_End||x.m_End==y.m_Start||x.m_End==y.m_End)&&Mathf.Abs(Vector3.Dot(a.axis,b.axis))>.65f)return true;
  }
  if(Mathf.Abs(delta.y)>5)return false;
  if(delta.sqrMagnitude<144)return true;
  return Mathf.Abs(Vector3.Dot(a.axis,b.axis))>.9f&&Vector3.Cross(delta,a.axis).magnitude<8&&Vector3.Cross(delta,b.axis).magnitude<8;
 }
 internal Vector2 target;
 internal bool playing;
 void Find(){
  preview=null;var cam=Camera.main;if(cam==null){note="Switch to the city camera.";return;}
  float best=52f*52f;
  using(var list=roads.ToEntityArray(Allocator.Temp)){
   for(int j=0;j<list.Length;j++){
    var e=list[j];var curve=EntityManager.GetComponentData<N.Curve>(e);
    if(Vector3.Distance(cam.transform.position,Mid(curve))>4000+curve.m_Length)continue;
    var b=curve.m_Bezier;
    var prev=cam.WorldToScreenPoint((Vector3)b.a);
    float score=float.MaxValue;
    for(int k=1;k<=12;k++){
     float t=k/12f,u=1-t;
     var p=cam.WorldToScreenPoint((Vector3)(u*u*u*b.a+3*u*u*t*b.b+3*u*t*t*b.c+t*t*t*b.d));
     if(p.z>0&&prev.z>0){
      Vector2 delta=(Vector2)(p-prev),q=target-(Vector2)prev;
      float f=Mathf.Clamp01(Vector2.Dot(q,delta)/Mathf.Max(.001f,delta.sqrMagnitude));
      score=Mathf.Min(score,(q-f*delta).sqrMagnitude);
     }
     prev=p;
    }
    if(score>=best)continue;
    var g=Inspect(e);if(g==null)continue;
    preview=g;best=score;
   }
  }
  if(preview==null){note="No road nearby. Pick road and click closer.";return;}
  int found=gates.FindIndex(g=>g.road==preview.road);
  if(found>=0){moving=null;current=found;preview=null;note="Selected existing toll "+(found+1);return;}
  if(gates.Exists(o=>o!=moving&&Conflict(o,preview))){preview=null;moving=null;note="Toll nearby. Leave 100 m along this road.";return;}
  note=preview.lanes.Count+" lanes  /  "+(preview.compact?"Compact electronic site":"Choose booths or gantry");
 }
 internal void Controls(){
  if(!playing)return;
  try{
   if(ui==null){var go=new GameObject("Smart Toll Plaza");UnityEngine.Object.DontDestroyOnLoad(go);ui=go.AddComponent<Desk>();ui.sys=this;}
   if(cityName=="")cityName=World.GetExistingSystemManaged<Game.City.CityConfigurationSystem>()?.cityName??"";
   if(command!=0)Commands();
  }catch(Exception ex){command=0;note="Could not apply action. Pick the road again.";Debug.LogWarning("Toll controls: "+ex);}
 }
 string LayoutFile(){
  if(string.IsNullOrWhiteSpace(cityName))throw new InvalidOperationException("City name unavailable");
  string folder=System.IO.Path.Combine(Application.persistentDataPath,"ModsData","SmartTollPlaza");
  System.IO.Directory.CreateDirectory(folder);
  return System.IO.Path.Combine(folder,BitConverter.ToString(System.Text.Encoding.UTF8.GetBytes(cityName))+".dat");
 }
 void Layout(bool save){
  try{
   string path=LayoutFile();
   if(save){
    if(gates.Count==0){note="Place a plaza first.";return;}
    using(var w=new System.IO.BinaryWriter(System.IO.File.Create(path+".tmp"))){
     w.Write(3);w.Write(gates.Count);w.Write(live);w.Write(detail);
     foreach(var g in gates){
      var anchor=Mid(EntityManager.GetComponentData<N.Curve>(g.road));w.Write(anchor.x);w.Write(anchor.y);w.Write(anchor.z);w.Write(g.canopy);w.Write(g.upgrade);
      w.Write(g.cash.Rush);w.Write(g.cash.Discount);w.Write(g.cash.Faults);
      foreach(int price in g.cash.Prices)w.Write(price);
      w.Write(g.lanes.Count);foreach(var l in g.lanes)w.Write(l.mode);
      w.Write(g.name);w.Write(g.style);w.Write(g.color);w.Write(g.limit);
      foreach(bool flag in new[]{g.solar,g.office,g.pass,g.locals,g.green,g.returns,g.distance,g.congestion,g.enforce,g.weather,g.smart,g.peakExpress,g.maintenance,g.adaptive,g.routing,g.incidents,g.priority,g.calendar,g.inspection})w.Write(flag);
     }
    }
    if(System.IO.File.Exists(path))System.IO.File.Replace(path+".tmp",path,path+".bak");
    else System.IO.File.Move(path+".tmp",path);
    note="Saved local layout for "+cityName;return;
   }
   if(gates.Count>0){note="Restore only into an empty layout.";return;}
   int skipped=0;var pending=new List<Gate>();
   using(var r=new System.IO.BinaryReader(System.IO.File.OpenRead(path)))
   using(var list=roads.ToEntityArray(Allocator.Temp)){
    int format=r.ReadInt32();if(format<1||format>3)throw new System.IO.InvalidDataException();
    int count=r.ReadInt32();bool active=format==1?live:r.ReadBoolean();int quality=format==1?detail:Mathf.Clamp(r.ReadInt32(),0,2);if(count<1||count>12)throw new System.IO.InvalidDataException();
    for(int j=0;j<count;j++){
     Vector3 pt=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
     Gate g=null;
     for(int i=0;i<list.Length;i++){
      if(Vector3.Distance(pt,Mid(EntityManager.GetComponentData<N.Curve>(list[i])))<.5f){g=Inspect(list[i]);if(g!=null)break;}
     }
     if(g==null){note="Road changed. No plazas restored.";return;}
     g.canopy=r.ReadBoolean()&&!g.compact;g.upgrade=r.ReadBoolean();g.cash.Rush=r.ReadBoolean();g.cash.Discount=r.ReadBoolean();g.cash.Faults=r.ReadBoolean();
     for(int i=0;i<7;i++)g.cash.Prices[i]=Mathf.Clamp(r.ReadInt32(),0,999);
     int saved=r.ReadInt32();if(saved!=g.lanes.Count&&saved!=g.oldCount){note="Lane count changed. No plazas restored.";return;}
     var modes=new int[saved];for(int idx=0;idx<saved;idx++)modes[idx]=Mathf.Clamp(r.ReadInt32(),0,format==1?3:5);
     for(int idx=0;idx<g.lanes.Count;idx++)g.lanes[idx].mode=modes[saved==g.lanes.Count?idx:g.lanes[idx].oldIndex];
     if(format>=2){
      g.name=r.ReadString();if(g.name.Length>22)throw new System.IO.InvalidDataException();
      g.style=Mathf.Clamp(r.ReadInt32(),0,4);g.color=Mathf.Clamp(r.ReadInt32(),0,4);g.limit=Mathf.Clamp(r.ReadInt32(),10,100);
      g.solar=r.ReadBoolean();g.office=r.ReadBoolean();g.pass=r.ReadBoolean();g.locals=r.ReadBoolean();g.green=r.ReadBoolean();g.returns=r.ReadBoolean();
      g.distance=r.ReadBoolean();g.congestion=r.ReadBoolean();g.enforce=r.ReadBoolean();g.weather=r.ReadBoolean();g.smart=r.ReadBoolean();g.peakExpress=r.ReadBoolean();g.maintenance=r.ReadBoolean();if(format>=3){g.adaptive=r.ReadBoolean();g.routing=r.ReadBoolean();g.incidents=r.ReadBoolean();g.priority=r.ReadBoolean();g.calendar=r.ReadBoolean();g.inspection=r.ReadBoolean();}
     }
     foreach(var l in g.lanes)if(!l.manualOK&&(l.mode==1||l.mode==2))l.mode=0;g.Change(null,0);
     if(pending.Exists(o=>Conflict(o,g)))skipped++;else pending.Add(g);
    }
    live=active;detail=quality;
   }
   gates.AddRange(pending);current=0;preview=null;note="Restored "+pending.Count+" plazas. Nearby skipped: "+skipped;
  }catch(Exception ex){note="Layout unavailable: "+ex.GetType().Name;}
 }
 void Commands(){
  int cmd=command;command=0;
  if(cmd==5||cmd==6){Layout(cmd==5);return;}if(cmd==1){Find();return;}
  if(cmd==7&&gates.Count>0){
   var cameras=World.GetExistingSystemManaged<Game.Rendering.CameraUpdateSystem>();
   var active=cameras?.activeCameraController;
   if(active==null||(!object.ReferenceEquals(active,cameras.gamePlayController)&&!object.ReferenceEquals(active,cameras.orbitCameraController))){
    note="Exit cinematic view to locate a plaza.";return;
   }
   active.pivot=gates[current].center;active.zoom=Mathf.Min(active.zoom,110f);
   note="Centered on toll "+(current+1);return;
  }
  if(cmd==4&&gates.Count>0){var old=gates[current];if(old.model!=null)UnityEngine.Object.Destroy(old.model);gates.RemoveAt(current);current=0;note="Plaza removed.";return;}
  if((cmd!=2&&cmd!=3&&cmd!=8)||preview==null)return;
  var g=Inspect(preview.road);preview=null;
  if(moving!=null&&!gates.Contains(moving)){moving=null;note="Original plaza unavailable.";return;}
  if(g==null||(moving==null&&gates.Count>=12)||gates.Exists(o=>o!=moving&&Conflict(o,g))){note="Check site, 100 m spacing and 12-plaza limit.";return;}
  g.Preset(cmd==2?1:cmd==8?4:0);
  if(moving!=null&&gates.Contains(moving)){
   g.Configure(moving);if(g.compact)g.office=false;g.Change(null,0);g.cash=moving.cash;g.credited=moving.credited;g.debited=moving.debited;g.pending=moving.pending+250;
   if(moving.model!=null)UnityEngine.Object.Destroy(moving.model);gates.Remove(moving);
  }else{g.name="Plaza "+(gates.Count+1);g.pending=500*g.lanes.Count;}
  moving=null;
  gates.Add(g);current=gates.Count-1;note="Placed. Check Money for city transfers.";
 }
 int Kind(Entity e){
  if((EntityManager.GetComponentData<V.Car>(e).m_Flags&V.CarFlags.Emergency)!=0||EntityManager.HasComponent<V.Ambulance>(e)||EntityManager.HasComponent<V.FireEngine>(e)||EntityManager.HasComponent<V.PoliceCar>(e))return 6;
  if(EntityManager.HasComponent<V.Taxi>(e))return 1;
  if(EntityManager.HasComponent<V.PublicTransport>(e))return 3;
  if(EntityManager.HasComponent<V.PostVan>(e))return 2;
  if(EntityManager.HasComponent<V.DeliveryTruck>(e)||EntityManager.HasComponent<V.CargoTransport>(e)||EntityManager.HasComponent<V.GarbageTruck>(e)){
   if(EntityManager.HasComponent<Game.Prefabs.PrefabRef>(e)){
    var p=EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(e).m_Prefab;
    if(EntityManager.HasComponent<Game.Prefabs.CarData>(p)){
     var size=EntityManager.GetComponentData<Game.Prefabs.CarData>(p).m_SizeClass;
     if(size==V.SizeClass.Large)return 5;if(size==V.SizeClass.Small)return 2;
    }
   }return 4;
  }return 0;
 }
 void Restrict(Entity e,float speed){
  if(speed==float.MaxValue||!EntityManager.HasComponent<V.CarNavigation>(e))return;
  var n=EntityManager.GetComponentData<V.CarNavigation>(e);if(n.m_MaxSpeed<=speed)return;
  caps.Add(new Cap{e=e,before=n.m_MaxSpeed,limit=speed});n.m_MaxSpeed=speed;EntityManager.SetComponentData(e,n);
 }
 void Scan(Gate g,DateTime date){
  g.cash.Cycle(date,g.Cost);if(g.pending>0){g.cash.Spend(g.pending);g.pending=0;}
  g.Demand(date,tick);bool busy=g.queue>=3;g.queue=0;
  bool morning=date.Hour>=7&&date.Hour<10,evening=date.Hour>=16&&date.Hour<19;
  long minute=date.Ticks/TimeSpan.TicksPerMinute;
  int index=0;
  foreach(var l in g.lanes){
   if(g.smart&&(l.queue>=(g.weekend?2:3)||busy&&l.queue>0||tick<g.breakdownEnd))l.until=tick+240;
   bool inbound=Vector3.Dot(l.forward,g.lanes[0].forward)>0;
   l.service=g.maintenance&&date.Hour==2&&(date.Day%g.lanes.Count)==index++;
   l.relief=l.service||l.blocked||tick<g.priorityEnd||(g.smart&&tick<l.until)||(g.peakExpress&&(inbound?morning:evening));
   l.queue=0;var objects=EntityManager.GetBuffer<N.LaneObject>(l.id,true);
   for(int i=0;i<objects.Length;i++){
    Entity e=objects[i].m_LaneObject;
    if(!Valid(e)||!EntityManager.HasComponent<V.Car>(e)||!EntityManager.HasComponent<V.CarCurrentLane>(e)||!EntityManager.HasComponent<Game.Objects.Transform>(e)||EntityManager.GetComponentData<V.CarCurrentLane>(e).m_Lane!=l.id)continue;
    float d=Vector3.Dot(l.center-(Vector3)EntityManager.GetComponentData<Game.Objects.Transform>(e).m_Position,l.forward);
    Visit v;if(!g.visits.TryGetValue(e,out v)){bool reverse=l.both&&d<0;v=new Visit(reverse?-d:d);v.reverse=reverse;g.visits[e]=v;}if(v.reverse)d=-d;
    if(v.seen==tick)continue;v.seen=tick;
    if(v.paid){if(d<0&&d> -18)l.openUntil=tick+32;continue;}
    int k=Kind(e);
    if(k==6&&g.priority&&d>0&&d<65){
     if(tick>=g.priorityEnd)g.priorityCalls++;
     g.priorityEnd=tick+120;
     foreach(var lane in g.lanes){lane.relief=true;lane.openUntil=tick+120;}
    }
    if(!v.screened&&d>=0&&d<32&&k!=6&&l.manualOK&&!l.service&&l.mode!=3&&l.mode!=5&&!l.blocked){
     v.screened=true;
     if(g.inspection&&l.mode==2&&k>=4&&HeavyLoad(e)){v.inspect=true;g.inspected++;}
     if(g.incidents&&tick>=g.nextIncident&&d>6&&((uint)(e.Index*397^e.Version^date.DayOfYear)%500)==0){
      v.recovery=tick+160;g.breakdownEnd=v.recovery;g.nextIncident=tick+2400;g.incidentsSeen++;
     }
    }
    if(g.incidents&&tick<v.recovery&&tick>=g.priorityEnd&&d>0&&!l.blocked)Restrict(e,0);
    bool check=g.inspection&&v.inspect&&l.mode==2&&!l.service&&!l.blocked&&tick>=g.priorityEnd;
    bool manual=check||!l.relief&&(l.mode==1||l.mode==2&&k>=4);
    if(d>0&&d<32&&k!=6&&!manual&&l.mode!=3&&l.mode!=5&&!l.service)
     Restrict(e,g.limit/3.6f*(g.weather&&wet?.7f:1f)*(busy&&g.smart?.8f:1f));
    if(d>=0&&d<32&&k!=6){
     if(EntityManager.HasComponent<Game.Objects.Moving>(e)&&Unity.Mathematics.math.lengthsq(EntityManager.GetComponentData<Game.Objects.Moving>(e).m_Velocity)<4)l.queue++;
     if(manual){Restrict(e,Math.Min(v.Limit(d,tick,check?112:g.upgrade?24:48),g.limit/3.6f*(g.weather&&wet?.7f:1f)));if(v.ready)l.openUntil=tick+45;}
     else if(d<30)l.openUntil=tick+80;
    }
    if(k==6&&d<32)l.openUntil=tick+60;
    if(v.Crossing(d)){
     if(v.start>=0){g.stops++;g.wait+=tick-v.start;}
     l.traffic++;l.openUntil=tick+45;
     long key=((long)e.Version<<32)|(uint)e.Index;
     Trip prior;
     bool recent=trips.TryGetValue(e,out prior)&&minute>=prior.minute&&minute-prior.minute<=1440;
     var dir=v.reverse?-l.forward:l.forward;
     bool back=recent&&prior.road==g.road&&Vector3.Dot(dir,prior.direction)<0;
     float meter=EntityManager.HasComponent<V.Odometer>(e)?EntityManager.GetComponentData<V.Odometer>(e).m_Distance:-1f;
     int km=0;
     if(recent&&prior.road!=g.road&&g.distance&&!l.service&&l.mode!=3&&k!=6&&!(l.mode==4&&k==3)){
      float direct=Vector3.Distance(prior.point,g.center),delta=meter-prior.meter;
      bool measured=prior.meter>=0&&delta>0&&delta>=direct*.95f&&delta<=250000;
      if(!measured)g.fallback++;
      km=Mathf.Clamp(Mathf.RoundToInt((measured?delta:direct)/1000f),0,250);
     }
     if(trips.Count>=65536)trips.Clear();
     trips[e]=new Trip{meter=meter,road=g.road,minute=minute,point=g.center,direction=dir};
     bool free=l.blocked||l.mode==3||l.service||(l.mode==4&&k==3);
     int fare=g.cash.Pay(key,free?6:k,date.Hour,!manual&&g.cash.Faults&&(e.Index+date.Day)%100==0,g,g.locals&&Local(e),g.green&&Electric(e),back,km,busy);
     if(fare>0){g.cash.Handle(manual);l.paidUntil=tick+30;}
    }
   }g.queue+=l.queue;
  }
  g.peak=Math.Max(g.peak,g.queue);
  if(tick%64<4){g.expired.Clear();foreach(var pair in g.visits)if(tick-pair.Value.seen>64)g.expired.Add(pair.Key);foreach(var e in g.expired)g.visits.Remove(e);}

 }
 internal string cityName="";internal DateTime now;
 protected override void OnUpdate(){
  if(fault)return;
  try{
   Undo();tick++;
   var clock=World.GetExistingSystemManaged<Game.Simulation.TimeSystem>();if(clock==null)return;now=clock.GetCurrentDateTime();night=now.Hour<6||now.Hour>=18;
   if(tick%256==1)Routes();if(gates.Count==0)return;
   var climate=World.GetExistingSystemManaged<Game.Simulation.ClimateSystem>();wet=climate!=null&&climate.precipitation.value>.1f;
   var city=World.GetExistingSystemManaged<Game.Simulation.CitySystem>();
   Entity account=city==null?Entity.Null:city.City;
   bool available=account!=Entity.Null&&EntityManager.HasComponent<Money>(account);
   var wallet=available?EntityManager.GetComponentData<Money>(account):default(Money);
   bool apply=live&&available&&!wallet.m_Unlimited;
   bankStatus=!live?"Preview only":!available?"City unavailable":wallet.m_Unlimited?"Unlimited funds":"City transfers on";
   balance=available?wallet.money:0;
   for(int i=gates.Count-1;i>=0;i--){
    var g=gates[i];bool ok=Valid(g.road);
    foreach(var l in g.lanes)if(!Valid(l.id)||!EntityManager.HasBuffer<N.LaneObject>(l.id))ok=false;
    if(!ok){if(g.model!=null)UnityEngine.Object.Destroy(g.model);gates.RemoveAt(i);current=0;note="Edited road removed. Place its plaza again.";continue;}
    long prevTotal=g.cash.Total,prevCost=g.cash.Expenses;
    Scan(g,now);
    if(!apply)continue;
    int gross=(int)(g.cash.Total-prevTotal),fees=(int)(g.cash.Expenses-prevCost);
    if(gross==0&&fees==0)continue;
    int before=wallet.money;
    if(gross>0)wallet.Add(gross);
    int afterGross=wallet.money;
    if(fees>0)wallet.Subtract(fees);
    EntityManager.SetComponentData(account,wallet);
    wallet=EntityManager.GetComponentData<Money>(account);
    balance=wallet.money;
    g.credited+=(long)afterGross-before;g.debited+=(long)afterGross-balance;deposited+=(long)balance-before;
    if((long)balance-before!=gross-fees)bankStatus="City balance limit";
   }
  }catch(Exception err){fault=true;Undo();Routes(true);live=false;note="Tolls paused • "+err.GetType().Name;Debug.LogWarning("Smart Toll Plaza paused: "+err);}
 }
}
}















