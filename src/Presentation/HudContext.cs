using System;
using System.Collections.Generic;
using TMProOld;
using UnityEngine;

namespace SilksongCoop.Presentation;

// Only corner panels fade. Rescue arrows, world names and ping markers remain legible.
internal sealed class HudContext {
 readonly Dictionary<ushort,float> opacity=new();
 float activity=float.NegativeInfinity;
 bool ownUrgent;
 int ownHealth=-1,ownBlue=-1;OwnerStatus ownStatus;
 internal void Activity()=>activity=Time.realtimeSinceStartup;
 internal void ObserveOwn(HealthPacket own) {
  if(ownHealth>=0&&(own.Current!=ownHealth||own.Blue!=ownBlue||own.Status!=ownStatus))Activity();
  ownHealth=own.Current;ownBlue=own.Blue;ownStatus=own.Status;
  ownUrgent=own.Status==OwnerStatus.Downed||own.Status==OwnerStatus.Dead||own.Known&&Rules.LowHealth(own.Current,own.Maximum,own.Blue);
 }
 internal void Tick(Plugin plugin) {
  foreach(var peer in plugin.Peers())if(peer.Packet!=null&&plugin.Pings.Active(peer.Player.Id,peer.Packet.Scene,Time.realtimeSinceStartup)!=null)Activity();
 }
 internal float Alpha(Plugin plugin,ushort id,HealthPacket? p,float age,float healthAge) {
  bool urgent=ownUrgent||p==null||!p.Known||!Rules.IsFresh(true,age)||p.Status!=OwnerStatus.Alive||Rules.LowHealth(p.Current,p.Maximum,p.Blue);
  float eventAge=Mathf.Min(healthAge,Time.realtimeSinceStartup-activity);
  float target=Rules.ContextOpacity(plugin.ContextualHud.Value,urgent,eventAge,plugin.ContextHold.Value,plugin.IdleOpacity.Value);
  float current=opacity.TryGetValue(id,out var old)?old:1;
  current=target>=current?target:Mathf.MoveTowards(current,target,Time.unscaledDeltaTime*2);
  opacity[id]=current;return current;
 }
 internal void Retain(HashSet<ushort> ids){foreach(var id in new List<ushort>(opacity.Keys))if(!ids.Contains(id))opacity.Remove(id);}
 internal void Clear(){opacity.Clear();activity=float.NegativeInfinity;ownHealth=ownBlue=-1;ownUrgent=false;}
}

// Restore before drawing the next frame so fallback text and cached native sprites
// never accumulate opacity. These components belong exclusively to our own HUD.
internal sealed class HudVisualOpacity {
 readonly Dictionary<Component,float> originals=new();
 internal void Restore(){foreach(var entry in originals)if(entry.Key!=null)Set(entry.Key,entry.Value);originals.Clear();}
 internal void Apply(GameObject group,float factor) {
  if(factor>=1)return;
  foreach(var sprite in group.GetComponentsInChildren<tk2dBaseSprite>())Fade(sprite,sprite.color.a,factor);
  foreach(var sprite in group.GetComponentsInChildren<SpriteRenderer>())Fade(sprite,sprite.color.a,factor);
  foreach(var text in group.GetComponentsInChildren<TextMeshPro>())Fade(text,text.color.a,factor);
 }
 void Fade(Component component,float alpha,float factor){originals[component]=alpha;Set(component,alpha*factor);}
 static void Set(Component component,float alpha) {
  if(component is tk2dBaseSprite tk){var c=tk.color;c.a=alpha;tk.color=c;}
  else if(component is SpriteRenderer sprite){var c=sprite.color;c.a=alpha;sprite.color=c;}
  else if(component is TextMeshPro text){var c=text.color;c.a=alpha;text.color=c;}
 }
}
