using UnityEngine;
using System.Collections.Generic;
using HD=UnityEngine.Rendering.HighDefinition;
namespace SmartTollPlaza {
public class PlazaMeshes:MonoBehaviour{
 public List<Mesh> owned=new List<Mesh>();
 void OnDestroy(){foreach(var m in owned)if(m!=null)Destroy(m);}
}
public partial class Desk:MonoBehaviour {
 readonly Dictionary<Color,List<CombineInstance>> batches=new Dictionary<Color,List<CombineInstance>>();
 Transform root;
 Mesh cube;
 bool movable;
 void Bake(){
  var owner=root.gameObject.AddComponent<PlazaMeshes>();
  foreach(var group in batches){
   var obj=new GameObject("Architectural detail");obj.transform.SetParent(root,false);
   var mesh=new Mesh();owner.owned.Add(mesh);mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
   mesh.CombineMeshes(group.Value.ToArray(),true,true);
   obj.AddComponent<MeshFilter>().sharedMesh=mesh;
   var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=FinishFor(group.Key,mesh);Paint(r,group.Key);
  }
  batches.Clear();
 }
 void Part(Transform t,Vector3 pos,Vector3 size,Color color,Quaternion rot){
  List<CombineInstance> list;
  if(!batches.TryGetValue(color,out list))batches[color]=list=new List<CombineInstance>();
  list.Add(new CombineInstance{mesh=cube,transform=root.worldToLocalMatrix*t.localToWorldMatrix*Matrix4x4.TRS(pos,rot,size)});
 }
 void Beam(Transform t,Vector3 a,Vector3 b,float width,Color color){
  Part(t,(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),color,Quaternion.FromToRotation(Vector3.forward,b-a));
 }
 internal Tolls sys;
 bool shown;
 Rect panel=new Rect(24,106,464,560);

 static string[] modes={"Auto pass","Manual","Freight","Free","Bus pass","Express"};
 Material finish,metal,stone,glazing;
 Texture2D sheets,cement;
 static readonly Color roofColor=new Color(.49f,.535f,.56f),concrete=new Color(.64f,.615f,.565f),window=new Color(.14f,.235f,.275f);
 Material Surface(string name,ref Texture2D map,float gloss,float metallic){
  var m=new Material(finish);
  if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",gloss);
  if(m.HasProperty("_Metallic"))m.SetFloat("_Metallic",metallic);
  if(name==null)return m;
  try{
   if(!SystemInfo.SupportsTextureFormat(TextureFormat.DXT1))return m;
   using(var stream=typeof(Desk).Assembly.GetManifestResourceStream(name))
   using(var reader=new System.IO.BinaryReader(stream)){
    var data=reader.ReadBytes(11184824);
    map=new Texture2D(4096,4096,TextureFormat.DXT1,true,false){name=name,wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=8};
    map.LoadRawTextureData(data);map.Apply(false,true);
    if(m.HasProperty("_BaseColorMap"))m.SetTexture("_BaseColorMap",map);
    if(m.HasProperty("_UnlitColorMap")){m.SetTexture("_UnlitColorMap",map);m.EnableKeyword("_UNLIT_COLOR_MAP");}
   }
  }catch(System.Exception err){Debug.LogWarning("Plaza surface "+name+": "+err.Message);}
  return m;
 }
 Material FinishFor(Color c,Mesh mesh){
  if(c==window){
   if(glazing==null)glazing=Surface(null,ref sheets,.89f,.38f);
   return glazing;
  }
  bool roof=c==roofColor;
  if(!roof&&c!=concrete&&c!=silver&&c!=teal&&c!=ink)return finish;
  var vertices=mesh.vertices;var uv=mesh.uv;
  for(int i=0;i+3<vertices.Length;i+=4){
   var a=vertices[i];var u=(vertices[i+1]-a).normalized;var v=(vertices[i+3]-a).normalized;
   for(int j=0;j<4;j++){
    var p=vertices[i+j];
    uv[i+j]=new Vector2(Vector3.Dot(p,u),Vector3.Dot(p,v))/(c==concrete?3.2f:4.8f);
   }
  }
  mesh.uv=uv;mesh.RecalculateTangents();
  if(c==concrete){
   if(stone==null)stone=Surface("CastConcrete",ref cement,.14f,0);
   return stone;
  }
  if(metal==null)metal=Surface("StandingSeam",ref sheets,.43f,.36f);
  return metal;
 }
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
 void OnDestroy(){if(previewModel!=null&&previewModel.model!=null)Destroy(previewModel.model);foreach(var m in new[]{finish,metal,stone,glazing})if(m!=null)Destroy(m);
 if(sheets!=null)Destroy(sheets);if(cement!=null)Destroy(cement);if(cube!=null)Destroy(cube);}
 Renderer Box(Transform p,Vector3 pos,Vector3 size,Color color){
  if(!movable){Part(p,pos,size,color,Quaternion.identity);return null;}
  var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
  var c=o.GetComponent<Collider>();c.enabled=false;Destroy(c);
  o.transform.SetParent(p,false);o.transform.localPosition=pos;o.transform.localScale=size;
  var r=o.GetComponent<Renderer>();r.sharedMaterial=finish;Paint(r,color);return r;
 }
 static readonly MaterialPropertyBlock tint=new MaterialPropertyBlock();
 static void Paint(Renderer r,Color color){
  tint.Clear();
  float peak=color.maxColorComponent;
  if(peak>1){
   color=new Color(color.r/peak,color.g/peak,color.b/peak,1);
   tint.SetColor("_EmissiveColor",color*(peak>=5?1.15f:.48f));
  }
  tint.SetColor("_UnlitColor",color);tint.SetColor("_BaseColor",color);r.SetPropertyBlock(tint);
 }
 void Cabin(Transform t,float x){
  var steel=new Color(.13f,.17f,.21f);var cream=new Color(.86f,.87f,.82f);
  var glass=window;var amber=new Color(.83f,.52f,.115f);
  var p=new GameObject("Collector island").transform;p.SetParent(t,false);p.localPosition=new Vector3(x,0,-1.5f);
  Box(p,new Vector3(0,.11f,0),new Vector3(1.04f,.22f,10),concrete);
  for(int i=0;i<16;i++)Box(p,new Vector3(0,.14f,-4.7f+i*.625f),new Vector3(1.06f,.19f,.62f),i%2==0?steel:amber);
  Box(p,new Vector3(0,.72f,0),new Vector3(.89f,1,2.16f),cream);
  Box(p,new Vector3(0,1.24f,0),new Vector3(.99f,.09f,2.26f),amber);
  // Open side windows reveal the counter, seat and ticket terminal.
  foreach(int end in new[]{-1,1})Box(p,new Vector3(0,1.89f,1.04f*end),new Vector3(.84f,1.16f,.026f),glass);
  Box(p,new Vector3(0,1.31f,-.54f),new Vector3(.89f,.08f,.74f),silver);
  Box(p,new Vector3(0,1.5f,-.67f),new Vector3(.06f,.35f,.06f),steel);
  Box(p,new Vector3(0,1.72f,-.67f),new Vector3(.49f,.31f,.08f),steel);
  Box(p,new Vector3(0,1.72f,-.62f),new Vector3(.44f,.26f,.015f),cyan);
  Box(p,new Vector3(0,1.37f,-.31f),new Vector3(.38f,.04f,.14f),ink);
  Box(p,new Vector3(0,1.36f,.38f),new Vector3(.49f,.12f,.48f),ink);
  Box(p,new Vector3(0,1.64f,.63f),new Vector3(.49f,.6f,.08f),teal);
  Box(p,new Vector3(0,2.42f,0),new Vector3(.86f,.08f,2.1f),warm);
  foreach(int side in new[]{-1,1}){
   foreach(float z in new[]{-1.04f,0,1.04f})Box(p,new Vector3(.425f*side,1.9f,z),new Vector3(.055f,1.25f,.065f),steel);
   Box(p,new Vector3(.45f*side,.55f,0),new Vector3(.025f,.15f,2.1f),steel);
   Box(p,new Vector3(0,.65f,side*3.9f),new Vector3(.23f,.85f,.23f),amber);
   Box(p,new Vector3(0,.85f,side*3.9f),new Vector3(.24f,.14f,.24f),steel);
  }
  Box(p,new Vector3(0,2.44f,-1.1f),new Vector3(.68f,.07f,.09f),new Color(4,3.5f,2.5f));
  Box(p,new Vector3(0,1.96f,-1.07f),new Vector3(.85f,.04f,.04f),steel);
  Box(p,new Vector3(0,1.86f,-1.08f),new Vector3(.04f,1.2f,.04f),steel);
  Box(p,new Vector3(0,2.56f,0),new Vector3(1.15f,.16f,2.52f),steel);
  Box(p,new Vector3(0,2.67f,0),new Vector3(1.1f,.07f,2.45f),cream);
  Box(p,new Vector3(0,.85f,-4.75f),new Vector3(.75f,1.25f,.22f),amber);
  for(int i=0;i<3;i++)Box(p,new Vector3(0,.46f+i*.36f,-4.76f),new Vector3(.76f,.15f,.24f),steel);
 }
 static readonly Color ink=new Color(.045f,.085f,.12f),silver=new Color(.64f,.73f,.76f),gold=new Color(.82f,.55f,.16f),teal=new Color(.18f,.245f,.26f),warm=new Color(4.5f,3.8f,2.9f),cyan=new Color(.25f,3.5f,3.9f);
 static readonly Dictionary<char,string> glyph=new Dictionary<char,string>{
  {'T',"111010010010010"},{'O',"111101101101111"},{'L',"100100100100111"},
  {'P',"110101110100100"},{'A',"010101111101101"},{'S',"111100111001111"},
  {'F',"111100110100100"},{'R',"110101110101101"},{'E',"111100110100111"}};
 void Sign(Transform t,string word,float z,Color c){
  for(int i=0;i<word.Length;i++)for(int k=0;k<15;k++)if(glyph[word[i]][k]=='1')
   Box(t,new Vector3((i*4+k%3-7)*.096f,5.89f-k/3*.091f,z),new Vector3(.088f,.083f,.044f),c);
 }
 void Build(Gate g){
  if(cube==null){
   var vertices=new List<Vector3>();var tris=new List<int>();var uv=new List<Vector2>();
   foreach(var n in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right,Vector3.up,Vector3.down}){
    var u=Mathf.Abs(n.y)>.5f?Vector3.right:Vector3.up;var v=Vector3.Cross(n,u);int i=vertices.Count;
    vertices.Add((n-u-v)*.5f);vertices.Add((n+u-v)*.5f);vertices.Add((n+u+v)*.5f);vertices.Add((n-u+v)*.5f);
    tris.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});uv.AddRange(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up});
   }
   cube=new Mesh();cube.SetVertices(vertices);cube.SetUVs(0,uv);cube.SetTriangles(tris,0);cube.RecalculateNormals();cube.RecalculateTangents();
  }
  g.model=new GameObject("Toll plaza");root=g.model.transform;root.position=g.center;batches.Clear();movable=false;
  var teal=paints[g.color==0?g.style:g.color];
  bool placed=false;
  var posts=new List<Vector3>();
  foreach(var l in g.lanes){
   var t=new GameObject("Lane").transform;t.SetParent(root,false);t.position=l.center;t.rotation=Quaternion.LookRotation(l.forward);
   float left=2.1f,right=2.1f;bool edgeL=true,edgeR=true;
   foreach(var n in g.lanes)if(n!=l){
    var pos=t.InverseTransformPoint(n.center);
    if(Mathf.Abs(pos.z)>4||Mathf.Abs(pos.x)>5.25f)continue;
    if(pos.x<0){left=Mathf.Min(left,-pos.x*.5f);edgeL=false;}else{right=Mathf.Min(right,pos.x*.5f);edgeR=false;}
   }
   float width=left+right,x=(right-left)*.5f;
   bool booth=l.mode==1||l.mode==2;
   float z=g.compact?1.65f:g.style==4?1f:g.style==3?2f:g.canopy?5.4f:2.75f;
   float rise=new[]{.72f,.12f,.35f,.22f,.05f}[g.style];
   Details(g,l,t,left,right,z,rise,edgeL,edgeR,ref placed);
   for(int j=0;j<12;j++){
    float z0=z*(j/6f-1),z1=z*((j+1)/6f-1);
    float y0=6.3f+rise*(1-z0*z0/(z*z)),y1=6.3f+rise*(1-z1*z1/(z*z));
    var rot=Quaternion.Euler(-Mathf.Atan2(y1-y0,z1-z0)*Mathf.Rad2Deg,0,0);
    Part(t,new Vector3(x,(y0+y1)/2,(z0+z1)/2),new Vector3(width+.035f,.16f,new Vector2(z1-z0,y1-y0).magnitude+.025f),roofColor,rot);
    foreach(float seam in new[]{.15f,.5f,.85f})
     Part(t,new Vector3(-left+seam*width,(y0+y1)/2+.089f,(z0+z1)/2),new Vector3(.024f,.028f,new Vector2(z1-z0,y1-y0).magnitude+.01f),silver,rot);
    foreach(float side in new[]{-left+.08f,right-.08f}){
     Beam(t,new Vector3(side,y0-.13f,z0),new Vector3(side,y1-.13f,z1),.13f,teal);
     if(j%2==0)Beam(t,new Vector3(side,5.98f,z0),new Vector3(side,y1-.15f,z1),.065f,ink);
    }
   }
   foreach(float side in new[]{-left+.08f,right-.08f}){
    Box(t,new Vector3(side,5.97f,0),new Vector3(.13f,.16f,2*z),ink);
    if((side<0&&!edgeL)||(side>0&&!edgeR))continue;
    foreach(float f in new[]{-.58f,.58f}){
     Box(t,new Vector3(side,3,z*f),new Vector3(.26f,6,.28f),ink);
     Box(t,new Vector3(side,.48f,z*f),new Vector3(.48f,.96f,.54f),concrete);
     Box(t,new Vector3(side,1.01f,z*f),new Vector3(.44f,.08f,.51f),silver);
     foreach(float dx in new[]{-.17f,.17f})foreach(float dz in new[]{-.19f,.19f})
      Box(t,new Vector3(side+dx,1.07f,z*f+dz),new Vector3(.044f,.06f,.044f),ink);
     Beam(t,new Vector3(side,4.95f,z*f),new Vector3(side,6,z*f-.95f),.16f,ink);
     Beam(t,new Vector3(side,4.95f,z*f),new Vector3(side,6,z*f+.95f),.16f,ink);
    }
   }
   if(g.canopy&&booth){
    foreach(float side in new[]{-left,right}){
     bool edge=side<0?edgeL:edgeR;
     if(!edge&&Mathf.Abs(side)<1.86f)continue;
     float px=side+(edge?Mathf.Sign(side)*.48f:0);
     var point=t.TransformPoint(new Vector3(px,0,0));
     if(!posts.Exists(v=>Vector3.Distance(v,point)<1.4f)){Cabin(t,px);posts.Add(point);}
    }
   }
   foreach(int dir in new[]{-1,1}){
    Box(t,new Vector3(x,6.13f,dir*z),new Vector3(width,.47f,.22f),teal);
    Box(t,new Vector3(x,6.31f,dir*(z+.13f)),new Vector3(width,.075f,.05f),gold);
    Box(t,new Vector3(x,5.96f,dir*(z+.13f)),new Vector3(width,.04f,.045f),silver);
    foreach(float pos in new[]{-.52f,.52f}){
     Box(t,new Vector3(.91f*dir,5.88f,z*pos),new Vector3(.25f,.1f,.85f),ink);
     Box(t,new Vector3(.91f*dir,5.82f,z*pos),new Vector3(.16f,.026f,.73f),warm);
    }
   }
   var back=new GameObject("Rear lane display").transform;back.SetParent(t,false);back.localRotation=Quaternion.Euler(0,180,0);
   foreach(var face in new[]{t,back}){
   Box(face,new Vector3(0,5.68f,-z-.18f),new Vector3(2.75f,.78f,.17f),ink);
   Box(face,new Vector3(0,6.09f,-z-.28f),new Vector3(2.82f,.06f,.36f),ink);
   Sign(face,booth?"TOLL":l.mode==3?"FREE":g.style==1?"FAST":"PASS",-z-.28f,booth?warm:cyan);
   string numeral=(g.lanes.IndexOf(l)+1).ToString("00");
   if(face==back){
    for(int q=0;q<2;q++)for(int k=0;k<15;k++)if(numbers[numeral[q]-'0'][k]=='1')
     Box(face,new Vector3(-1.03f+(q*4+k%3-3)*.072f,5.86f-k/3*.09f,-z-.34f),new Vector3(.064f,.078f,.03f),warm);
   }
   }
   Box(t,new Vector3(.68f,5.44f,z*.68f),new Vector3(.44f,.33f,.72f),ink);
   Box(t,new Vector3(.68f,5.44f,z*.68f-.37f),new Vector3(.26f,.16f,.05f),cyan);
   l.arm=null;l.downlight=null;
   if(booth||(l.manualOK&&l.mode==0&&g.style!=4)){
    float pivot=-left+.18f;
    Box(t,new Vector3(pivot,.12f,1.8f),new Vector3(.5f,.24f,1.2f),concrete);
    Box(t,new Vector3(pivot,1.58f,1.8f),new Vector3(.4f,.12f,.48f),ink);
    Box(t,new Vector3(pivot,1.12f,1.8f),new Vector3(.44f,.38f,.5f),silver);
    Box(t,new Vector3(pivot,.76f,1.8f),new Vector3(.36f,1.52f,.42f),gold);
    Box(t,new Vector3(pivot,1.34f,1.56f),new Vector3(.28f,.26f,.12f),ink);
    Box(t,new Vector3(pivot,1.34f,1.49f),new Vector3(.18f,.12f,.04f),cyan);
    Box(t,new Vector3(pivot,1.03f,-2),new Vector3(.29f,2.06f,.25f),ink);
    Box(t,new Vector3(pivot,1.58f,-2.15f),new Vector3(.19f,.25f,.07f),cyan);
    l.arm=new GameObject("Barrier").transform;l.arm.SetParent(t,false);l.arm.localPosition=new Vector3(pivot,1.12f,1.8f);
    movable=true;
    float length=width-.48f;
    Box(l.arm,new Vector3(length/2,0,0),new Vector3(length,.145f,.095f),new Color(.9f,.89f,.84f));
    for(int i=0;i<6;i++)Box(l.arm,new Vector3((i+.5f)*length/6,0,0),new Vector3(length/12,.15f,.102f),new Color(.78f,.052f,.035f));
    movable=false;
   }
   movable=true;
   l.reader=Box(t,new Vector3(0,5.24f,-z-.26f),new Vector3(1.45f,.065f,.045f),teal);
   l.state=null;
   l.rearGo=Instantiate(l.arrow,back,false);l.rearStop=Instantiate(l.cross,back,false);
   l.cross.SetActive(l.arm!=null);l.arrow.SetActive(l.arm==null);
   l.rearStop.SetActive(l.arm!=null);l.rearGo.SetActive(l.arm==null);
   l.lamp=Box(t,new Vector3(1.05f,5.69f,-z-.3f),new Vector3(.075f,.075f,.07f),Color.white);
   movable=false;
   try{var lightObj=new GameObject("Canopy light");lightObj.transform.SetParent(t,false);lightObj.transform.localPosition=new Vector3(0,5.45f,-.6f);
   lightObj.transform.localRotation=Quaternion.Euler(90,0,0);
   var light=lightObj.AddComponent<Light>();light.type=LightType.Spot;light.range=11;light.spotAngle=69;light.shadows=LightShadows.None;light.color=new Color(1,.922f,.827f);
   var hd=lightObj.GetComponent<HD.HDAdditionalLightData>()??lightObj.AddComponent<HD.HDAdditionalLightData>();
   hd.SetIntensity(680,HD.LightUnit.Lumen);l.downlight=light;}catch(System.Exception err){Debug.LogWarning("Toll lighting unavailable: "+err.Message);}
  }
  Bake();
 }
 void Update(){
  if(sys==null)return;
  var cam=Camera.main;if(cam==null)return;
  if(previewModel!=sys.preview){
   if(previewModel!=null&&previewModel.model!=null)Destroy(previewModel.model);
   previewModel=sys.preview;
   if(previewModel!=null&&EnsureFinish()){
    previewModel.Preset(4);
    try{Build(previewModel);}catch(System.Exception ex){if(previewModel.model!=null)Destroy(previewModel.model);Debug.LogWarning(ex.Message);}
   }
  }
  foreach(var g in sys.gates){
   bool near=Vector3.Distance(cam.transform.position,g.center)<350+350*sys.detail;
   if(!near){if(g.model!=null)g.model.SetActive(false);continue;}
   if(g.model==null){if(!EnsureFinish())return;try{Build(g);}catch(System.Exception ex){Debug.LogWarning("Toll model failed: "+ex);sys.note="Rendering unavailable. Marker active.";if(g.model!=null)Destroy(g.model);g.model=new GameObject("Marker only");continue;}}
   if(!g.model.activeSelf)g.model.SetActive(true);
   foreach(var l in g.lanes){
    bool open=!l.blocked&&(l.arm==null||l.relief||l.openUntil>sys.tick);
    if(l.reader!=null)Paint(l.reader,l.paidUntil>sys.tick?new Color(.2f,5,1):l.service?gold:teal);
    if(l.downlight!=null)l.downlight.enabled=sys.night&&sys.detail>0&&Vector3.Distance(cam.transform.position,l.center)<(sys.detail==2?460:230);
    if(l.arrow!=null&&l.arrow.activeSelf!=open){l.arrow.SetActive(open);l.cross.SetActive(!open);}
    if(l.rearGo!=null&&l.rearGo.activeSelf!=open){l.rearGo.SetActive(open);l.rearStop.SetActive(!open);}
    if(l.lamp!=null&&l.state!=open){l.state=open;Paint(l.lamp,open?new Color(.01f,6,.28f):new Color(6,.02f,.01f));}
    if(l.arm!=null)l.arm.localRotation=Quaternion.RotateTowards(l.arm.localRotation,Quaternion.Euler(0,0,open?85:0),Time.deltaTime*310);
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
  int x=20+col*216,y=175+row*78;Fill(x,y,208,70,card);Fill(x,y,3,70,col==0?mint:new Color(.4f,.65f,1));
  Text(x+12,y+4,160,name,12,false,true);Text(x+12,y+32,189,value.ToString("N0"),20,true);
 }
 bool Switch(int y,string name,bool value){
  Text(20,y,320,name);return Btn(363,y,81,value?"On":"Off",value)?!value:value;
 }
 Gate previewModel;
 bool picking;
 void Markers(){
  var cam=Camera.main;if(cam==null)return;
  for(int i=0;i<sys.gates.Count;i++){
   var g=sys.gates[i];var v=cam.WorldToScreenPoint(g.center);
   if(v.z<=0||v.z>4000)continue;
   float x=v.x,y=Screen.height-v.y;
   if(shown&&panel.Contains(new Vector2(x,y-38)))continue;
   Fill(x-2,y-24,4,24,mint);Fill(x-5,y-4,10,8,mint);
   if(Btn(x-47,y-54,94,g.name.Length<=10?g.name:"TOLL  "+(i+1),shown&&sys.current==i)){
    if(!shown)OpenPanel();
    shown=true;more=false;sys.moving=null;sys.current=i;offset=page=0;picking=confirm=false;sys.preview=null;sys.note="Selected toll "+(i+1);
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
 const string pref="SmartTollPlaza.Launcher.";
 bool loaded,dragging,placed;
 Vector2 anchor,down,grab;
 void SavePosition(){
  PlayerPrefs.SetFloat(pref+"x",anchor.x);
  PlayerPrefs.SetFloat(pref+"y",anchor.y);
  PlayerPrefs.Save();
 }
 void OpenPanel(){
  if(!placed){
   panel.x=anchor.x>.5f?Screen.width-panel.width-24:24;
   panel.y=(Screen.height-panel.height)*.5f;
   placed=true;
  }
  shown=true;
 }
 void Launcher(){
  if(!loaded){
   anchor=new Vector2(Mathf.Clamp01(PlayerPrefs.GetFloat(pref+"x",0)),Mathf.Clamp01(PlayerPrefs.GetFloat(pref+"y",.5f)));
   loaded=true;
  }
  var e=Event.current;
  int id=GUIUtility.GetControlID(675414,FocusType.Passive);
  float dx=Mathf.Max(1,Screen.width-128),dy=Mathf.Max(1,Screen.height-48);
  var r=new Rect(8+anchor.x*dx,8+anchor.y*dy,112,32);
  var m=e.mousePosition;
  bool hover=r.Contains(m);
  switch(e.GetTypeForControl(id)){
   case EventType.MouseDown:
    if(!hover||GUIUtility.hotControl!=0)break;
    if(e.button==1){anchor=new Vector2(0,.5f);placed=false;e.Use();SavePosition();}
    else if(e.button==0){GUIUtility.hotControl=id;down=m;grab=m-r.position;dragging=false;e.Use();}
    break;
   case EventType.MouseDrag:
   case EventType.MouseUp:
    if(GUIUtility.hotControl!=id||e.button!=0)break;
    bool release=e.type==EventType.MouseUp;
    dragging|=(m-down).sqrMagnitude>=25;
    if(dragging)anchor=new Vector2(Mathf.Clamp01((m.x-grab.x-8)/dx),Mathf.Clamp01((m.y-grab.y-8)/dy));
    e.Use();
    if(release){
     GUIUtility.hotControl=0;
     if(dragging){placed=false;SavePosition();}
     else if(hover)OpenPanel();
    }
    break;
   case EventType.Ignore:
    if(GUIUtility.hotControl==id)GUIUtility.hotControl=0;
    break;
  }
  if(e.type!=EventType.Repaint)return;
  Fill(r.x,r.y,r.width,r.height,hover?card:navy);
  for(int i=0;i<6;i++)Fill(r.x+9+i%2*5,r.y+10+i/2*5,3,3,mint);
  Text(r.x+24,r.y+2,87,"Toll Plaza",14,true);
 }
 void OnGUI(){
  if(sys==null)return;
  if(label==null)label=new GUIStyle(GUI.skin.label){clipping=TextClipping.Clip,wordWrap=false};
  if(!shown){
   Launcher();
   if(!shown)return;
  }
  if(!picking)Markers();
  var ev=Event.current;
  if(picking){
   Fill(Screen.width/2-170,76,340,36,navy);Text(Screen.width/2-152,80,324,"Click a road   /   Right-click to cancel",15,true);
   if(ev.type==EventType.KeyDown&&ev.keyCode==KeyCode.Escape){picking=false;sys.moving=null;sys.note="Selection canceled.";ev.Use();}
   if(ev.type==EventType.MouseDown&&!panel.Contains(ev.mousePosition)&&ev.button<=1){
    if(ev.button==1){sys.moving=null;sys.note="Selection canceled.";}if(ev.button==0){sys.target=new Vector2(ev.mousePosition.x,Screen.height-ev.mousePosition.y);sys.command=1;}
    picking=false;ev.Use();
   }
  }
  panel.x=Mathf.Clamp(panel.x,0,Mathf.Max(0,Screen.width-panel.width));panel.y=Mathf.Clamp(panel.y,0,Mathf.Max(0,Screen.height-panel.height));
  panel=GUI.Window(675413,panel,Draw,"",GUIStyle.none);
 }

 void Row(int y,string title,string amount,bool accent=false){
  Fill(20,y,424,34,accent?new Color(.05f,.28f,.27f):card);
  Text(32,y+3,227,title,14,accent,!accent);Text(268,y+3,169,amount,15,true);
 }
 string Cash(long n){return (n<0?"-$":"$")+System.Math.Abs(n).ToString("N0");}
 void Draw(int id){
  Fill(0,0,464,560,navy);Fill(0,0,464,4,mint);
  Text(20,12,245,"Smart Toll Plaza",21,true);

  if(Btn(408,11,36,"X")){shown=picking=confirm=false;sys.moving=null;sys.preview=null;}
  if(sys.preview==null&&sys.gates.Count>0&&Btn(265,11,132,more?"<   Main":"More tools   >",more)){
   more=!more;page=offset=0;confirm=false;GUI.FocusControl(null);
  }
  // Keep the drag handle clear of both title-bar controls.
  GUI.DragWindow(new Rect(0,0,255,44));
  Text(20,46,425,sys.note,13,false,true);
  if(sys.preview!=null){
   var site=sys.preview;
   int count=site.lanes.FindAll(l=>l.manualOK).Count;
   if(Btn(20,82,198,"Pick another road")){sys.preview=null;picking=true;return;}
   if(Btn(226,82,218,"Cancel placement")){sys.preview=null;sys.moving=null;sys.note="Placement canceled.";return;}
   Text(20,140,420,sys.moving!=null?"Move plaza  /  $250":"Build plaza  /  "+Cash(500*site.lanes.Count),20,true);
   Text(20,176,424,site.lanes.Count+" lanes    /    "+count+" eligible for barriers",15,false,true);
   if(count>0&&Btn(20,228,135,"Manual",true)){sys.command=2;more=false;page=offset=0;}
   Text(169,230,280,count>0?"Stop at a striped barrier":"Needs a longer vehicle lane",14,false,true);
   if(Btn(20,286,135,"Auto pass",count==0)){sys.command=3;more=false;page=offset=0;}
   Text(169,288,280,"Early opening on eligible lanes",14,false,true);
   if(count>0&&site.lanes.Count>1&&Btn(20,344,135,"Mixed")){sys.command=8;more=false;page=offset=0;}
   Text(169,346,280,count>0&&site.lanes.Count>1?"Alternate gates and pass lanes":"Mixed layout unavailable",14,false,true);
   Text(20,408,424,"Mixed preview. Restricted lanes stay automatic.",14,false,true);
   Text(20,452,424,"Operating costs per lane per game day",14,true);
   Text(20,484,424,"Manual  $36 + $2 per paid crossing",14,false,true);
   Text(20,511,424,"Auto pass  $12 + $1 per paid crossing",14,false,true);
   confirm=false;return;
  }
  if(Btn(20,82,190,picking?"Cancel picking":"+  Pick road",true)){
   sys.moving=null;picking=!picking;confirm=false;sys.note=picking?"Click anywhere along a vehicle road.":"Selection canceled.";
  }
  if(sys.gates.Count==0){
   if(Btn(219,82,225,"Restore layout"))sys.command=6;
   Text(20,159,424,"Build your first plaza",22,true);
   Row(219,"01   Pick a road","Click on the map");
   Row(261,"02   Check the site","Look for lane dots");
   Row(303,"03   Select the layout","Manual, auto or mixed");
   Text(20,371,423,"Tolls and operating costs affect the city budget.",14,true);
   Text(20,405,425,"Unlimited funds cities show estimates only.",14,false,true);
   Text(20,443,425,"Save layouts manually. One slot per city name.",14,false,true);
   return;
  }
  if(Btn(219,82,225,sys.gates.Count==1?"Locate plaza 01":"Plaza "+(sys.current+1)+" / "+sys.gates.Count+"      Next >")){
   picking=false;sys.moving=null;sys.current=(sys.current+1)%sys.gates.Count;offset=0;confirm=false;sys.command=7;
  }
  var g=sys.gates[sys.current];var a=g.cash;
  string[] tabs=more?new[]{"Design","Traffic","Passes","Reports","Network"}:new[]{"Overview","Money","Lanes","Rates","Settings"};

  for(int i=0;i<5;i++)if(Btn(20+i*86,128,80,tabs[i],page==i)){page=i;confirm=false;}
  if(more)Extra(g);else if(page==0){
   Metric(0,0,"TODAY   /   VEHICLES",a.TodayCount);Metric(1,0,"TODAY   /   INCOME  $",a.Today);
   Metric(0,1,"TODAY   /   COSTS  $",a.TodayExpenses);Metric(1,1,"TODAY   /   NET  $",a.Today-a.TodayExpenses);
   Row(337,"Queue  "+g.queue+"    Peak  "+g.peak,g.lanes.Count+" lanes");
   Row(379,"City change this session",Cash(g.credited-g.debited),true);
   Text(20,426,424,sys.bankStatus+"    /    City balance  "+Cash(sys.balance),15,true);
   Text(20,461,424,g.name+"    /    "+designs[g.style]+"   /   "+(sys.night?"Night":"Day"),14,false,true);
  }else if(page==1){
   Text(20,172,422,g.name+"   /   SESSION",13,true,true);
   Row(205,"Tolls "+Cash(a.Total),"Build "+Cash(-a.Capital));Row(244,"Processing costs",Cash(-a.Handling));
   Row(283,"Upkeep  "+Cash(g.Cost)+" per day",Cash(-a.Upkeep));
   Row(322,"Operating result",Cash(a.Total-a.Expenses+a.Capital),true);
   Row(361,"City received",Cash(g.credited));Row(400,"City paid",Cash(-g.debited));
   Text(20,439,425,sys.bankStatus+"    /    City funds  "+Cash(sys.balance),14,true);
   Text(20,469,425,"All plazas credited to city, net   "+Cash(sys.deposited),14,false,true);
  }else if(page==2){
   if(offset>=g.lanes.Count)offset=0;
   if(!g.compact&&Btn(20,179,135,"Manual"))g.Preset(1);
   if(Btn(164,179,135,"Auto pass",!g.canopy))g.Preset(0);
   if(!g.compact&&g.lanes.Count>1&&Btn(308,179,136,"Mixed"))g.Preset(4);
   Text(20,218,425,"LANE          QUEUE       PASSED       CLICK TO CHANGE",12,true,true);
   for(int i=offset;i<System.Math.Min(offset+5,g.lanes.Count);i++){
    var l=g.lanes[i];int y=249+38*(i-offset);
    Text(22,y,60,(i+1).ToString("00"),15,true);Text(103,y,65,l.queue.ToString());Text(181,y,75,l.traffic.ToString());
    if(Btn(260,y,184,(l.blocked?"Closed":l.service?"Service":l.relief?"Auto relief":modes[l.mode])+(l.manualOK?"  >":"  /  restricted"),l.mode==1))g.Change(l,l.manualOK?(l.mode+1)%6:l.mode==0?3:(l.mode+1)%6);
   }
   if(g.lanes.Count>5&&Btn(20,449,424,"Next lanes   "+(offset+1)+" - "+Mathf.Min(offset+5,g.lanes.Count)+" of "+g.lanes.Count))offset=offset+5>=g.lanes.Count?0:offset+5;
   if(g.lanes.Count<=5)Text(20,448,420,"Bus pass exempts buses. Express has no speed cap.",13,false,true);
  }else if(page==3){
   Text(20,176,425,"VEHICLE                 RECEIPTS                 BASE FEE",13,true,true);
   int oldPrice=a.Prices[0];
   for(int i=0;i<6;i++){
    int y=214+41*i;Text(20,y,110,Account.Names[i],15,true);Text(145,y,123,Cash(a.ByType[i]),14,false,true);
    if(Btn(283,y,40,"-"))a.Prices[i]=System.Math.Max(0,a.Prices[i]-1);
    Text(337,y,64,Cash(a.Prices[i]),16,true);
    if(Btn(404,y,40,"+"))a.Prices[i]=System.Math.Min(999,a.Prices[i]+1);
   }
   if(oldPrice!=a.Prices[0])g.Change(null,0);
   Text(20,464,424,"Emergency vehicles always pass free.",14,false,true);
  }else{
   sys.live=Switch(179,"Apply income and costs to city",sys.live);
   a.Rush=Switch(221,"Peak pricing  +25%",a.Rush);
   a.Discount=Switch(263,"Frequent driver discount",a.Discount);
   a.Faults=Switch(305,"Simulate payment failures",a.Faults);
   if(g.canopy)g.upgrade=Switch(347,"Faster gates  +$12 per day",g.upgrade);
   string[] quality={"Eco","Balanced","High"};
   for(int i=0;i<3;i++)if(Btn(20+i*144,392,136,quality[i],sys.detail==i))sys.detail=i;
   if(Btn(20,447,424,confirm?"Confirm removal":"Remove selected plaza")){if(confirm)sys.command=4;confirm=!confirm;}
  }
  Fill(20,497,424,1,card);
  if(Btn(20,510,202,"Locate on map"))sys.command=7;
  if(Btn(230,510,214,"Save layout",true))sys.command=5;
 }
}
}







