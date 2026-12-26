using System;
using System.Collections.Generic;
using UnityEngine;
namespace SilksongCoop.Presentation;
internal sealed class ExtraSettings {
 float next;
 readonly Dictionary<AudioSource,bool> muted=new();
 internal void Restore(){foreach(var pair in muted)if(pair.Key!=null)pair.Key.mute=pair.Value;muted.Clear();}
 internal void Tick(Plugin p) {
  var options=typeof(SSMP.Api.Client.IClientApi).Assembly.GetType("SSMP.Ui.HCHealthOptions");
  options?.GetField("Mode")?.SetValue(null,p.BarMode.Value);
  options?.GetField("Opacity")?.SetValue(null,p.BarOpacity.Value);
  options?.GetField("DamageTrail")?.SetValue(null,p.BarTrail.Value);
  options?.GetField("BossNumbers")?.SetValue(null,p.BarNumbers.Value);
  if(Time.unscaledTime<next)return;next=Time.unscaledTime+.15f;
  if(p.BudSound.Value){Restore();return;}
  foreach(var source in Resources.FindObjectsOfTypeAll<AudioSource>()) {
   if(source==null||!source.gameObject.scene.IsValid())continue;
   bool bud=false;
   for(var t=source.transform;t!=null;t=t.parent)if(t.name.IndexOf("Twisted Bud",StringComparison.OrdinalIgnoreCase)>=0||t.name.IndexOf("Cursed Flower",StringComparison.OrdinalIgnoreCase)>=0)bud=true;
   if(source.clip!=null&&source.clip.name.StartsWith("greyroot_bud_scene_or_menu_",StringComparison.Ordinal))bud=true;
   if(!bud)continue;
   if(!muted.ContainsKey(source))muted[source]=source.mute;
   source.mute=true;
  }
 }
}
