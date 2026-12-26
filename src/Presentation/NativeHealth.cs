using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Logging;
using TMProOld;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

// Construct only new visual tk2d sprites. Never Instantiate a native HUD GameObject:
// native FSMs, listeners, PlayerData readers, particles and audio are not copied.
internal sealed class NativeHealth : IDisposable {
 sealed class Row {
  public GameObject Group=null!;
  public readonly HudVisualOpacity Fade=new();
  public GameObject Root=null!;
  public readonly List<tk2dSprite> Sprites=new();
  public TextMeshPro Label=null!;
  public readonly List<TextMeshPro> LayoutTexts=new();
  public readonly List<Renderer> LayoutRenderers=new();
 }
 readonly Dictionary<ushort,Row> rows=new();
 readonly Dictionary<ushort,Row> overheads=new();
 readonly Dictionary<string,tk2dSpriteCollectionData> collections=new();
 readonly Dictionary<string,tk2dSpriteAnimation> libraries=new();
 readonly Dictionary<int,Material> materials=new();
 readonly NativeResource resource=new();
 readonly NativeCurrency currency=new();
 readonly MaterialPropertyBlock block=new();
 readonly ManualLogSource log;
 Transform? health,origin;
 tk2dBaseSprite? idle;
 float nextAssets;
 HealthPacket? lastPreview;
 public NativeHealth(ManualLogSource logger){log=logger;}
 internal Rect? DisplayBounds;
 internal string GeometryDiagnostic=>origin==null?"native origin missing":$"nativeScale={origin.lossyScale}, nativeRotation={origin.rotation.eulerAngles}";
 static string Role(Transform t,Transform root) {
  var path=t.name;
  while(t.parent!=null&&t.parent!=root){t=t.parent;path=t.name+"/"+path;}
  var slash=path.IndexOf('/');return slash<0?"Mask":path.Substring(slash+1);
 }
 bool Find() {
  var cams=GameCameras.instance;
  if(cams==null||cams.hudCanvasSlideOut==null||cams.hudCamera==null)return false;
  var h=cams.hudCanvasSlideOut.transform.Find("Health");
  if(h==null)return false;
  if(health!=h){health=h;origin=h.Find("Health 1");idle=origin?.Find("Idle")?.GetComponent<tk2dBaseSprite>();nextAssets=0;}
  if(origin==null||idle==null)return false;
  if(Time.realtimeSinceStartup>=nextAssets) {
   nextAssets=Time.realtimeSinceStartup+2;
   foreach(var s in health.GetComponentsInChildren<tk2dBaseSprite>(true)) {
    if(s.Collection!=null)collections[s.Collection.spriteCollectionName]=s.Collection;
    var anim=s.GetComponent<tk2dSpriteAnimator>();
    if(anim!=null&&anim.Library!=null)libraries[Role(s.transform,health)]=anim.Library;
   }
  }
  return true;
 }
 static bool ActiveBelow(Transform t,Transform root) {
  while(t!=root){if(!t.gameObject.activeSelf)return false;t=t.parent;if(t==null)return false;}
  return true;
 }
 public HealthPacket Capture() {
  var p=new HealthPacket();OwnerProbe.Capture(p);
  if(!Find()||HeroController.instance==null||GameManager.instance==null||PlayerData.instance==null)return p;
  if(GameManager.instance.GameState!=GlobalEnums.GameState.PLAYING&&GameManager.instance.GameState!=GlobalEnums.GameState.PAUSED)return p;
  var pd=PlayerData.instance;
  p.Current=pd.health;p.Maximum=pd.CurrentMaxHealth;p.Blue=pd.healthBlue;
  if(p.Maximum<=0||p.Current<0||p.Current>64||p.Maximum>64||p.Blue<0||p.Blue>64){p.Current=p.Maximum=p.Blue=0;return p;}
  var layers=new List<LayerState>();
  foreach(var s in health!.GetComponentsInChildren<tk2dBaseSprite>(true)) {
   var renderer=s.GetComponent<Renderer>();
   if(s.Collection==null||renderer==null||!renderer.enabled||!ActiveBelow(s.transform,health))continue;
   // Keep only the actual mask slots; exclude ambient low-health particles and recovery blobs.
   var slot=s.transform;while(slot.parent!=health&&slot.parent!=null)slot=slot.parent;
   if(!slot.name.StartsWith("Health ",StringComparison.Ordinal))continue;
   var def=s.GetCurrentSpriteDef();if(def==null)continue;
   var layer=NativeVisual.Capture(s.transform,renderer,origin!,Vector3.zero,0);if(layer==null)continue;
   var slotPosition=origin!.InverseTransformPoint(slot.position);layer.Values[14]=slotPosition.x;layer.Values[15]=slotPosition.y;layer.Values[16]=slotPosition.z;
   layer.Path=Role(s.transform,health);
   layers.Add(layer);
  }
  if(layers.Count>64)layers.Clear();
  p.Known=layers.Count>0;
  var silk=resource.Capture(origin!);
  if(layers.Count+silk.Length<=96)layers.AddRange(silk);
  p.Layers=layers.ToArray();
  if(!p.Valid()){p.Layers=p.Layers.Where(l=>l.Kind==0).ToArray();if(!p.Valid()){p.Known=false;p.Layers=Array.Empty<LayerState>();}}
  if(p.Known)lastPreview=p;
  return p;
 }
 Row CreateRow(ushort id) {
  var group=new GameObject("HC teammate display group "+id);group.layer=health!.gameObject.layer;
  if(Plugin.Instance!=null)group.transform.SetParent(Plugin.Instance.transform,false);
  var go=new GameObject("HC remote health "+id);go.layer=health!.gameObject.layer;
  go.transform.SetParent(group.transform,false);
  var label=new GameObject("Teammate name");label.layer=go.layer;label.transform.SetParent(group.transform,false);
  var text=label.AddComponent<TextMeshPro>();
  text.richText=false;text.alignment=TextAlignmentOptions.Right;text.fontSize=3;
  text.color=new Color(1,1,1,0.65f);text.outlineWidth=0.1f;
  var font=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f=>f.name=="TrajanPro-Bold SDF");
  if(font!=null)text.font=font;
  return new Row{Group=group,Root=go,Label=text};
 }
 static float F(float[] a,int i)=>a[i];
 Material MaterialFor(tk2dSprite sprite) {
  var original=sprite.GetCurrentSpriteDef().material;
  var id=original.GetInstanceID();
  if(materials.TryGetValue(id,out var material)&&material!=null)return material;
  material=new Material(original){name="HC health private "+original.name};
  if(material.HasProperty("_FlashAmount"))material.SetFloat("_FlashAmount",0);
  if(material.HasProperty("_Color"))material.SetColor("_Color",Color.white);
  materials[id]=material;return material;
 }
 public void Draw(Plugin plugin,bool enabled,bool preview=false) {
  DisplayBounds=null;foreach(var row in rows.Values)row.Fade.Restore();
  if(!enabled||!Find()||!preview&&(HeroController.instance==null||GameManager.instance==null||
     GameManager.instance.isPaused||!HudCanvas.IsVisible||!GameCameras.instance.IsHudVisible||GameManager.instance.GameState!=GlobalEnums.GameState.PLAYING)) {
   foreach(var row in rows.Values)row.Group.SetActive(false);resource.HideAll();currency.HideAll();return;
  }
  var peers=plugin.Peers().Select(p=>(Id:p.Player.Id,Name:p.Player.Username,p.Packet,p.Age,p.HealthAge,p.RosaryAge,p.ShardAge)).OrderBy(p=>p.Id).ToArray();
  if(preview){var sample=Capture();if(!sample.Known&&lastPreview!=null)sample=lastPreview;peers=new[]{(Id:(ushort)65000,Name:"Preview — native HUD",Packet:(HealthPacket?)sample,Age:0f,HealthAge:0f,RosaryAge:0f,ShardAge:0f)};}
  var keep=new HashSet<ushort>(peers.Select(p=>p.Id));
  plugin.Context.Retain(keep);resource.Retain(keep);
  currency.Retain(keep);
  foreach(var id in rows.Keys.Where(id=>!keep.Contains(id)).ToArray()){Destroy(rows[id]);rows.Remove(id);}
  int pages=Mathf.Max(1,(peers.Length+2)/3),page=(int)(Time.realtimeSinceStartup/8)%pages;
  var visible=peers.Skip(page*3).Take(3).ToArray();
  var visibleIds=new HashSet<ushort>(visible.Select(p=>p.Id));
  foreach(var entry in rows)if(!visibleIds.Contains(entry.Key)){entry.Value.Group.SetActive(false);resource.Hide(entry.Key);currency.Hide(entry.Key);}
  var camera=GameCameras.instance.hudCamera;
  var depth=camera.WorldToScreenPoint(origin!.position).z;
  if(depth<=0)return;
  var canonical=idle!.Collection.GetSpriteDefinition("idle_v020000")??idle.GetCurrentSpriteDef();
  if(canonical==null)return;
  // Canonical native geometry through the entire live hierarchy; never use texture dimensions
  // or an animated appear/break frame to infer native mask size.
  var nativeBounds=new Bounds(origin.position,Vector3.zero);
  var canonicalLocal=new Bounds(origin.InverseTransformPoint(idle.transform.TransformPoint(Vector3.Scale(canonical.positions[0],idle.scale))),Vector3.zero);
  foreach(var v in canonical.positions)nativeBounds.Encapsulate(idle.transform.TransformPoint(Vector3.Scale(v,idle.scale)));
  foreach(var v in canonical.positions)canonicalLocal.Encapsulate(origin.InverseTransformPoint(idle.transform.TransformPoint(Vector3.Scale(v,idle.scale))));
  var scale=Mathf.Clamp(plugin.HudScale.Value,0.65f,1.5f);
  if(float.IsNaN(scale)||float.IsInfinity(scale))scale=1;
  var displayScale=origin.lossyScale*scale;
  var nativeHeight=Mathf.Max(nativeBounds.size.y,0.1f)*scale;
  float rowOffset=0,stackPixels=0;
  foreach(var peer in visible) {
   if(!rows.TryGetValue(peer.Id,out var row))rows[peer.Id]=row=CreateRow(peer.Id);
   row.Group.SetActive(true);row.Group.transform.position=Vector3.zero;
   row.Root.SetActive(true);
   row.Label.gameObject.SetActive(true);
   row.Root.transform.rotation=origin.rotation;row.Root.transform.localScale=displayScale;
   row.Root.transform.position=Vector3.zero;
   var p=peer.Packet;
   bool fresh=p!=null&&Rules.IsFresh(true,peer.Age);
   bool known=fresh&&p!.Known&&(p.Status==OwnerStatus.Alive||p.Status==OwnerStatus.Paused);
   float step=known?p!.Layers.Where(l=>l.Kind==0).Select(l=>l.Values[14]).Where(x=>x>0.1f).DefaultIfEmpty(1.3174f).Min():1.3174f;
   float available=camera.orthographicSize*2*camera.aspect*0.43f/Mathf.Abs(displayScale.x);
   int columns=Mathf.Max(1,Mathf.FloorToInt(available/step));
   int lastColumn=0,lastLine=0;
   int used=0;
   if(known&&plugin.HealthEnabled.Value)foreach(var layer in p!.Layers.Where(l=>l.Kind==0)) {
    if(!collections.TryGetValue(layer.Collection,out var collection)||collection==null){known=false;break;}
    var spriteId=collection.GetSpriteIdByName(layer.Sprite,-1);
    var drawCollection=collection;
    if(spriteId<0){known=false;break;}
    // Advance native visual animation frames ourselves. No Animator is attached, so no
    // native frame events, audio, callbacks or local PlayerData can execute here.
    if(layer.Clip.Length>0&&libraries.TryGetValue(layer.Path,out var lib)&&lib!=null) {
     var clip=lib.GetClipByName(layer.Clip);
     if(clip!=null&&clip.frames.Length>0) {
      int frame=Rules.NativeFrame(layer,peer.Age,clip.frames.Length,(int)clip.wrapMode,clip.loopStart);
      var f=clip.frames[Mathf.Max(0,frame)];
      if(f.spriteCollection!=null){drawCollection=f.spriteCollection;spriteId=f.spriteId;}
     }
    }
    if(row.Sprites.Count<=used){
     var go=new GameObject("Mask visual "+used);go.layer=health!.gameObject.layer;go.transform.SetParent(row.Root.transform,false);
     row.Sprites.Add(go.AddComponent<tk2dSprite>());
    }
    var s=row.Sprites[used++];s.gameObject.SetActive(true);var a=layer.Values;
    int slotIndex=Mathf.Max(0,Mathf.RoundToInt(a[14]/step));
    int column=Rules.Column(slotIndex,columns),line=Rules.Line(slotIndex,columns);
    lastColumn=Mathf.Max(lastColumn,column);lastLine=Mathf.Max(lastLine,line);
    s.transform.localPosition=new Vector3(F(a,0)-a[14]+column*step,F(a,1)-line*canonicalLocal.size.y*1.5f,F(a,2));
    s.transform.localRotation=new Quaternion(F(a,3),F(a,4),F(a,5),F(a,6));
    s.transform.localScale=Vector3.one;
    NativeVisual.SetSprite(s,drawCollection,spriteId);s.scale=new Vector3(F(a,7),F(a,8),F(a,9));
    s.color=new Color(F(a,10),F(a,11),F(a,12),F(a,13));
    var r=s.GetComponent<Renderer>();r.sharedMaterial=MaterialFor(s);
    var nativeRenderer=idle.GetComponent<Renderer>();r.sortingLayerID=nativeRenderer.sortingLayerID;r.sortingOrder=layer.Sort;
    block.Clear();for(int i=0;i<NativeVisual.ShaderNames.Length;i++)if((layer.ShaderMask&(1<<i))!=0)block.SetFloat(NativeVisual.ShaderNames[i],layer.ShaderValues[i]);r.SetPropertyBlock(block);
   }
   if(!known)used=0;
   for(int i=used;i<row.Sprites.Count;i++)row.Sprites[i].gameObject.SetActive(false);
   var viewport=GameCameras.instance.mainCamera.pixelRect;
   var target=camera.ScreenToWorldPoint(new Vector3(viewport.xMax-viewport.width*plugin.MarginX.Value/100,viewport.yMax-viewport.height*plugin.MarginY.Value/100,depth));
   target.y-=rowOffset;
   var canonicalCorner=new Vector3(lastColumn*step+canonicalLocal.max.x,canonicalLocal.max.y,0);
   var shift=origin.rotation*Vector3.Scale(canonicalCorner,displayScale);
   row.Root.transform.position=new Vector3(target.x-shift.x,target.y-shift.y,origin.position.z);
   string status=fresh?Rules.StatusLabel(p!.Status):"Unavailable — no recent data";
   if(fresh&&p!.Status==OwnerStatus.Alive&&!known)status="Health visuals unavailable";
   row.Label.text=(preview?peer.Name:plugin.DisplayName(peer.Id,peer.Name))+(status.Length>0?" — "+status:"")+(pages>1?" ["+(page+1)+"/"+pages+"]":"");
   // Fixed screen-space label independent of overhead alpha and player tint.
   row.Label.transform.position=new Vector3(target.x,target.y+nativeHeight*0.6f,origin.position.z);
   row.Label.transform.SetParent(row.Group.transform,false);
   row.Label.transform.position=new Vector3(target.x,target.y+nativeHeight*0.6f,origin.position.z);
   row.Label.transform.rotation=camera.transform.rotation;
   row.Label.fontSize=16*(Screen.height/1080f)*scale;
   row.Label.transform.localScale=Vector3.one*(camera.orthographicSize*2/Screen.height*10);
   row.Label.rectTransform.sizeDelta=new Vector2(90,4);
   row.Label.rectTransform.pivot=new Vector2(1,0.5f);
   row.Label.color=plugin.WarnsLow(peer.Id)?new Color(1,0.72f,0.45f,0.85f):new Color(1,1,1,0.65f);
   if(plugin.HighContrast.Value){var colour=row.Label.color;colour.a=1;row.Label.color=colour;NativeVisual.Outline(row.Label,.2f,Color.black);}else NativeVisual.Outline(row.Label,.1f,Color.black);
   float extra=resource.Draw(peer.Id,p,peer.Age,row.Root.transform,new Vector3(target.x,target.y-nativeHeight*(1.5f+lastLine*1.5f),origin.position.z),nativeHeight,plugin.SilkEnabled.Value);
   extra+=currency.Draw(peer.Id,p,peer.Age,peer.RosaryAge,peer.ShardAge,new Vector3(target.x,target.y-nativeHeight*(1.5f+lastLine*1.5f)-extra,origin.position.z),scale,idle,plugin,row.Group.transform);
   if(plugin.HudCorner.Value!="Original"||plugin.Editor.Open) {
    row.LayoutTexts.Clear();row.Group.GetComponentsInChildren(false,row.LayoutTexts);
    row.LayoutRenderers.Clear();row.Group.GetComponentsInChildren(false,row.LayoutRenderers);
    foreach(var text in row.LayoutTexts)if(text.havePropertiesChanged)text.ForceMeshUpdate();
   }
   if(plugin.HudCorner.Value!="Original") {
    bool any=false;Bounds box=new();
    foreach(var renderer in row.LayoutRenderers)if(renderer.enabled&&renderer.gameObject.activeInHierarchy){if(any)box.Encapsulate(renderer.bounds);else{box=renderer.bounds;any=true;}}
    if(any) {
     var low=camera.WorldToScreenPoint(box.min);var high=camera.WorldToScreenPoint(box.max);
     float width=Mathf.Abs(high.x-low.x),height=Mathf.Abs(high.y-low.y);
     var at=plugin.HudCorner.Value=="Custom"?Rules.CustomHudPosition(viewport.width,viewport.height,width,height,plugin.CustomX.Value,plugin.CustomY.Value,stackPixels):Rules.PlaceHud(plugin.HudCorner.Value,viewport.width,viewport.height,width,height,viewport.width*plugin.MarginX.Value/100,viewport.height*plugin.MarginY.Value/100,stackPixels);
     row.Group.transform.position+=camera.ScreenToWorldPoint(new Vector3(viewport.x+at.X,viewport.y+at.Y,depth))-camera.ScreenToWorldPoint(new Vector3(Mathf.Min(low.x,high.x),Mathf.Min(low.y,high.y),depth));
     stackPixels+=height+24*(viewport.height/1080f)*scale*plugin.RowSpacing.Value;
    }
   }
   if(plugin.Editor.Open||plugin.HudCorner.Value=="Custom") {
   foreach(var renderer in row.LayoutRenderers)if(renderer.enabled&&renderer.gameObject.activeInHierarchy) {
    var low=camera.WorldToScreenPoint(renderer.bounds.min);var high=camera.WorldToScreenPoint(renderer.bounds.max);
    var rect=Rect.MinMaxRect(Mathf.Min(low.x,high.x),Mathf.Min(low.y,high.y),Mathf.Max(low.x,high.x),Mathf.Max(low.y,high.y));
    DisplayBounds=DisplayBounds.HasValue?Rect.MinMaxRect(Mathf.Min(DisplayBounds.Value.xMin,rect.xMin),Mathf.Min(DisplayBounds.Value.yMin,rect.yMin),Mathf.Max(DisplayBounds.Value.xMax,rect.xMax),Mathf.Max(DisplayBounds.Value.yMax,rect.yMax)):rect;
   }
   }
   if(!preview)row.Fade.Apply(row.Group,plugin.Context.Alpha(plugin,peer.Id,p,peer.Age,peer.HealthAge));
   rowOffset+=(nativeHeight*(2.8f+lastLine*1.5f)+extra)*plugin.RowSpacing.Value;
  }
  if(plugin.HudCorner.Value=="Custom"&&DisplayBounds is Rect display) {
   var viewport=GameCameras.instance.mainCamera.pixelRect;
   var correction=Rules.HudBlockCorrection(display.xMin-viewport.xMin,display.yMin-viewport.yMin,display.width,display.height,viewport.width,viewport.height);
   var shift=camera.ScreenToWorldPoint(new Vector3(correction.X,correction.Y,depth))-camera.ScreenToWorldPoint(new Vector3(0,0,depth));
   foreach(var id in visibleIds)if(rows.TryGetValue(id,out var row))row.Group.transform.position+=shift;
   DisplayBounds=new Rect(display.x+correction.X,display.y+correction.Y,display.width,display.height);
  }
 }
 static void Destroy(Row row){row.Fade.Restore();if(row.Group!=null)Object.Destroy(row.Group);}
 internal Rect? DrawOverhead(ushort id,HealthPacket packet,float age,Vector3 viewport,float scale) {
  if(!Find()||viewport.z<=0)return null;
  if(!overheads.TryGetValue(id,out var row))overheads[id]=row=CreateRow(id);
  row.Root.name="HC temporary overhead masks "+id;row.Label.gameObject.SetActive(false);row.Root.SetActive(true);
  var basis=origin!;var camera=GameCameras.instance.hudCamera;
  var depth=camera.WorldToScreenPoint(basis.position).z;
  row.Root.transform.rotation=basis.rotation;row.Root.transform.localScale=basis.lossyScale*Mathf.Clamp(scale,0.65f,1.5f)*0.75f;
  row.Root.transform.position=camera.ViewportToWorldPoint(new Vector3(viewport.x,viewport.y,depth));
  int used=0;bool any=false;Bounds bounds=new();
  float step=packet.Layers.Where(l=>l.Kind==0).Select(l=>l.Values[14]).Where(x=>x>0.1f).DefaultIfEmpty(1.3174f).Min();
  var canonical=idle!.Collection.GetSpriteDefinition("idle_v020000")??idle.GetCurrentSpriteDef();
  var nativeY=canonical.positions.Select(v=>basis.InverseTransformPoint(idle.transform.TransformPoint(Vector3.Scale(v,idle.scale))).y).ToArray();
  float lineHeight=(nativeY.Max()-nativeY.Min())*1.5f;
  if(lineHeight<=0.01f)lineHeight=1.5f;
  int columns=Mathf.Max(1,Mathf.Min(12,Mathf.FloorToInt(camera.orthographicSize*2*camera.aspect/(Mathf.Abs(row.Root.transform.lossyScale.x)*step)*0.8f)));
  foreach(var layer in packet.Layers.Where(l=>l.Kind==0)) {
   if(!collections.TryGetValue(layer.Collection,out var collection)||collection==null){row.Root.SetActive(false);return null;}
   int spriteId=collection.GetSpriteIdByName(layer.Sprite,-1);if(spriteId<0){row.Root.SetActive(false);return null;}
   if(layer.Clip.Length>0&&libraries.TryGetValue(layer.Path,out var lib)&&lib!=null) {
    var clip=lib.GetClipByName(layer.Clip);if(clip!=null&&clip.frames.Length>0) {
     var frame=clip.frames[Rules.NativeFrame(layer,age,clip.frames.Length,(int)clip.wrapMode,clip.loopStart)];
     if(frame.spriteCollection!=null){collection=frame.spriteCollection;spriteId=frame.spriteId;}
    }
   }
   if(row.Sprites.Count<=used){var go=new GameObject("Overhead mask visual");go.layer=health!.gameObject.layer;go.transform.SetParent(row.Root.transform,false);row.Sprites.Add(go.AddComponent<tk2dSprite>());}
   var s=row.Sprites[used++];s.gameObject.SetActive(true);var a=layer.Values;
   int slot=Mathf.Max(0,Mathf.RoundToInt(a[14]/step));
   NativeVisual.SetSprite(s,collection,spriteId);s.transform.localPosition=new Vector3(a[0]-a[14]+Rules.Column(slot,columns)*step,a[1]-Rules.Line(slot,columns)*lineHeight,a[2]);s.transform.localRotation=new Quaternion(a[3],a[4],a[5],a[6]);s.transform.localScale=Vector3.one;
   s.scale=new Vector3(a[7],a[8],a[9]);s.color=new Color(a[10],a[11],a[12],a[13]);
   var renderer=s.GetComponent<Renderer>();renderer.sharedMaterial=MaterialFor(s);renderer.sortingLayerID=idle!.GetComponent<Renderer>().sortingLayerID;renderer.sortingOrder=layer.Sort;
   block.Clear();for(int i=0;i<NativeVisual.ShaderNames.Length;i++)if((layer.ShaderMask&(1<<i))!=0)block.SetFloat(NativeVisual.ShaderNames[i],layer.ShaderValues[i]);renderer.SetPropertyBlock(block);

   if(any)bounds.Encapsulate(renderer.bounds);else{bounds=renderer.bounds;any=true;}
  }
  for(int i=used;i<row.Sprites.Count;i++)row.Sprites[i].gameObject.SetActive(false);
  if(!any){row.Root.SetActive(false);return null;}
  var at=row.Root.transform.position;row.Root.transform.position+=new Vector3(at.x-bounds.center.x,at.y-bounds.min.y,0);
  var delta=row.Root.transform.position-at;bounds.center+=delta;
  var low=camera.WorldToScreenPoint(bounds.min);var high=camera.WorldToScreenPoint(bounds.max);
  return Rect.MinMaxRect(Mathf.Min(low.x,high.x),Mathf.Min(low.y,high.y),Mathf.Max(low.x,high.x),Mathf.Max(low.y,high.y));
 }
 internal void RetainOverheads(HashSet<ushort> ids){foreach(var id in overheads.Keys.Where(id=>!ids.Contains(id)).ToArray()){Destroy(overheads[id]);overheads.Remove(id);}}
 public void Clear(){resource.Clear();currency.Clear();foreach(var row in rows.Values)Destroy(row);rows.Clear();foreach(var row in overheads.Values)Destroy(row);overheads.Clear();}
 public void Dispose(){Clear();resource.Dispose();currency.Dispose();foreach(var m in materials.Values)if(m!=null)Object.Destroy(m);materials.Clear();}
}
