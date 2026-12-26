using System;
using System.Collections.Generic;
using System.Linq;
using TMProOld;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

internal sealed class PingOverlay : IDisposable {
 sealed class Visual {public GameObject Root=null!;public TextMeshPro Text=null!;public MeshRenderer Ring=null!;}
 readonly Dictionary<int,Visual> visuals=new();
 readonly MaterialPropertyBlock block=new();
 Mesh? mesh;Material? material;
 readonly Dictionary<byte,Mesh> shapes=new();
 internal static readonly string[] Meanings={"Come here","Danger","Secret","Ready","Wait","Follow me","Need healing","Thanks"};
 Mesh Shape(byte kind) {
  if(shapes.TryGetValue(kind,out var existing))return existing;
  int count=kind==1?3:kind==3?12:4;float start=kind==2?Mathf.PI/4:Mathf.PI/2;
  var vertices=new Vector3[count*2];var triangles=new List<int>();
  for(int i=0;i<count;i++){float a=start+i*Mathf.PI*2/count;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);vertices[i]=d;vertices[i+count]=d*.72f;int j=(i+1)%count;triangles.AddRange(new[]{i,j,i+count,j,j+count,i+count});}
  var shape=new Mesh{name="HC typed ping "+Meanings[kind]};shape.vertices=vertices;shape.uv=new Vector2[vertices.Length];shape.triangles=triangles.ToArray();shape.RecalculateBounds();shapes[kind]=shape;return shape;
 }
 PingMark? local;
 uint sequence;
 double lastPing=double.NegativeInfinity;
 Color localColour=Color.white;
 string notice="";float noticeUntil;
 internal string TypeNotice=>Time.realtimeSinceStartup<noticeUntil?notice:"";
 public bool Input(Plugin plugin) {
  if(!plugin.PingsEnabled.Value){local=null;return false;}
  if(!Application.isFocused||!PartyOverlay.Visible||plugin.PingKey.Value==KeyCode.None||
   HealthClient.Api?.UiManager.ChatBox.IsOpen==true||!Rules.CanPing(Time.realtimeSinceStartup,lastPing))return false;
  var selected=EventSystem.current?.currentSelectedGameObject;
  if(selected!=null&&selected.activeInHierarchy&&selected.GetComponentInParent<Selectable>()!=null)return false;
  if(plugin.PingCycleKey.Value!=KeyCode.None&&UnityEngine.Input.GetKeyDown(plugin.PingCycleKey.Value)){plugin.PingType.Value=Meanings[(Math.Max(0,Array.IndexOf(Meanings,plugin.PingType.Value))+1)%Meanings.Length];plugin.SaveSettings();notice="Ping: "+plugin.PingType.Value;noticeUntil=Time.realtimeSinceStartup+2;return false;}
  if(plugin.InputOverlayOpen||!UnityEngine.Input.GetKeyDown(plugin.PingKey.Value))return false;
  return Send(plugin,(byte)Math.Max(0,Array.IndexOf(Meanings,plugin.PingType.Value)));
 }
 internal bool Send(Plugin plugin,byte kind,bool atPlayer=false) {
  if(kind>=Meanings.Length||!plugin.PingsEnabled.Value||!PartyOverlay.Visible||!Rules.CanPing(Time.realtimeSinceStartup,lastPing))return false;
  var owner=new HealthPacket();OwnerProbe.Capture(owner);if(owner.Status!=OwnerStatus.Alive)return false;
  var camera=GameCameras.instance.mainCamera;var at=HeroController.instance.transform.position;
  if(!atPlayer&&plugin.PingTarget.Value=="Cursor"&&camera.pixelRect.Contains(UnityEngine.Input.mousePosition)) {
   var mouse=UnityEngine.Input.mousePosition;mouse.z=camera.WorldToScreenPoint(at).z;at=camera.ScreenToWorldPoint(mouse);
  }
  if(++sequence==0)sequence=1;
  local=new PingMark{Sequence=sequence,Kind=kind,Scene=owner.Scene,X=at.x,Y=at.y,Expires=Time.realtimeSinceStartup+6};
  localColour=new Color(owner.Red,owner.Green,owner.ColourBlue,1);lastPing=Time.realtimeSinceStartup;plugin.Context.Activity();return true;
 }
 public void Capture(HealthPacket p,Plugin plugin) {
  if(local==null)return;
  if(!plugin.PingsEnabled.Value||local.Scene!=p.Scene||local.Expires<=Time.realtimeSinceStartup){local=null;return;}
  p.PingKnown=true;p.PingSequence=local.Sequence;p.PingX=local.X;p.PingY=local.Y;p.PingScene=local.Scene;
  p.PingKind=local.Kind;
  p.PingAge=Mathf.Clamp(6-(float)(local.Expires-Time.realtimeSinceStartup),0,5.999f);
 }
 Visual Create(int id,int layer,Plugin plugin) {
  if(mesh==null) {
   var v=new Vector3[8];for(int i=0;i<4;i++){float a=i*Mathf.PI/2;var d=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);v[i]=d;v[i+4]=d*0.74f;}
   var triangles=new List<int>();for(int i=0;i<4;i++){int j=(i+1)%4;triangles.AddRange(new[]{i,j,i+4,j,j+4,i+4});}
   mesh=new Mesh{name="HC teammate ping diamond"};mesh.vertices=v;mesh.uv=new Vector2[8];mesh.triangles=triangles.ToArray();mesh.RecalculateBounds();
   material=new Material(Shader.Find("Sprites/Default")){name="HC ping display",mainTexture=Texture2D.whiteTexture};
  }
  var root=new GameObject("HC teammate ping "+id);root.layer=layer;root.transform.SetParent(plugin.transform,false);
  root.AddComponent<MeshFilter>().sharedMesh=mesh;var ring=root.AddComponent<MeshRenderer>();ring.sharedMaterial=material;
  var label=new GameObject("HC ping name");label.layer=layer;label.transform.SetParent(plugin.transform,false);
  var text=label.AddComponent<TextMeshPro>();text.richText=false;text.enableWordWrapping=false;text.alignment=TextAlignmentOptions.Center;
  var font=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f=>f.name=="Perpetua-SDF");if(font!=null)text.font=font;
  var result=new Visual{Root=root,Text=text,Ring=ring};visuals[id]=result;return result;
 }
 public void Draw(Plugin plugin) {
  if(!plugin.PingsEnabled.Value||!PartyOverlay.Visible){Hide();return;}
  var cameras=GameCameras.instance;var game=cameras.mainCamera;var hud=cameras.hudCamera;
  var basis=cameras.hudCanvasSlideOut;if(game==null||hud==null||basis==null){Hide();return;}
  string scene=SceneManager.GetActiveScene().name;double now=Time.realtimeSinceStartup;
  var keep=new HashSet<int>();int sortingLayer=basis.GetComponentInChildren<Renderer>(true)?.sortingLayerID??0;
  float depth=hud.WorldToScreenPoint(basis.transform.position).z;
  void Mark(int id,string name,PingMark mark,Color colour) {
   var projected=game.WorldToViewportPoint(new Vector3(mark.X,mark.Y,HeroController.instance.transform.position.z));
   var viewport=game.pixelRect;float factor=viewport.height/1080*plugin.HudScale.Value;
   Vector2 point;
   if(projected.z>0&&projected.x>=0&&projected.x<=1&&projected.y>=0&&projected.y<=1)
    point=new Vector2(viewport.x+projected.x*viewport.width,viewport.y+projected.y*viewport.height);
   else {var d=new Vector2(projected.x-.5f,projected.y-.5f);if(projected.z<0)d=-d;var edge=Rules.EdgePoint(d.x,d.y,viewport.width,viewport.height,56*factor);point=new Vector2(viewport.x+edge.X,viewport.y+edge.Y);}
   if(!visuals.TryGetValue(id,out var visual))visual=Create(id,basis.gameObject.layer,plugin);keep.Add(id);
   float alpha=(float)Math.Min(0.9,Math.Max(0,mark.Expires-now));colour.a=alpha;
   visual.Root.SetActive(true);visual.Root.transform.position=hud.ScreenToWorldPoint(new Vector3(point.x,point.y,depth));
   visual.Root.GetComponent<MeshFilter>().sharedMesh=Shape(mark.Kind);
   visual.Root.transform.rotation=hud.transform.rotation;visual.Root.transform.localScale=Vector3.one*(hud.orthographicSize*2/Screen.height*14*factor);
   visual.Ring.sortingLayerID=sortingLayer;visual.Ring.sortingOrder=250;block.Clear();block.SetColor("_Color",colour);visual.Ring.SetPropertyBlock(block);
   var text=visual.Text;text.gameObject.SetActive(true);text.text=Meanings[mark.Kind]+": "+(id<0?Rules.CleanText(name,64):plugin.DisplayName((ushort)id,name));text.fontSize=16*factor;text.color=new Color(1,1,1,alpha);
   text.outlineWidth=plugin.HighContrast.Value?.2f:0;text.outlineColor=Color.black;
   var size=text.GetPreferredValues(text.text);text.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,size.x+1),Mathf.Max(1,size.y+1));
   float fit=Mathf.Min(1,(viewport.width-16*factor)/Mathf.Max(1,size.x*10));
   float half=Mathf.Min(size.x*5*fit,viewport.width/2-8*factor);
   point.x=Mathf.Clamp(point.x,viewport.xMin+half+8*factor,viewport.xMax-half-8*factor);
   point.y=Mathf.Clamp(point.y-28*factor,viewport.yMin+14*factor,viewport.yMax-14*factor);
   text.transform.position=hud.ScreenToWorldPoint(new Vector3(point.x,point.y,depth));text.transform.rotation=hud.transform.rotation;
   text.transform.localScale=Vector3.one*(hud.orthographicSize*2/Screen.height*10*fit);
   var r=text.GetComponent<Renderer>();r.sortingLayerID=sortingLayer;r.sortingOrder=251;
  }
  if(local!=null&&local.Scene==scene&&local.Expires>now)Mark(-1,HealthClient.Api?.ClientManager.ModSettings.Username??"You",local,localColour);
  foreach(var peer in plugin.Peers()) {
   if(peer.Packet==null||peer.Packet.Scene!=scene||!Rules.IsFresh(true,peer.Age))continue;
   var mark=plugin.Pings.Active(peer.Player.Id,scene,now);if(mark!=null)Mark(peer.Player.Id,peer.Player.Username,mark,plugin.AccessibleColour(peer.Player.Id,new Color(peer.Packet.Red,peer.Packet.Green,peer.Packet.ColourBlue,1)));
  }
  foreach(var id in visuals.Keys.Where(id=>!keep.Contains(id)).ToArray())Remove(id);
 }
 void Hide(){foreach(var v in visuals.Values){v.Root.SetActive(false);v.Text.gameObject.SetActive(false);}}
 void Remove(int id){var v=visuals[id];Object.Destroy(v.Root);Object.Destroy(v.Text.gameObject);visuals.Remove(id);}
 public void Clear(){local=null;lastPing=double.NegativeInfinity;foreach(var id in visuals.Keys.ToArray())Remove(id);}
 public void Dispose(){Clear();if(mesh!=null)Object.Destroy(mesh);foreach(var shape in shapes.Values)Object.Destroy(shape);shapes.Clear();if(material!=null)Object.Destroy(material);}
}
