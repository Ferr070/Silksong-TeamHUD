using System;
using System.Collections.Generic;
using System.Linq;
using TMProOld;
using UnityEngine;
namespace SilksongCoop.Presentation;

// Observer-local alpha on remote visuals only. Preserve native fades rather than
// multiplying the previous frame again; restore only alpha still owned by us.
internal sealed class RemoteOpacity : IDisposable {
 sealed class Entry {public Component Component=null!;public float Native,Applied;public bool Written;public string Property="";}
 readonly Dictionary<int,Entry> entries=new();
 readonly MaterialPropertyBlock block=new();
 readonly HashSet<int> seen=new();
 readonly List<int> removed=new();
 float nextScan;
 float Read(Entry e) {
  if(e.Component is tk2dBaseSprite tk)return tk.color.a;
  if(e.Component is SpriteRenderer sprite)return sprite.color.a;
  var renderer=(Renderer)e.Component;renderer.GetPropertyBlock(block);
  return block.HasColor(Shader.PropertyToID(e.Property))?block.GetColor(e.Property).a:renderer.sharedMaterial!=null&&renderer.sharedMaterial.HasProperty(e.Property)?renderer.sharedMaterial.GetColor(e.Property).a:e.Native;
 }
 void Write(Entry e,float alpha) {
  if(e.Component is tk2dBaseSprite tk){var colour=tk.color;colour.a=alpha;tk.color=colour;}
  else if(e.Component is SpriteRenderer sprite){var colour=sprite.color;colour.a=alpha;sprite.color=colour;}
  else{var renderer=(Renderer)e.Component;renderer.GetPropertyBlock(block);var colour=block.HasColor(Shader.PropertyToID(e.Property))?block.GetColor(e.Property):renderer.sharedMaterial.GetColor(e.Property);colour.a=alpha;block.SetColor(e.Property,colour);renderer.SetPropertyBlock(block);}
 }
 void Restore(Entry e){if(e.Component==null)return;if(e.Component is Renderer r&&r.sharedMaterial==null)return;if(e.Written&&Mathf.Approximately(Read(e),e.Applied))Write(e,e.Native);}
 internal void Update(Plugin plugin) {
  float opacity=plugin.PlayerOpacity.Value;if(opacity>=.999f){Clear();return;}
  if(Time.realtimeSinceStartup>=nextScan) {
  nextScan=Time.realtimeSinceStartup+.25f;seen.Clear();
  void Apply(Component component,string property="") {
   if(component==null||component.GetComponentInParent<TMP_Text>()!=null||HeroController.instance!=null&&component.transform.IsChildOf(HeroController.instance.transform))return;
   int id=component.GetInstanceID();seen.Add(id);
   if(!entries.TryGetValue(id,out var e)){e=new Entry{Component=component,Property=property};entries[id]=e;e.Native=Read(e);}
  }
  foreach(var peer in plugin.Peers()) {
   if(!peer.Player.IsInLocalScene)continue;
   var root=peer.Player.PlayerContainer??peer.Player.PlayerObject;if(root==null)continue;
   foreach(var tk in root.GetComponentsInChildren<tk2dBaseSprite>(true))if(tk.Collection!=null&&tk.GetCurrentSpriteDef()!=null)Apply(tk);
   foreach(var sprite in root.GetComponentsInChildren<SpriteRenderer>(true))Apply(sprite);
   foreach(var renderer in root.GetComponentsInChildren<Renderer>(true)) {
    if(renderer is SpriteRenderer||renderer.GetComponent<tk2dBaseSprite>()!=null||renderer.GetComponent<TMP_Text>()!=null||renderer.sharedMaterial==null)continue;
    string property=renderer.sharedMaterial.HasProperty("_Color")?"_Color":renderer.sharedMaterial.HasProperty("_TintColor")?"_TintColor":"";
    if(property.Length>0)Apply(renderer,property);
   }
  }
  removed.Clear();foreach(var entry in entries)if(!seen.Contains(entry.Key)||entry.Value.Component==null)removed.Add(entry.Key);
  foreach(var id in removed){Restore(entries[id]);entries.Remove(id);}
  }
  foreach(var e in entries.Values) {
   if(e.Component==null)continue;
   var current=Read(e);var alpha=Rules.RemoteAlpha(current,e.Applied,e.Native,opacity,e.Written);
   e.Native=alpha.Native;e.Applied=alpha.Applied;
   if(!Mathf.Approximately(current,e.Applied))Write(e,e.Applied);e.Written=true;
  }
 }
 internal void Clear(){foreach(var e in entries.Values)Restore(e);entries.Clear();nextScan=0;}
 public void Dispose()=>Clear();
}
