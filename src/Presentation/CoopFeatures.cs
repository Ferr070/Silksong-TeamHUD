using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace SilksongCoop.Presentation;

internal sealed class CoopFeatures : IDisposable {
 [Serializable] sealed class PinFile {public ExplorationPin[] Pins=Array.Empty<ExplorationPin>();}
 [Serializable] sealed class Setting {public string Section="",Key="",Value="";}
 [Serializable] sealed class Preset {public Setting[] Settings=Array.Empty<Setting>();}
 readonly Plugin plugin;
 internal readonly ReadyState Ready=new();
 readonly Dictionary<ulong,(bool Accepted,double Expires)> answers=new();
 readonly Dictionary<ushort,(ulong Connection,string Name)> roster=new();
 readonly Dictionary<string,(string Name,SessionCounts Counts)> counts=new();
 readonly SessionCounts ownCounts=new();
 readonly List<ExplorationPin> pins=new();
 readonly List<ExplorationPin> nativePins=new(); float nextNativePinScan; string nativePinKey="";
 int profile=-1;
 double started,ended,nextLoadout,nextStats;
 bool connected;
 ulong readyToken;
 double readyUntil,readyDone;
 ToolItem[] toolAssets=Array.Empty<ToolItem>();ToolCrest[] crestAssets=Array.Empty<ToolCrest>();
 string crest="",toolsKey="";string[] tools=Array.Empty<string>();bool loadoutKnown;
 internal string Message="";
 internal byte SelectedPinKind;
 internal uint Revision;
 internal string DataDirectory=>Path.Combine(BepInEx.Paths.ConfigPath,"HC-Presentation");
 internal CoopFeatures(Plugin owner){plugin=owner;}
 internal void Change(){Revision++;plugin.RequestPublish();}
 internal void Tick(bool isConnected) {
  double now=Time.realtimeSinceStartup;
  if(now>=nextNativePinScan){nextNativePinScan=(float)now+.4f;CaptureNativePins();}
  if(isConnected&&!connected){started=now;ended=0;counts.Clear();ownCounts.Deaths=ownCounts.Downed=ownCounts.Recoveries=0;ownCounts.Last=OwnerStatus.Unavailable;ResetNetwork();}
  if(!isConnected&&connected){ended=now;ResetNetwork();}
  connected=isConnected;
  if(GameManager.instance!=null&&HeroController.instance!=null&&profile!=GameManager.instance.profileID) {
   profile=GameManager.instance.profileID;pins.Clear();
   try{var path=PinPath();if(File.Exists(path)){var data=JsonUtility.FromJson<PinFile>(File.ReadAllText(path));if(data?.Pins!=null)pins.AddRange(data.Pins.Where(p=>p!=null&&p.Valid()).Take(8));}}
   catch(Exception e){Message="Could not load exploration pins: "+e.Message;}
   Change();
  }
  if(isConnected&&plugin.SessionSummary.Value&&now>=nextStats){nextStats=now+.1;var own=new HealthPacket();OwnerProbe.Capture(own);ownCounts.Observe(own.Status);}
 }
 void CaptureNativePins() {
  nativePins.Clear();var map=GameManager.instance?.gameMap;
  if(map==null||HeroController.instance==null)return;
  GameMapIsolatedSceneGroup group;
  var island=map.IsOnIslandMap(out group);
  var key=island?group.name:"Main";
  var lists=PlayerData.instance.GetPlacedMarkers(island?key:null);
  if(lists==null)return;
  for(int kind=0;kind<lists.Length;kind++) {
   var list=lists[kind]?.List;if(list==null)continue;
   for(int i=0;i<list.Count&&nativePins.Count<56;i++)nativePins.Add(new ExplorationPin{Id=0x8000000000000000UL+(ulong)(kind*256+i+1),Kind=(byte)(kind%3),Scene="@map:"+key,Label="Map pin "+(kind+1),X=list[i].x,Y=list[i].y});
  }
  var fingerprint=key+string.Join(";",nativePins.Select(p=>p.Id+"/"+p.X+"/"+p.Y));
  if(fingerprint!=nativePinKey){nativePinKey=fingerprint;Change();}
 }
 internal void Observe(HealthPacket p,string name) {
  Ready.Observe(p,Time.realtimeSinceStartup);
  if(!plugin.SessionSummary.Value)return;
  string key=p.Player+":"+p.Connection;
  if(!counts.TryGetValue(key,out var entry)){if(counts.Count>=128)return;entry=(Rules.CleanText(name,64),new SessionCounts());counts[key]=entry;}
  entry.Counts.Observe(p.Status);
 }
 internal void ResetNetwork(){Ready.Clear();answers.Clear();roster.Clear();readyToken=0;readyUntil=0;}
 internal void Capture(HealthPacket p) {
  double now=Time.realtimeSinceStartup;
  p.Pins=plugin.SharedPins.Value&&HeroController.instance!=null?pins.Concat(nativePins).Take(64).ToArray():Array.Empty<ExplorationPin>();
  if(plugin.ReadyChecks.Value&&readyToken!=0&&now<readyUntil){p.ReadyToken=readyToken;p.ReadyAge=Mathf.Clamp((float)Math.Max(0,20-(readyUntil-now)),0,19.999f);}
  p.ReadyAnswers=plugin.ReadyChecks.Value?answers.Where(a=>a.Value.Expires>now).Take(8).Select(a=>new ReadyAnswer{Token=a.Key,Accepted=a.Value.Accepted}).ToArray():Array.Empty<ReadyAnswer>();
  if(!plugin.ShareLoadout.Value||p.Status==OwnerStatus.Loading)return;
  if(now>=nextLoadout) {
   nextLoadout=now+1;
   try {
    if(toolAssets.Length==0||toolAssets.Any(t=>t==null))toolAssets=Resources.FindObjectsOfTypeAll<ToolItem>();
    if(crestAssets.Length==0||crestAssets.Any(c=>c==null))crestAssets=Resources.FindObjectsOfTypeAll<ToolCrest>();
    var current=PlayerData.instance.CurrentCrestID;
    var asset=crestAssets.FirstOrDefault(c=>c!=null&&c.name==current);
    string newCrest=asset!=null?(string)asset.DisplayName:current;
    string[] newTools=toolAssets.Where(t=>t!=null&&t.IsEquipped).Select(t=>(string)t.DisplayName).Where(s=>!string.IsNullOrWhiteSpace(s)).Distinct().Take(16).Select(s=>Rules.CleanText(s,96)).ToArray();
    string key=string.Join("\n",newTools);
    if(crest!=newCrest||toolsKey!=key||!loadoutKnown){crest=Rules.CleanText(newCrest,96);tools=newTools;toolsKey=key;loadoutKnown=true;Change();}
   }catch{loadoutKnown=false;}
  }
  p.LoadoutKnown=loadoutKnown;p.Crest=crest;p.Tools=tools;
 }
 internal ReadyRequest[] Requests()=>Ready.Active(Time.realtimeSinceStartup);
 internal void StartReady() {
  if(!plugin.ReadyChecks.Value){Message="Enable ready checks first.";return;}
  var peers=plugin.Peers().ToArray();
  if(peers.Length==0||peers.Any(p=>p.Packet==null||!Rules.IsFresh(true,p.Age))){Message="Wait for connected teammates' current HUD data.";return;}
  roster.Clear();foreach(var peer in peers)roster[peer.Player.Id]=(peer.Packet!.Connection,peer.Player.Username);
  readyToken=NewToken();readyUntil=Time.realtimeSinceStartup+20;readyDone=0;Message="Ready check sent. You are ready.";Change();
 }
 internal void Answer(ReadyRequest request,bool yes) {
  if(!plugin.ReadyChecks.Value||request.Expires<=Time.realtimeSinceStartup)return;
  foreach(var key in answers.Where(p=>p.Value.Expires<=Time.realtimeSinceStartup).Select(p=>p.Key).ToArray())answers.Remove(key);
  if(answers.Count>=8&&!answers.ContainsKey(request.Token)){Message="Too many active ready checks; wait for one to expire.";return;}
  answers[request.Token]=(yes,request.Expires);Message=yes?"Ready response sent.":"Not-ready response sent.";Change();
 }
 internal string ReadyText() {
  var lines=new List<string>();double now=Time.realtimeSinceStartup;
  if(readyToken!=0) {
   lines.Add(now<readyUntil?"Your ready check ("+Math.Ceiling(readyUntil-now)+"s left)":"Your last ready check — finished");
   lines.Add("You: Ready");bool all=true;
   foreach(var member in roster) {
    var peer=plugin.Peers().FirstOrDefault(p=>p.Player.Id==member.Key);
    string state="Disconnected";
    if(peer.Player!=null&&peer.Packet!=null&&peer.Packet.Connection==member.Value.Connection&&Rules.IsFresh(true,peer.Age)) {
     var reply=peer.Packet.ReadyAnswers.FirstOrDefault(a=>a.Token==readyToken);
     state=reply==null?(now<readyUntil?"Waiting":"No response"):reply.Accepted?"Ready":"Not ready";
    }
    all&=state=="Ready";lines.Add(member.Value.Name+": "+state);
   }
   if(all&&roster.Count>0)lines.Add("Everyone is ready.");
  }
  foreach(var request in Requests())lines.Add("Request from "+(HealthClient.Api?.ClientManager.GetPlayer(request.Owner)?.Username??"Teammate")+" — "+Math.Ceiling(request.Expires-now)+"s");
  if(lines.Count==0)lines.Add("No active ready check. Start one before a boss or transition.");
  return string.Join("\n",lines);
 }
 internal string ReadyBanner() {
  var request=Requests().FirstOrDefault();
  if(request!=null&&!answers.ContainsKey(request.Token))return "Ready check from "+(HealthClient.Api?.ClientManager.GetPlayer(request.Owner)?.Username??"Teammate")+" — "+plugin.CoopKey.Value+" to respond";
  if(readyToken!=0&&Time.realtimeSinceStartup<readyUntil) {
   int replied=0,yes=0;
   foreach(var member in roster){var peer=plugin.Peers().FirstOrDefault(p=>p.Player.Id==member.Key);if(peer.Packet==null||peer.Packet.Connection!=member.Value.Connection||!Rules.IsFresh(true,peer.Age))continue;var reply=peer.Packet.ReadyAnswers.FirstOrDefault(a=>a.Token==readyToken);if(reply!=null){replied++;if(reply.Accepted)yes++;}}
   if(replied==roster.Count&&readyDone==0)readyDone=Time.realtimeSinceStartup;
   if(readyDone>0&&Time.realtimeSinceStartup-readyDone>3)return "";
   return "Ready check: "+yes+" / "+roster.Count+" teammates ready"+(replied==roster.Count?(yes==roster.Count?" — Everyone ready":" — Some players are not ready"):" — "+plugin.CoopKey.Value+" for details");
  }
  return "";
 }
 internal void Remove(ushort id)=>Ready.Remove(id);
 internal IEnumerable<(string Name,ExplorationPin Pin,ushort Id)> AllPins() {
  foreach(var pin in pins)yield return ("You",pin,ushort.MaxValue);
  foreach(var peer in plugin.Peers())if(peer.Packet!=null&&Rules.IsFresh(true,peer.Age))foreach(var pin in peer.Packet.Pins)yield return (peer.Player.Username,pin,peer.Player.Id);
 }
 internal void AddPin() {
  if(!plugin.SharedPins.Value||profile<0){Message="Enable exploration pins and load a save first.";return;}
  if(pins.Count>=8){Message="Eight saved pins per player. Remove one before adding another.";return;}
  if(!MapPins.TryOwnPosition(out var position)){Message="Open your native map first, then place the pin from the co-op panel.";return;}
  pins.Add(new ExplorationPin{Id=NewToken(),Kind=SelectedPinKind,Label=new[]{"Unopened route","Interesting place","Revisit"}[SelectedPinKind],Scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,X=position.x,Y=position.y});
  SavePins();Change();Message="Exploration pin saved for this save slot and shared with the party.";
 }
 internal void RemoveLastPin(){if(pins.Count==0)return;pins.RemoveAt(pins.Count-1);SavePins();Change();Message="Your newest exploration pin removed.";}
 string PinPath()=>Path.Combine(DataDirectory,"pins-slot-"+profile+".json");
 void SavePins(){Directory.CreateDirectory(DataDirectory);File.WriteAllText(PinPath(),JsonUtility.ToJson(new PinFile{Pins=pins.ToArray()},true));}
 internal string PinsText()=>"Pins are saved per local save slot; clear them before reusing a slot.\nTeammates see your pins while connected.\n\n"+string.Join("\n",AllPins().Take(32).Select(p=>p.Name+": "+p.Pin.Label+" ("+p.Pin.Scene+")"));
 internal string PartyText() {
  var lines=new List<string>();
  foreach(var peer in plugin.Peers()) {
   lines.Add(plugin.DisplayName(peer.Player.Id,peer.Player.Username));
   if(peer.Packet==null||!Rules.IsFresh(true,peer.Age)){lines.Add("  Loadout unavailable — no recent data");continue;}
   var p=peer.Packet;
   lines.Add(p.LoadoutKnown?"  Crest: "+Rules.CleanText(p.Crest,96)+"\n  Tools: "+(p.Tools.Length==0?"None equipped":string.Join(", ",p.Tools.Select(t=>Rules.CleanText(t,96)))):"  Loadout sharing is off or unavailable");
  }
  return lines.Count==0?"Connect a teammate to inspect their equipped crest and tools.":string.Join("\n\n",lines);
 }
 internal string SummaryText() {
  if(!plugin.SessionSummary.Value)return "Session tracking is off. Enable it in Teammate HUD settings.";
  double seconds=started>0?Math.Max(0,(ended>0?ended:Time.realtimeSinceStartup)-started):0;
  var time=TimeSpan.FromSeconds(seconds);
  var lines=new List<string>{"Connected time: "+(int)time.TotalHours+":"+time.Minutes.ToString("00")+":"+time.Seconds.ToString("00"),"Sampled observations; recoveries do not identify the rescuer.","You — deaths: "+ownCounts.Deaths+", downed: "+ownCounts.Downed+", downed recoveries: "+ownCounts.Recoveries};
  lines.AddRange(counts.Values.Select(p=>p.Name+" — deaths: "+p.Counts.Deaths+", downed: "+p.Counts.Downed+", downed recoveries: "+p.Counts.Recoveries));
  return string.Join("\n\n",lines);
 }
 internal void SaveSummary(){Directory.CreateDirectory(DataDirectory);var path=Path.Combine(DataDirectory,"session-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".txt");File.WriteAllText(path,SummaryText());Message="Session summary saved locally in BepInEx/config/HC-Presentation.";}
 internal void SavePreset(int slot) {
  Directory.CreateDirectory(DataDirectory);
  var sections=new[]{"Names","Health","Silk","Players","Resources","Layout","Arrows","Accessibility"};
  var settings=plugin.Config.Where(p=>sections.Contains(p.Key.Section)).Select(p=>new Setting{Section=p.Key.Section,Key=p.Key.Key,Value=p.Value.GetSerializedValue()}).ToArray();
  File.WriteAllText(Path.Combine(DataDirectory,"display-preset-"+slot+".json"),JsonUtility.ToJson(new Preset{Settings=settings},true));Message="Custom preset "+slot+" saved.";
 }
 internal void ApplyPreset(string name) {
  if(name.StartsWith("Custom ")) {
   int slot=int.Parse(name.Substring(7));var path=Path.Combine(DataDirectory,"display-preset-"+slot+".json");
   if(!File.Exists(path)){Message="Save custom preset "+slot+" first.";return;}
   var preset=JsonUtility.FromJson<Preset>(File.ReadAllText(path));
   foreach(var setting in preset.Settings??Array.Empty<Setting>())foreach(var pair in plugin.Config)if(pair.Key.Section==setting.Section&&pair.Key.Key==setting.Key)pair.Value.SetSerializedValue(setting.Value);
  } else {
   plugin.HealthEnabled.Value=true;plugin.SilkEnabled.Value=true;plugin.NameSize.Value=.5f;plugin.NameOpacity.Value=.4f;plugin.EdgeArrows.Value=true;
   plugin.CurrencyDisplay.Value=name=="Exploration"?"Always":"Off";plugin.OverheadHealth.Value=name!="Minimal";plugin.LowHealthWarning.Value=true;
  }
  plugin.SaveSettings();Message="Applied "+name+" display preset.";
 }
 static ulong NewToken(){ulong token=BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(),0);return token==0?1:token;}
 public void Dispose(){}
}
