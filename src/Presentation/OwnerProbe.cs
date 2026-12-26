using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SilksongCoop.Presentation;

// Read-only adapters for the pinned SSMP 0.5.25 implementation. Nothing is invoked
// that changes game state. Unknown adapters degrade to unknown, never to invented full health.
internal static class OwnerProbe {
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
 static readonly Assembly Source=typeof(SSMP.Api.Client.ClientAddon).Assembly;
 static readonly MethodInfo? IsDown=Source.GetType("SSMP.Game.Client.PlayerTargetRegistry")?.GetMethod("IsPlayerDown",Flags);
 static readonly MethodInfo? OwnColour=Source.GetType("SSMP.Game.Client.PlayerManager")?.GetMethod("OwnColour",Flags);
 public static void Capture(HealthPacket p) {
  p.Status=OwnerStatus.Loading;p.Scene=SceneManager.GetActiveScene().name;
  var hero=HeroController.instance;var manager=GameManager.instance;var pd=PlayerData.instance;
  if(hero==null||manager==null||pd==null)return;
  var state=manager.GameState;
  if(state!=GlobalEnums.GameState.PLAYING&&state!=GlobalEnums.GameState.PAUSED)return;
  bool down=IsDown?.Invoke(null,new object[]{hero.gameObject}) is true;
  p.Status=down?OwnerStatus.Downed:pd.health<=0?OwnerStatus.Dead:manager.isPaused?OwnerStatus.Paused:OwnerStatus.Alive;
  var position=hero.transform.position;
  if(down&&HealthClient.Api!=null) {
   var client=HealthClient.Api.ClientManager;
   var coop=client.GetType().GetField("_coopSave",Flags)?.GetValue(client);
   var cocoon=coop?.GetType().GetField("_rescueOwnCocoon",Flags)?.GetValue(coop) as GameObject;
   if(cocoon!=null)position=cocoon.GetComponent<Renderer>()?.bounds.center??cocoon.transform.position;
  }
  p.X=position.x;p.Y=position.y;p.PositionKnown=true;
  p.Silk=pd.silk;p.SilkMaximum=pd.CurrentSilkMax;
  p.SilkKnown=p.Silk>=0&&p.Silk<=999&&p.SilkMaximum>0&&p.SilkMaximum<=999;
  if(!p.SilkKnown){p.Silk=0;p.SilkMaximum=0;}
  p.CurrencyKnown=pd.geo>=0&&pd.ShellShards>=0;
  if(p.CurrencyKnown){p.Rosaries=pd.geo;p.ShellShards=pd.ShellShards;}
  var settings=HealthClient.Api?.ClientManager.ModSettings;
  if(settings!=null&&OwnColour?.Invoke(null,new object[]{settings}) is Color colour) {
   p.ColourKnown=true;p.Red=Mathf.Clamp01(colour.r);p.Green=Mathf.Clamp01(colour.g);p.ColourBlue=Mathf.Clamp01(colour.b);
  }
 }
}
