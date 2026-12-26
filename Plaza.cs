using UnityEngine;
namespace SmartTollPlaza {
public class Desk:MonoBehaviour {
 internal Tolls sys;
 bool shown;
 Rect panel=new Rect(24,106,416,510);

 static string[] modes={"Electronic","Stop","Trucks stop","Free"};
 Material finish;
 bool unavailable;
 bool EnsureFinish(){
  if(finish!=null)return true;
  if(unavailable)return false;
  foreach(var name in new[]{"HDRP/Lit","HDRP/Unlit","HDRenderPipeline/Lit","HDRenderPipeline/Unlit"}){
   var shader=Shader.Find(name);
   if(shader==null||!shader.isSupported)continue;
   var m=new Material(shader);
   if(!m.HasProperty("_BaseColor")&&!m.HasProperty("_UnlitColor")){Destroy(m);continue;}
   if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.32f);
   if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",.08f);
   finish=m;Debug.Log("Smart Toll Plaza renderer: "+name);return true;
  }
  unavailable=true;
  sys.note="No compatible shader. Plaza rendering unavailable.";
  Debug.LogError("Smart Toll Plaza: no supported HDRP material found.");
  return false;
 }
 void OnDestroy(){if(finish!=null)Destroy(finish);}
 Renderer Box(Transform p,Vector3 pos,Vector3 size,Color color){
  var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
  var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);
  o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=size;
  var r=o.GetComponent<Renderer>();r.sharedMaterial=finish;Paint(r,color);return r;
 }
 static readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
 static void Paint(Renderer r,Color color){
  tint.Clear();tint.SetColor("_UnlitColor",color);tint.SetColor("_BaseColor",color);r.SetPropertyBlock(tint);
 }
 void Cabin(Transform t,float x){
  var steel=new Color(.13f,.17f,.21f);var cream=new Color(.86f,.87f,.82f);
  var glass=new Color(.065f,.23f,.33f);var amber=new Color(1,.61f,.015f);
  var p=new GameObject("Collector island").transform;p.SetParent(t,false);p.localPosition=new Vector3(x,0,-1.5f);
  Box(p,new Vector3(0,.11f,0),new Vector3(1.04f,.22f,10),Color.gray);
  for(int i=0;i<16;i++)Box(p,new Vector3(0,.14f,-4.7f+i*.625f),new Vector3(1.06f,.19f,.62f),i%2==0?steel:amber);
  Box(p,new Vector3(0,.72f,0),new Vector3(.89f,1,2.16f),cream);
  Box(p,new Vector3(0,1.24f,0),new Vector3(.99f,.09f,2.26f),amber);
  Box(p,new Vector3(0,1.89f,0),new Vector3(.86f,1.23f,2.1f),glass);
  foreach(int side in new[]{-1,1}){
   foreach(float z in new[]{-1.04f,0,1.04f})Box(p,new Vector3(.425f*side,1.9f,z),new Vector3(.055f,1.25f,.065f),steel);
   Box(p,new Vector3(.45f*side,.55f,0),new Vector3(.025f,.15f,2.1f),steel);
   Box(p,new Vector3(0,.65f,side*3.9f),new Vector3(.23f,.85f,.23f),amber);
   Box(p,new Vector3(0,.85f,side*3.9f),new Vector3(.24f,.14f,.24f),steel);
  }
  Box(p,new Vector3(0,2.56f,0),new Vector3(1.15f,.16f,2.52f),steel);
  Box(p,new Vector3(0,2.67f,0),new Vector3(1.1f,.07f,2.45f),cream);
  Box(p,new Vector3(0,.85f,-4.75f),new Vector3(.75f,1.25f,.22f),amber);
  for(int i=0;i<3;i++)Box(p,new Vector3(0,.46f+i*.36f,-4.76f),new Vector3(.76f,.15f,.24f),steel);
 }
 void Build(Gate g){
  g.model=new GameObject("Toll plaza");
  g.model.transform.position=g.center;
  var teal=new Color(.03f,.27f,.29f);var gold=new Color(1,.65f,.04f);
  foreach(var l in g.lanes){
   var t=new GameObject("Lane").transform;t.SetParent(g.model.transform,false);
   t.position=l.center;t.rotation=Quaternion.LookRotation(l.forward);
      float z=g.canopy?5f:.45f;
   float span=4f;
   foreach(var other in g.lanes)if(other!=l)span=Mathf.Min(span,Vector3.Distance(other.center,l.center));
   span=Mathf.Clamp(span,3,4);
   if(g.canopy){
    bool left=false,right=false;
    foreach(var other in g.lanes)if(other!=l){
     float offset=Vector3.Dot(other.center-l.center,t.right);
     if(Mathf.Abs(offset)>span+.55f)continue;
     if(offset<0)left=true;else right=true;
    }
    if(!left)Cabin(t,-span*.5f-.46f);
    if(!right)Cabin(t,span*.5f+.46f);
    else if(span>=3.85f)Cabin(t,span*.5f);
    var dark=new Color(.08f,.12f,.15f);
    Box(t,new Vector3(0,5.29f,-z),new Vector3(2.25f,.89f,.23f),dark);
    Box(t,new Vector3(0,5.34f,-z-.12f),new Vector3(2.12f,.7f,.04f),teal);
    foreach(int side in new[]{-1,1}){
     Box(t,new Vector3(side*span*.46f,5.44f,0),new Vector3(.13f,.27f,9.92f),dark);
     Box(t,new Vector3(side*.95f,5.53f,-1),new Vector3(.15f,.12f,2.1f),Color.white);
     Box(t,new Vector3(side*.78f,5.31f,-z-.16f),new Vector3(.14f,.45f,.05f),Color.white);
     Box(t,new Vector3(side*.78f,5.31f,-z-.19f),new Vector3(.16f,.13f,.04f),gold);
    }
    Box(t,new Vector3(0,5.31f,3),new Vector3(.44f,.4f,.62f),dark);
    Box(t,new Vector3(0,5.29f,2.67f),new Vector3(.24f,.2f,.085f),Color.black);
    Box(t,new Vector3(0,6.1f,0),new Vector3(span-.08f,.16f,9.8f),new Color(.72f,.76f,.78f));
   }
   Box(t,new Vector3(0,5.8f,0),new Vector3(span,.42f,z*2),teal);
   Box(t,new Vector3(0,6,0),new Vector3(span,.07f,z*2+.02f),gold);
   foreach(int s in new[]{-1,1})Box(t,new Vector3(s*span*.49f,2.8f,0),new Vector3(.14f,5.6f,.2f),Color.gray);
   l.lamp=Box(t,new Vector3(0,g.canopy?5.3f:5.55f,-z-.22f),new Vector3(.75f,.23f,.14f),Color.green);
   if(!g.canopy)continue;
   Box(t,new Vector3(-span*.45f,.74f,1.5f),new Vector3(.34f,1.48f,.48f),gold);
   l.arm=new GameObject("Pivot").transform;l.arm.SetParent(t,false);l.arm.localPosition=new Vector3(-span*.45f,1,1.5f);
   Box(l.arm,new Vector3(1.4f,0,0),new Vector3(2.8f,.11f,.08f),Color.white);
   for(int i=0;i<5;i++)Box(l.arm,new Vector3(.3f+.55f*i,0,0),new Vector3(.23f,.12f,.09f),Color.red);
  }
 }
 void Update(){
  if(sys==null)return;
  var cam=Camera.main;if(cam==null)return;
  foreach(var g in sys.gates){
   bool near=Vector3.Distance(cam.transform.position,g.center)<350+350*sys.detail;
   if(!near){if(g.model!=null)g.model.SetActive(false);continue;}
   if(g.model==null){if(!EnsureFinish())return;Build(g);}
   if(!g.model.activeSelf)g.model.SetActive(true);
   foreach(var l in g.lanes){
    bool open=l.mode!=1||l.openUntil>sys.tick;
    Paint(l.lamp,open?Color.green:Color.red);
    if(l.arm!=null)l.arm.localRotation=Quaternion.RotateTowards(l.arm.localRotation,Quaternion.Euler(0,0,open?85:0),Time.deltaTime*210);
   }
  }
 }

 int page,offset;
 bool confirm;
 static readonly Color navy=new Color(.035f,.076f,.12f,.98f), card=new Color(.077f,.145f,.205f), mint=new Color(.24f,.87f,.74f), muted=new Color(.66f,.76f,.83f);
 GUIStyle label;
 void Fill(float x,float y,float w,float h,Color c){
  var old=GUI.color;GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=old;
 }
 void Text(float x,float y,float w,string value,int size=14,bool bold=false,bool secondary=false){
  label.fontSize=size;label.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;label.normal.textColor=secondary?muted:Color.white;
  label.alignment=TextAnchor.MiddleLeft;GUI.Label(new Rect(x,y,w,28),value,label);
 }
 bool Btn(float x,float y,float w,string value,bool active=false){
  var r=new Rect(x,y,w,32);bool hover=r.Contains(Event.current.mousePosition);
  Fill(x,y,w,32,active?mint:hover?new Color(.13f,.28f,.36f):card);
  label.fontSize=13;label.fontStyle=FontStyle.Bold;label.alignment=TextAnchor.MiddleCenter;label.normal.textColor=active?navy:Color.white;
  GUI.Label(r,value,label);return GUI.Button(r,"",GUIStyle.none);
 }
 void Metric(int col,int row,string name,long value){
  int x=18+col*194,y=179+row*79;Fill(x,y,186,71,card);
  Text(x+12,y+4,160,name,12,false,true);Text(x+12,y+32,162,value.ToString("N0"),20,true);
 }
 bool Switch(int y,string name,bool value){
  Text(20,y,286,name);return Btn(322,y,76,value?"On":"Off",value)?!value:value;
 }
 bool picking;
 void Markers(){
  var cam=Camera.main;if(cam==null)return;
  for(int i=0;i<sys.gates.Count;i++){
   var g=sys.gates[i];var v=cam.WorldToScreenPoint(g.center);
   if(v.z<=0||v.z>4000)continue;
   float x=v.x,y=Screen.height-v.y;
   if(shown&&panel.Contains(new Vector2(x,y-38)))continue;
   Fill(x-2,y-24,4,24,mint);Fill(x-5,y-4,10,8,mint);
   if(Btn(x-47,y-54,94,"TOLL  "+(i+1),shown&&sys.current==i)){
    if(!shown){panel.x=Screen.width-440;panel.y=108;}
    shown=true;sys.current=i;offset=page=0;picking=confirm=false;sys.preview=null;sys.note="Selected toll "+(i+1);
   }
  }
  if(sys.preview==null)return;
  foreach(var l in sys.preview.lanes){
   var v=cam.WorldToScreenPoint(l.center);if(v.z>0)Fill(v.x-6,Screen.height-v.y-6,12,12,mint);
  }
  var c=cam.WorldToScreenPoint(sys.preview.center);
  if(c.z>0){
   float x=Mathf.Clamp(c.x,66,Screen.width-66),y=Mathf.Clamp(Screen.height-c.y,60,Screen.height-10);
   Fill(x-60,y-47,120,32,navy);Text(x-44,y-45,108,"NEW SITE",15,true);
  }
 }
 void OnGUI(){
  if(sys==null)return;
  if(label==null)label=new GUIStyle(GUI.skin.label){clipping=TextClipping.Clip,wordWrap=false};
  if(!shown){
   if(Btn(80,14,158,"Smart Toll Plaza",true)){shown=true;panel.x=Screen.width-440;panel.y=108;}
   if(!shown){Markers();return;}
  }
  Markers();
  var ev=Event.current;
  if(picking){
   Fill(Screen.width/2-170,76,340,36,navy);Text(Screen.width/2-152,80,324,"Click a road   /   Right-click to cancel",15,true);
   if(ev.type==EventType.KeyDown&&ev.keyCode==KeyCode.Escape){picking=false;ev.Use();}
   if(ev.type==EventType.MouseDown&&!panel.Contains(ev.mousePosition)&&ev.button<=1){
    if(ev.button==0){sys.target=new Vector2(ev.mousePosition.x,Screen.height-ev.mousePosition.y);sys.command=1;}
    picking=false;ev.Use();
   }
  }
  panel.x=Mathf.Clamp(panel.x,0,Mathf.Max(0,Screen.width-panel.width));panel.y=Mathf.Clamp(panel.y,0,Mathf.Max(0,Screen.height-panel.height));
  panel=GUI.Window(675413,panel,Draw,"",GUIStyle.none);
 }
 void Draw(int id){
  Fill(0,0,416,510,navy);Fill(0,0,416,3,mint);
  Text(18,12,270,"Smart Toll Plaza",20,true);
  if(Btn(358,10,40,"X")){shown=false;picking=false;sys.preview=null;confirm=false;}
  Text(18,46,384,sys.note,12,false,true);
  if(sys.preview!=null){
   if(Btn(18,81,144,sys.preview.compact?"Place sensor":"Place booths",true)){sys.command=sys.preview.compact?3:2;page=offset=0;confirm=false;}
   if(Btn(168,81,146,sys.preview.compact?"Pick again":"Gantry",true)){if(sys.preview.compact){sys.preview=null;picking=true;}else{sys.command=3;page=offset=0;confirm=false;}}
   if(Btn(320,81,78,"Cancel"))sys.preview=null;
  }else{
   if(Btn(18,81,181,picking?"Cancel picking":"+  Pick road",true)){picking=!picking;confirm=false;sys.note=picking?"Click the road anywhere along its length.":"Selection canceled.";}
   if(sys.gates.Count==0){if(Btn(207,81,191,"Restore layout"))sys.command=6;}
   else if(sys.gates.Count==1){if(Btn(207,81,191,"Show toll 1")){page=0;sys.command=7;}}else if(Btn(207,81,191,"Plaza "+(sys.current+1)+" of "+sys.gates.Count+"    >")){sys.current=(sys.current+1)%sys.gates.Count;offset=0;confirm=false;sys.command=7;}
  }
  if(sys.gates.Count==0){
   Text(20,149,380,"Add your first toll",20,true);
   Text(20,200,380,"1   Choose Pick road above.");
   Text(20,240,380,"2   Click anywhere along a road.");
   Text(20,280,380,"3   Check the marker and confirm the toll.");
   Fill(18,344,380,101,card);
   Text(30,353,350,"Tight street or shared lane?",15,true);
   Text(30,383,350,"A compact sensor collects without stops.",13,false,true);
   Text(30,409,350,"Use a long straight road for physical booths.",13,false,true);
  }else{
   var g=sys.gates[sys.current];var a=g.cash;
   string[] tabs={"Overview","Rates","Lanes","Settings"};
   for(int i=0;i<4;i++)if(Btn(18+i*96,129,92,tabs[i],page==i)){page=i;confirm=false;}
   if(page==0){
    Metric(0,0,"Vehicles today",a.TodayCount);Metric(1,0,"Revenue today",a.Today);
    Metric(0,1,"Weekly revenue",a.Week);Metric(1,1,"Monthly revenue",a.Month);
    Metric(0,2,"Operating costs",a.Expenses);Metric(1,2,"Net income",a.Total-a.Expenses);
    Text(18,417,380,"Queue  "+g.queue+"     Peak  "+g.peak+"     Treasury  "+(sys.live?"on":"off"));
   }else if(page==1){
    for(int i=0;i<6;i++){
     int y=174+38*i;Text(20,y,110,Account.Names[i],14,true);Text(127,y,120,"Earned "+a.ByType[i],12,false,true);
     if(Btn(253,y,36,"-"))a.Prices[i]=System.Math.Max(0,a.Prices[i]-1);
     Text(302,y,52,a.Prices[i].ToString(),16,true);
     if(Btn(362,y,36,"+"))a.Prices[i]=System.Math.Min(999,a.Prices[i]+1);
    }
    Text(20,411,380,"Emergency vehicles pass free.",13,false,true);
   }else if(page==2){
    if(offset>=g.lanes.Count)offset=0;
    Text(18,171,385,"LANE           QUEUE        PASSED           COLLECTION",12,true,true);
    for(int i=offset;i<System.Math.Min(offset+5,g.lanes.Count);i++){
     var l=g.lanes[i];int y=204+40*(i-offset);
     Text(22,y,56,(i+1).ToString());Text(99,y,65,l.queue.ToString());Text(186,y,75,l.traffic.ToString());
     if(Btn(260,y,138,modes[l.mode]))l.mode=g.canopy?(l.mode+1)%4:3-l.mode;
    }
    if(g.lanes.Count>5&&Btn(18,413,380,"Next lanes"))offset=offset+5>=g.lanes.Count?0:offset+5;
   }else{
    sys.live=Switch(173,"City treasury  /  all plazas",sys.live);
    a.Rush=Switch(211,"Peak pricing  +25%",a.Rush);
    a.Discount=Switch(249,"Frequent driver discount",a.Discount);
    a.Faults=Switch(287,"Simulate payment failures",a.Faults);
    if(g.canopy)g.upgrade=Switch(325,"Faster booths  +10/day",g.upgrade);
    string[] quality={"Eco","Balanced","High"};
    for(int i=0;i<3;i++)if(Btn(18+i*128,364,124,quality[i],sys.detail==i))sys.detail=i;
    if(Btn(18,410,380,confirm?"Confirm removal":"Remove this plaza")){if(confirm)sys.command=4;confirm=!confirm;}
   }
   if(Btn(18,460,180,g.compact?"Locate sensor":g.canopy?"Locate booths":"Locate gantry"))sys.command=7;
   if(Btn(206,460,192,"Save city layout",true))sys.command=5;
  }
  GUI.DragWindow(new Rect(0,0,350,44));
 }
}
}



