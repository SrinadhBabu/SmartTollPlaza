using System;
using System.Collections.Generic;
using Unity.Entities;
using Unity.Collections;
using UnityEngine;
using N=Game.Net;
using V=Game.Vehicles;
using P=Game.Pathfind;
namespace SmartTollPlaza {
public partial class Gate {
 public bool adaptive, routing, incidents, priority, calendar, inspection;
 public int surge, priorityEnd, incidentsSeen, inspected, priorityCalls, closed=-1, breakdownEnd, nextIncident;
 public bool weekend;
 public int pricePercent=>adaptive?surge:0;
 public void Demand(DateTime date,int tick){
  weekend=calendar&&(date.DayOfWeek==DayOfWeek.Saturday||date.DayOfWeek==DayOfWeek.Sunday||
    (date.Month==1&&date.Day==1)||(date.Month==12&&date.Day==31));
  if(!adaptive)surge=0;
  else if(queue>=6)surge=50;
  else if(queue>=3)surge=25;
  else if(queue==0)surge=0;
  else surge=Math.Min(surge,25);
  if(!incidents)breakdownEnd=0;
  if(!priority)priorityEnd=0;
 }
 public string Report(int tick){
  var s=new System.Text.StringBuilder("Smart Toll Plaza 0.9.9 | Traffic beta | ");
  s.Append("Queue ").Append(queue).Append(" | limit ").Append(limit).Append(" | adaptive ").Append(adaptive)
   .Append(" +").Append(surge).Append("% | routing ").Append(routing).Append(" | relief ").Append(smart)
   .Append(" | seasonal ").Append(calendar).Append("/").Append(weekend).Append(" | breakdowns ").Append(incidents)
   .Append("/").Append(incidentsSeen).Append(" active ").Append(tick<breakdownEnd).Append(" | priority ").Append(priority)
   .Append("/").Append(priorityCalls).Append(" | inspections ").Append(inspection).Append("/").Append(inspected);
  for(int i=0;i<lanes.Count;i++)s.Append(" | Lane ").Append(i+1).Append(" ").Append(lanes[i].mode)
   .Append(" queue ").Append(lanes[i].queue).Append(lanes[i].blocked?" blocked":"");
  return s.ToString();
 }
}
public partial class BeforeTraffic:Game.GameSystemBase{
 protected override void OnUpdate(){World.GetExistingSystemManaged<Tolls>()?.ApplyBlocks();}
}
public partial class AfterTraffic:Game.GameSystemBase{
 protected override void OnUpdate(){World.GetExistingSystemManaged<Tolls>()?.RestoreBlocks();}
}
public partial class Tolls {
 struct Patch { public Entity id; public byte a,b,start,end; }
 readonly List<Patch> patches=new List<Patch>();
 internal void RestoreBlocks(){
  foreach(var p in patches){
   if(!EntityManager.HasComponent<N.CarLane>(p.id))continue;
   var c=EntityManager.GetComponentData<N.CarLane>(p.id);
   if(c.m_BlockageStart!=p.start||c.m_BlockageEnd!=p.end)continue;
   c.m_BlockageStart=p.a;c.m_BlockageEnd=p.b;EntityManager.SetComponentData(p.id,c);
  }
  patches.Clear();
 }
 bool ParallelOpen(Gate g,Lane l){
  if(!l.manualOK||l.both||!EntityManager.HasComponent<N.SlaveLane>(l.id))return false;
  var group=EntityManager.GetComponentData<N.SlaveLane>(l.id);
  foreach(var other in g.lanes){
   if(other==l||other.both||!other.manualOK||Vector3.Dot(l.forward,other.forward)<.95f||
      !EntityManager.HasComponent<N.SlaveLane>(other.id)||!EntityManager.HasComponent<N.CarLane>(other.id))continue;
   var sibling=EntityManager.GetComponentData<N.SlaveLane>(other.id);
   var c=EntityManager.GetComponentData<N.CarLane>(other.id);
   if(group.m_MasterIndex==sibling.m_MasterIndex&&group.m_Group==sibling.m_Group&&
      c.m_BlockageStart>=c.m_BlockageEnd&&(c.m_Flags&(N.CarLaneFlags.Forbidden|N.CarLaneFlags.PublicOnly))==0)return true;
  }
  return false;
 }
 internal void ApplyBlocks(){
  RestoreBlocks();
  if(!playing||fault)return;
  try{
   foreach(var g in gates){
    foreach(var l in g.lanes)l.blocked=false;
    if(g.closed<0||g.closed>=g.lanes.Count||tick<g.priorityEnd)continue;
    var lane=g.lanes[g.closed];
    if(!Valid(g.road)||!Valid(lane.id)||!EntityManager.HasComponent<N.CarLane>(lane.id)||!ParallelOpen(g,lane))continue;
    var c=EntityManager.GetComponentData<N.CarLane>(lane.id);
    if(c.m_BlockageStart<c.m_BlockageEnd)continue;
    int mid=Mathf.Clamp(Mathf.RoundToInt(lane.fraction*255),6,249);
    var p=new Patch{id=lane.id,a=c.m_BlockageStart,b=c.m_BlockageEnd,start=(byte)(mid-5),end=(byte)(mid+5)};
    patches.Add(p);c.m_BlockageStart=p.start;c.m_BlockageEnd=p.end;
    EntityManager.SetComponentData(lane.id,c);lane.blocked=true;
   }
  }catch(Exception ex){RestoreBlocks();foreach(var g in gates)g.closed=-1;note="Closures disabled: "+ex.GetType().Name;Debug.LogWarning(ex);}
 }
 // Change routing estimates only. The road's original flow data remains game-owned.
 readonly Dictionary<Entity,byte> applied=new Dictionary<Entity,byte>();
 readonly Dictionary<Entity,byte> desired=new Dictionary<Entity,byte>();
 internal void Routes(bool clear=false){
  if(applied.Count==0&&(clear||!gates.Exists(g=>g.routing)))return;
  var q=World.GetExistingSystemManaged<P.PathfindQueueSystem>();if(q==null)return;
  desired.Clear();
  if(!clear)foreach(var g in gates)if(g.routing)foreach(var l in g.lanes){
   if(l.mode==3||l.service||!Valid(l.id)||!EntityManager.HasComponent<N.CarLane>(l.id))continue;
   int fare=g.cash.Prices[0]*(100+g.surge)/100;
   if(fare==0)continue;
   var native=EntityManager.GetComponentData<N.CarLane>(l.id).m_FlowOffset;
   desired[l.id]=(byte)Math.Min(220,Math.Max((int)native,Math.Min(160,fare*5)+Math.Min(60,l.queue*10)));
   if(native>desired[l.id])desired[l.id]=native;
  }
  if(applied.Count==0&&desired.Count==0)return;
  var action=new P.FlowAction(Allocator.Persistent);
  foreach(var pair in applied)if(!desired.ContainsKey(pair.Key)&&Valid(pair.Key)&&EntityManager.HasComponent<N.CarLane>(pair.Key))
   action.m_FlowData.Enqueue(new P.FlowActionData{m_Owner=pair.Key,m_FlowOffset=EntityManager.GetComponentData<N.CarLane>(pair.Key).m_FlowOffset});
  foreach(var pair in desired)action.m_FlowData.Enqueue(new P.FlowActionData{m_Owner=pair.Key,m_FlowOffset=pair.Value});
  q.Enqueue(action,default);
  applied.Clear();foreach(var p in desired)applied.Add(p.Key,p.Value);
 }
 bool HeavyLoad(Entity e){
  if(!EntityManager.HasComponent<V.DeliveryTruck>(e)||!EntityManager.HasComponent<Game.Prefabs.PrefabRef>(e))return false;
  var prefab=EntityManager.GetComponentData<Game.Prefabs.PrefabRef>(e).m_Prefab;
  if(!EntityManager.HasComponent<Game.Prefabs.DeliveryTruckData>(prefab))return false;
  int capacity=EntityManager.GetComponentData<Game.Prefabs.DeliveryTruckData>(prefab).m_CargoCapacity;
  return capacity>0&&EntityManager.GetComponentData<V.DeliveryTruck>(e).m_Amount>=capacity*.9f;
 }
}
}
