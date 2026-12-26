using System;
using System.Collections.Generic;
using System.Linq;
using TMProOld;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

// Visual-only replicas of the owner's live Thread/Spool tree, including native
// shader arc/fill parameters. SilkSpool/SilkChunk/FSMs/audio are never instantiated.
internal sealed class NativeResource : IDisposable {
 sealed class Row {
  public GameObject Root=null!;
  public TextMeshPro Label=null!;
  public readonly List<tk2dSprite> Tk=new();
  public readonly List<SpriteRenderer> Sprites=new();
 }
 readonly Dictionary<ushort,Row> rows=new();
 readonly Dictionary<string,tk2dSpriteCollectionData> collections=new();
 readonly Dictionary<string,tk2dSpriteAnimation> libraries=new();
 readonly Dictionary<string,(Sprite Sprite,Material Material)> sprites=new();
 readonly Dictionary<int,Material> materials=new();
 readonly MaterialPropertyBlock block=new();
 Transform? thread;
 float nextAssets;
 int sortingLayer;
 string Key(string texture,string name)=>texture+"\n"+name;
 bool Find() {
  var canvas=GameCameras.instance?.hudCanvasSlideOut;if(canvas==null)return false;
  var found=canvas.transform.Find("Thread");if(found==null)return false;
  if(thread!=found){thread=found;nextAssets=0;collections.Clear();libraries.Clear();sprites.Clear();}
  if(Time.realtimeSinceStartup<nextAssets)return true;nextAssets=Time.realtimeSinceStartup+2;
  sortingLayer=canvas.GetComponentInChildren<Renderer>(true)?.sortingLayerID??0;
  foreach(var s in thread.GetComponentsInChildren<tk2dBaseSprite>(true)) {
   if(s.Collection!=null)collections[s.Collection.spriteCollectionName]=s.Collection;
   var a=s.GetComponent<tk2dSpriteAnimator>();if(a!=null&&a.Library!=null)libraries[NativeVisual.Path(s.transform,thread)]=a.Library;
  }
  foreach(var s in thread.GetComponentsInChildren<SpriteRenderer>(true))if(s.sprite!=null&&s.sharedMaterial!=null)
   sprites[Key(s.sprite.texture.name,s.sprite.name)]=(s.sprite,s.sharedMaterial);
  return true;
 }
 public LayerState[] Capture(Transform basis) {
  if(!Find())return Array.Empty<LayerState>();
  var anchor=basis.InverseTransformPoint(thread!.position);var result=new List<LayerState>();
  foreach(var s in thread.GetComponentsInChildren<tk2dBaseSprite>(true)) {
   var r=s.GetComponent<Renderer>();if(r==null||!r.enabled||!NativeVisual.Active(s.transform,thread))continue;
   var layer=NativeVisual.Capture(s.transform,r,basis,anchor,1);if(layer==null)continue;
   layer.Path=NativeVisual.Path(s.transform,thread);result.Add(layer);
   layer.Values[14]=anchor.x;layer.Values[15]=anchor.y;layer.Values[16]=anchor.z;
  }
  foreach(var s in thread.GetComponentsInChildren<SpriteRenderer>(true)) {
   if(!s.enabled||!NativeVisual.Active(s.transform,thread)||s.sprite==null)continue;
   var layer=NativeVisual.Capture(s.transform,s,basis,anchor,2);if(layer==null)continue;
   layer.Path=NativeVisual.Path(s.transform,thread);result.Add(layer);
   layer.Values[14]=anchor.x;layer.Values[15]=anchor.y;layer.Values[16]=anchor.z;
  }
  return result.Count<=64?result.ToArray():Array.Empty<LayerState>();
 }
 Material Private(Material original) {
  int id=original.GetInstanceID();if(materials.TryGetValue(id,out var m)&&m!=null)return m;
  m=new Material(original){name="HC resource private "+original.name};materials[id]=m;return m;
 }
 Row Create(ushort id,Transform parent,int layer) {
  var root=new GameObject("HC remote Silk "+id);root.layer=layer;root.transform.SetParent(parent,false);
  var go=new GameObject("Silk status");go.layer=layer;go.transform.SetParent(root.transform,false);
  var label=go.AddComponent<TextMeshPro>();label.richText=false;label.fontSize=3;label.alignment=TextAlignmentOptions.Right;
  label.color=new Color(1,1,1,0.7f);label.transform.localScale=Vector3.one*0.25f;
  label.rectTransform.pivot=new Vector2(1,0.5f);
  var font=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f=>f.name=="TrajanPro-Bold SDF");if(font!=null)label.font=font;
  return new Row{Root=root,Label=label};
 }
 public float Draw(ushort id,HealthPacket? p,float age,Transform parent,Vector3 target,float nativeHeight,bool enabled) {
  if(!enabled||!Find()) {Hide(id);return 0;}
  if(!rows.TryGetValue(id,out var row)||row.Root==null)rows[id]=row=Create(id,parent,parent.gameObject.layer);
  row.Root.SetActive(true);row.Label.gameObject.SetActive(true);row.Root.transform.localPosition=Vector3.zero;
  bool fresh=p!=null&&Rules.IsFresh(true,age);bool known=fresh&&p!.SilkKnown;
  // Older 2.3 snapshots did not carry the Thread-to-health origin offset.
  // Their cosmetic layout can use the equivalent native HUD anchor locally.
  var nativeOrigin=GameCameras.instance.hudCanvasSlideOut.transform.Find("Health/Health 1");
  var legacyAnchor=nativeOrigin!=null?nativeOrigin.InverseTransformPoint(thread!.position):Vector3.zero;
  int tk=0,sp=0;bool any=false;Bounds bounds=new();bool visual=known;
  if(known)foreach(var layer in p!.Layers.Where(l=>l.Kind!=0)) {
   Renderer renderer;Transform transform;var a=layer.Values;
   if(layer.Kind==1) {
    if(!collections.TryGetValue(layer.Collection,out var collection)||collection==null){visual=false;break;}
    int spriteId=collection.GetSpriteIdByName(layer.Sprite,-1);if(spriteId<0){visual=false;break;}
    if(layer.Clip.Length>0&&libraries.TryGetValue(layer.Path,out var lib)&&lib!=null) {
     var clip=lib.GetClipByName(layer.Clip);
     if(clip!=null&&clip.frames.Length>0) {
      int index=Rules.NativeFrame(layer,age,clip.frames.Length,(int)clip.wrapMode,clip.loopStart);
      var frame=clip.frames[index];if(frame.spriteCollection!=null){collection=frame.spriteCollection;spriteId=frame.spriteId;}
     }
    }
    if(row.Tk.Count<=tk){var go=new GameObject("Silk visual");go.layer=parent.gameObject.layer;go.transform.SetParent(row.Root.transform,false);row.Tk.Add(go.AddComponent<tk2dSprite>());}
    var s=row.Tk[tk++];s.gameObject.SetActive(true);NativeVisual.SetSprite(s,collection,spriteId);s.scale=new Vector3(a[7],a[8],a[9]);s.color=new Color(a[10],a[11],a[12],a[13]);
    renderer=s.GetComponent<Renderer>();renderer.sharedMaterial=Private(s.GetCurrentSpriteDef().material);transform=s.transform;

   } else {
    if(!sprites.TryGetValue(Key(layer.Collection,layer.Sprite),out var asset)||asset.Sprite==null){visual=false;break;}
    if(row.Sprites.Count<=sp){var go=new GameObject("Silk sprite visual");go.layer=parent.gameObject.layer;go.transform.SetParent(row.Root.transform,false);row.Sprites.Add(go.AddComponent<SpriteRenderer>());}
    var s=row.Sprites[sp++];s.gameObject.SetActive(true);s.sprite=asset.Sprite;s.sharedMaterial=Private(asset.Material);
    s.color=new Color(a[10],a[11],a[12],a[13]);s.maskInteraction=SpriteMaskInteraction.None;transform=s.transform;renderer=s;
   }
   var at=Rules.ResourcePosition(a,legacyAnchor.x,legacyAnchor.y,legacyAnchor.z);
   transform.localPosition=new Vector3(at.X,at.Y,at.Z);transform.localRotation=new Quaternion(a[3],a[4],a[5],a[6]);
   transform.localScale=layer.Kind==2?new Vector3(a[7],a[8],a[9]):Vector3.one;
   renderer.sortingLayerID=sortingLayer;
   renderer.sortingOrder=layer.Sort;block.Clear();for(int i=0;i<NativeVisual.ShaderNames.Length;i++)if((layer.ShaderMask&(1<<i))!=0)block.SetFloat(NativeVisual.ShaderNames[i],layer.ShaderValues[i]);renderer.SetPropertyBlock(block);
   if(any)bounds.Encapsulate(renderer.bounds);else {bounds=renderer.bounds;any=true;}
  }
  if(!visual){tk=sp=0;any=false;}
  for(int i=tk;i<row.Tk.Count;i++)row.Tk[i].gameObject.SetActive(false);
  for(int i=sp;i<row.Sprites.Count;i++)row.Sprites[i].gameObject.SetActive(false);
  // Keep the owner's native relation to Health 1, including depth/sort order:
  // spool/needle behind the masks, lower Silk bar beneath them. Do not repack.
  // The native meter already communicates Silk. Keep text only as a fallback
  // when its artwork is unavailable, and reclaim the numeric caption's spacing.
  row.Label.gameObject.SetActive(!any);
  row.Label.text=known?"Silk "+p!.Silk+"/"+p.SilkMaximum+(any?"":" — visuals unavailable"):"Silk unavailable";
  var camera=GameCameras.instance.hudCamera;
  row.Label.transform.SetParent(parent.parent,false);
  row.Label.transform.position=new Vector3(target.x,target.y-(any?bounds.size.y:0)-nativeHeight*0.55f,target.z);
  row.Label.transform.rotation=camera.transform.rotation;row.Label.fontSize=14*(Screen.height/1080f);
  row.Label.transform.localScale=Vector3.one*(camera.orthographicSize*2/Screen.height*10);row.Label.rectTransform.sizeDelta=new Vector2(90,4);
  return any?Mathf.Max(0,target.y-bounds.min.y)+nativeHeight*0.55f:nativeHeight*1.2f;
 }
 public void Hide(ushort id){if(rows.TryGetValue(id,out var row)){if(row.Root!=null)row.Root.SetActive(false);if(row.Label!=null)row.Label.gameObject.SetActive(false);}}
 public void Retain(HashSet<ushort> ids){foreach(var id in rows.Keys.Where(id=>!ids.Contains(id)).ToArray()){if(rows[id].Label!=null)Object.Destroy(rows[id].Label.gameObject);Object.Destroy(rows[id].Root);rows.Remove(id);}}
 public void HideAll(){foreach(var id in rows.Keys)Hide(id);}
 public void Clear(){foreach(var row in rows.Values){if(row.Label!=null)Object.Destroy(row.Label.gameObject);if(row.Root!=null)Object.Destroy(row.Root);}rows.Clear();}
 public void Dispose(){Clear();foreach(var m in materials.Values)if(m!=null)Object.Destroy(m);materials.Clear();}
}
