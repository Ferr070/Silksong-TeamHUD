using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace SilksongCoop.Presentation;

// Only cosmetic SSMP hooks. No transport, damage, world or save methods are patched.
internal sealed class NetworkDisplay : IDisposable {
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 readonly Harmony harmony=new("local.hc.presentation.display");
 readonly Type ui=typeof(SSMP.Api.Client.ClientAddon).Assembly.GetType("SSMP.Ui.UiManager",true)!;
 readonly FieldInfo pingField;
 readonly MethodInfo setPing;
 object? lastPing;
 bool? lastEnabled;
 public NetworkDisplay() {
  var source=typeof(SSMP.Api.Client.ClientAddon).Assembly;
  pingField=ui.GetField("_pingInterface",Flags)!;
  var ping=source.GetType("SSMP.Ui.PingInterface",true)!;
  setPing=ping.GetMethod("SetEnabled",Flags)!;
  harmony.Patch(setPing,prefix:new HarmonyMethod(typeof(NetworkDisplay),nameof(PingGate)));
  foreach(var target in new[]{("FightOutline","RegisterHooks"),("FightOutline","NoteCreatureHit"),("OwnFigureOutline","Attach"),("OwnMapIconOutline","Attach")}) {
   var method=source.GetType("SSMP.Game.Client."+target.Item1,true)!.GetMethod(target.Item2,Flags)!;
   harmony.Patch(method,prefix:new HarmonyMethod(typeof(NetworkDisplay),nameof(SkipOutline)));
  }
  harmony.Patch(source.GetType("SSMP.Ui.Component.SettingsPanel",true)!.GetMethod("Refresh",Flags)!,postfix:new HarmonyMethod(typeof(NetworkDisplay),nameof(HideOutlineControls)));
 }
 static bool SkipOutline()=>false;
 static void PingGate(ref bool enabled){enabled&=Plugin.Instance?.NetworkCounters.Value??true;}
 static void HideOutlineControls(object __instance) {
  var type=__instance.GetType();
  foreach(var name in new[]{"_outlineImage","_fightOutlineImage","_outlineCloakButton","_outlineNoteText"}) {
   var value=type.GetField(name,Flags)?.GetValue(__instance);
   var go=value as GameObject??(value as Component)?.gameObject;
   if(go==null)continue;
   var parent=go.transform;
   while(parent.parent!=null&&parent.name!="MapSettings")parent=parent.parent;
   if(parent.name=="MapSettings")parent.gameObject.SetActive(false);else go.SetActive(false);
  }
 }
 internal void Update(bool enabled) {
  var manager=HealthClient.Api?.UiManager;
  if(manager==null||!ui.IsInstanceOfType(manager))return;
  var ping=pingField.GetValue(manager);if(ping==null)return;
  if(ReferenceEquals(ping,lastPing)&&enabled==lastEnabled)return;
  lastPing=ping;lastEnabled=enabled;setPing.Invoke(ping,new object[]{true});
 }
 public void Dispose()=>harmony.UnpatchSelf();
}
