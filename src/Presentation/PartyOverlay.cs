using System;
using System.Collections.Generic;
using System.Linq;
using TMProOld;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

internal sealed class PartyOverlay : IDisposable {
 sealed class EdgeArrow {
  public GameObject Pointer=null!;
  public TextMeshPro Label=null!,Shadow=null!;
  public void Hide(){Pointer.SetActive(false);Label.gameObject.SetActive(false);Shadow.gameObject.SetActive(false);}
  public void Destroy(){Object.Destroy(Pointer);Object.Destroy(Label.gameObject);Object.Destroy(Shadow.gameObject);}
 }
 readonly Dictionary<ushort,EdgeArrow> arrows=new();
 TMP_FontAsset[] fonts=Array.Empty<TMP_FontAsset>();
 float nextFontScan;
 readonly Dictionary<ushort,Rect> overheadBounds=new();
 Mesh? mesh;Material? material;
 internal Rect? HealthBounds(ushort id)=>overheadBounds.TryGetValue(id,out var rect)?rect:null;
 internal static bool Visible=>GameManager.instance!=null&&HeroController.instance!=null&&GameCameras.instance!=null&&
  GameManager.instance.GameState==GlobalEnums.GameState.PLAYING&&!GameManager.instance.isPaused&&HudCanvas.IsVisible&&GameCameras.instance.IsHudVisible;
 EdgeArrow Arrow(ushort id,Plugin plugin,int layer) {
  if(arrows.TryGetValue(id,out var existing))return existing;
  if(mesh==null) {
   mesh=new Mesh{name="HC teammate arrow geometry"};mesh.vertices=new[]{new Vector3(0,0.6f,0),new Vector3(-0.4f,-0.4f,0),new Vector3(0.4f,-0.4f,0)};
   mesh.uv=new[]{new Vector2(0.5f,1),Vector2.zero,Vector2.right};mesh.triangles=new[]{0,1,2};mesh.RecalculateBounds();
   var shader=Shader.Find("Sprites/Default");if(shader==null)throw new InvalidOperationException("Native sprite shader unavailable");
   material=new Material(shader){name="HC teammate arrows",mainTexture=Texture2D.whiteTexture};
  }
  var go=new GameObject("HC teammate edge arrow "+id);go.layer=layer;go.transform.SetParent(plugin.transform,false);
  go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
  TextMeshPro NewLabel(string name) {
   var label=new GameObject(name);label.layer=layer;label.transform.SetParent(plugin.transform,false);
   var text=label.AddComponent<TextMeshPro>();text.richText=false;text.alignment=TextAlignmentOptions.Center;
   text.enableWordWrapping=false;text.rectTransform.sizeDelta=new Vector2(90,6);return text;
  }
  var arrow=new EdgeArrow{Pointer=go,Label=NewLabel("HC edge teammate name"),Shadow=NewLabel("HC edge teammate name shadow")};
  arrows[id]=arrow;return arrow;
 }
 void DrawLabel(EdgeArrow arrow,string name,bool down,Vector2 point,Vector2 direction,Rect viewport,float scale,Camera camera,float depth,int layer,int sortingLayer,Plugin plugin) {
  // Reference PartnerHud: Perpetua body font, 24pt, opaque white (pink for rescue),
  // 2px black shadow and 44px inward offset. Arrow rotation never rotates its text.
  string clean=Rules.CleanText(name,64);if(string.IsNullOrWhiteSpace(clean))clean="?";
  string caption=down?"† "+clean:clean;
  if(Time.realtimeSinceStartup>=nextFontScan){nextFontScan=Time.realtimeSinceStartup+1;fonts=Resources.FindObjectsOfTypeAll<TMP_FontAsset>();}
  bool Covers(TMP_FontAsset font)=>caption.All(c=>char.IsWhiteSpace(c)||font.HasCharacter(c));
  var font=fonts.FirstOrDefault(f=>f!=null&&f.name.Equals("Perpetua-SDF",StringComparison.OrdinalIgnoreCase)&&Covers(f))??
   fonts.FirstOrDefault(f=>f!=null&&f.name.IndexOf("Perpetua",StringComparison.OrdinalIgnoreCase)>=0&&Covers(f))??
   fonts.FirstOrDefault(f=>f!=null&&Covers(f));
  var text=arrow.Label;text.gameObject.SetActive(true);text.gameObject.layer=layer;
  if(font!=null)text.font=font;
  float labelScale=scale*plugin.ArrowNameSize.Value,alpha=plugin.ArrowNameOpacity.Value;
  if(plugin.HighContrast.Value)alpha=Mathf.Max(alpha,.9f);
  text.fontSize=24*labelScale;text.text=caption;text.color=down?new Color(1,0.85f,0.85f,alpha):new Color(1,1,1,alpha);
  text.outlineWidth=plugin.HighContrast.Value?.2f:0;text.outlineColor=Color.black;
  float units=camera.orthographicSize*2/Screen.height*10;
  var preferred=text.GetPreferredValues(caption);
  // This screen-space TMP transform maps one mesh unit to ten screen pixels.
  float halfWidth=Mathf.Min(preferred.x*5,Mathf.Max(0,viewport.width/2-8*scale));
  float halfHeight=18*labelScale;
  var at=point-direction.normalized*(44*scale);
  at.x=Mathf.Clamp(at.x,viewport.xMin+8*scale+halfWidth,viewport.xMax-8*scale-halfWidth);
  at.y=Mathf.Clamp(at.y,viewport.yMin+8*scale+halfHeight,viewport.yMax-8*scale-halfHeight);
  text.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,preferred.x+1),Mathf.Max(1,preferred.y+1));
  // Exceptionally long names shrink only enough to fit the viewport.
  float fit=Mathf.Min(1,Mathf.Max(1,viewport.width-16*scale)/Mathf.Max(1,preferred.x*10));
  text.transform.position=camera.ScreenToWorldPoint(new Vector3(at.x,at.y,depth));
  text.transform.rotation=camera.transform.rotation;text.transform.localScale=Vector3.one*(units*fit);
  var renderer=text.GetComponent<Renderer>();renderer.sortingLayerID=sortingLayer;renderer.sortingOrder=202;
  var shadow=arrow.Shadow;shadow.gameObject.SetActive(true);shadow.gameObject.layer=layer;
  shadow.font=text.font;shadow.fontSize=text.fontSize;shadow.text=caption;shadow.color=new Color(0,0,0,0.5f*alpha);
  shadow.rectTransform.sizeDelta=text.rectTransform.sizeDelta;
  shadow.transform.position=camera.ScreenToWorldPoint(new Vector3(at.x+2*labelScale,at.y-2*labelScale,depth));
  shadow.transform.rotation=text.transform.rotation;shadow.transform.localScale=text.transform.localScale;
  var sr=shadow.GetComponent<Renderer>();sr.sortingLayerID=sortingLayer;sr.sortingOrder=201;
 }
 readonly MaterialPropertyBlock block=new();
 internal void DrawPreview(Plugin plugin) {
  var cameras=GameCameras.instance;var native=cameras?.hudCanvasSlideOut;
  if(cameras==null||native==null||cameras.hudCamera==null||cameras.mainCamera==null)return;
  var camera=cameras.hudCamera;var viewport=cameras.mainCamera.pixelRect;float scale=viewport.height/1080f*plugin.HudScale.Value;
  var arrow=Arrow(65000,plugin,native.gameObject.layer);arrow.Pointer.SetActive(true);
  float depth=camera.WorldToScreenPoint(native.transform.position).z;var point=new Vector2(viewport.xMax-56*scale,viewport.center.y);
  arrow.Pointer.transform.position=camera.ScreenToWorldPoint(new Vector3(point.x,point.y,depth));arrow.Pointer.transform.rotation=Quaternion.Euler(0,0,-90);
  arrow.Pointer.transform.localScale=Vector3.one*(camera.orthographicSize*2/Screen.height*22*plugin.HudScale.Value);
  var renderer=arrow.Pointer.GetComponent<MeshRenderer>();renderer.sortingLayerID=native.GetComponentInChildren<Renderer>(true)?.sortingLayerID??0;renderer.sortingOrder=100;
  DrawLabel(arrow,"Preview teammate",false,point,Vector2.right,viewport,scale,camera,depth,native.gameObject.layer,renderer.sortingLayerID,plugin);
  var sample=Arrow(64999,plugin,native.gameObject.layer);sample.Pointer.SetActive(false);
  var name=sample.Label;name.gameObject.SetActive(true);sample.Shadow.gameObject.SetActive(true);
  var original=HeroController.instance!=null?HeroController.instance.GetComponentsInChildren<TextMeshPro>(true).FirstOrDefault(t=>t.name=="Username")?.font:null;
  var chosen=fonts.FirstOrDefault(f=>f!=null&&f.name==plugin.NameFont.Value)??original??name.font;
  name.font=chosen;name.fontSize=30*plugin.NameSize.Value*scale;name.text="Overhead name preview";
  float alpha=plugin.HighContrast.Value?Mathf.Max(.85f,plugin.NameOpacity.Value):plugin.NameOpacity.Value;
  name.color=new Color(1,1,1,alpha);name.outlineWidth=plugin.HighContrast.Value?.2f:.1f;name.outlineColor=Color.black;
  name.rectTransform.sizeDelta=new Vector2(90,6);name.transform.rotation=camera.transform.rotation;name.transform.localScale=Vector3.one*(camera.orthographicSize*2/Screen.height*10);
  var namePoint=new Vector3(viewport.xMax-230*scale,viewport.center.y-130*scale,depth);name.transform.position=camera.ScreenToWorldPoint(namePoint);
  var nr=name.GetComponent<Renderer>();nr.sortingLayerID=renderer.sortingLayerID;nr.sortingOrder=202;
  var shadow=sample.Shadow;shadow.font=name.font;shadow.fontSize=name.fontSize;shadow.text=name.text;shadow.color=new Color(0,0,0,alpha*.5f);
  shadow.transform.rotation=name.transform.rotation;shadow.transform.localScale=name.transform.localScale;shadow.transform.position=camera.ScreenToWorldPoint(namePoint+new Vector3(scale,-scale,0));
  var sr=shadow.GetComponent<Renderer>();sr.sortingLayerID=renderer.sortingLayerID;sr.sortingOrder=201;
 }
 public void Draw(Plugin plugin,NativeHealth health) {
  overheadBounds.Clear();var overheadKeep=new HashSet<ushort>();var arrowKeep=new HashSet<ushort>();
  if(!Visible){foreach(var a in arrows.Values)a.Hide();health.RetainOverheads(overheadKeep);return;}
  var gameCamera=GameCameras.instance.mainCamera;var hudCamera=GameCameras.instance.hudCamera;
  var native=GameCameras.instance.hudCanvasSlideOut.transform.Find("Health");
  if(native==null||gameCamera==null||hudCamera==null){foreach(var a in arrows.Values)a.Hide();health.RetainOverheads(overheadKeep);return;}
  float depth=hudCamera.WorldToScreenPoint(native.position).z;
  string scene=SceneManager.GetActiveScene().name;
  foreach(var peer in plugin.Peers()) {
   var p=peer.Packet;if(p==null||!Rules.IsFresh(true,peer.Age)||!p.PositionKnown||p.Scene!=scene)continue;
   bool down=p.Status==OwnerStatus.Downed;
   if(p.Status!=OwnerStatus.Alive&&p.Status!=OwnerStatus.Paused&&!down)continue;
   var actor=peer.Player.PlayerObject;
   Vector3 position=!down&&peer.Player.IsInLocalScene&&actor!=null&&actor.activeInHierarchy?actor.transform.position:new Vector3(p.X,p.Y,0);
   var view=gameCamera.WorldToViewportPoint(position);
   bool inside=view.z>0&&view.x>=0&&view.x<=1&&view.y>=0&&view.y<=1;
   if(plugin.EdgeArrows.Value&&!inside) {
    var arrow=Arrow(peer.Player.Id,plugin,native.gameObject.layer);var go=arrow.Pointer;go.SetActive(true);arrowKeep.Add(peer.Player.Id);
    var direction=new Vector2(view.x-0.5f,view.y-0.5f);if(view.z<0)direction=-direction;
    var viewportRect=gameCamera.pixelRect;
    float scale=viewportRect.height/1080f*plugin.HudScale.Value;
    var point=Rules.EdgePoint(direction.x,direction.y,viewportRect.width,viewportRect.height,56*scale);
    go.transform.position=hudCamera.ScreenToWorldPoint(new Vector3(point.X+viewportRect.x,point.Y+viewportRect.y,depth));
    go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg-90);
    go.transform.localScale=Vector3.one*(hudCamera.orthographicSize*2/Screen.height*22*plugin.HudScale.Value);
    var r=go.GetComponent<MeshRenderer>();var nativeRenderer=native.GetComponentInChildren<Renderer>(true);if(nativeRenderer!=null)r.sortingLayerID=nativeRenderer.sortingLayerID;
    r.sortingOrder=100;block.Clear();block.SetColor("_Color",down?new Color(1,0.75f,0.3f,0.9f):plugin.AccessibleColour(peer.Player.Id,new Color(p.Red,p.Green,p.ColourBlue,0.8f)));r.SetPropertyBlock(block);
    DrawLabel(arrow,plugin.DisplayName(peer.Player.Id,peer.Player.Username),down,new Vector2(point.X+viewportRect.x,point.Y+viewportRect.y),direction,viewportRect,scale,hudCamera,depth,go.layer,r.sortingLayerID,plugin);
   }
   if(plugin.HealthEnabled.Value&&plugin.OverheadHealth.Value&&inside&&!down&&p.Known&&peer.HealthAge<3&&peer.Player.IsInLocalScene&&actor!=null&&actor.activeInHierarchy) {
    var screen=gameCamera.WorldToScreenPoint(position+Vector3.up*2.1f);
    var at=hudCamera.ScreenToViewportPoint(screen);at.z=screen.z;
    var bounds=health.DrawOverhead(peer.Player.Id,p,peer.Age,at,plugin.HudScale.Value);
    if(bounds.HasValue){overheadKeep.Add(peer.Player.Id);overheadBounds[peer.Player.Id]=bounds.Value;}
   }
  }
  foreach(var id in arrows.Keys.Where(id=>!arrowKeep.Contains(id)).ToArray()){arrows[id].Destroy();arrows.Remove(id);}
  health.RetainOverheads(overheadKeep);
 }
 public void Clear(){overheadBounds.Clear();foreach(var a in arrows.Values)a.Destroy();arrows.Clear();}
 public void Dispose(){Clear();if(mesh!=null)Object.Destroy(mesh);if(material!=null)Object.Destroy(material);}
}
