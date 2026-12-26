using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using TMProOld;
using UnityEngine;

namespace SilksongCoop.Presentation;

[BepInPlugin("local.hc.silksong.presentation","HC Silksong Presentation","3.4.0")]
[BepInDependency("ssmp")]
public sealed class Plugin : BaseUnityPlugin {
 internal static Plugin? Instance;
 internal ConfigEntry<string> BarMode=null!;
 internal ConfigEntry<float> BarOpacity=null!;
 internal ConfigEntry<bool> BarTrail=null!,BarNumbers=null!,BudSound=null!;
 readonly ExtraSettings extraSettings=new();
 internal ConfigEntry<float> NameSize=null!,NameOpacity=null!;
 internal ConfigEntry<string> NameFont=null!;
 internal ConfigEntry<bool> HealthEnabled=null!;
 internal ConfigEntry<bool> SilkEnabled=null!,HeadsEnabled=null!,EdgeArrows=null!,OverheadHealth=null!;
 internal ConfigEntry<float> HudScale=null!;
 internal ConfigEntry<float> PlayerOpacity=null!;
 internal ConfigEntry<bool> NetworkCounters=null!;
 internal ConfigEntry<bool> PerformanceDiagnostics=null!;
 readonly FrameTiming frameTiming=new();
 NetworkDisplay? networkDisplay;
 readonly RemoteOpacity playerOpacity=new();
 internal ConfigEntry<bool> RosariesEnabled=null!,ShardsEnabled=null!;
 internal ConfigEntry<string> CurrencyDisplay=null!;
 internal ConfigEntry<string> HudCorner=null!,PingTarget=null!;
 internal ConfigEntry<float> MarginX=null!,MarginY=null!,RowSpacing=null!,ArrowNameSize=null!,ArrowNameOpacity=null!;
 internal ConfigEntry<bool> LowHealthWarning=null!,PingsEnabled=null!;
 internal ConfigEntry<KeyCode> PingKey=null!;
 internal ConfigEntry<KeyCode> PingCycleKey=null!,CoopKey=null!;
 internal ConfigEntry<string> PingType=null!,Palette=null!;
 internal ConfigEntry<bool> ReadyChecks=null!,SharedPins=null!,ShareLoadout=null!,SessionSummary=null!,PlayerSymbols=null!,HighContrast=null!;
 internal ConfigEntry<bool> ContextualHud=null!,WheelEnabled=null!;
 internal ConfigEntry<float> IdleOpacity=null!,ContextHold=null!,CustomX=null!,CustomY=null!;
 internal ConfigEntry<KeyCode> WheelKey=null!,WheelPadKey=null!;
 internal readonly HudContext Context=new();
 internal HudEditor Editor=null!;
 readonly CommunicationWheel wheel=new();
 internal CoopFeatures Coop=null!;
 CoopPanel coopPanel=null!;
 readonly MapPins mapPins=new();
 bool wasConnected;
 internal readonly PingState Pings=new();
 readonly PingOverlay pingOverlay=new();
 PresentationMenu? menu;
 NativeHealth? hud;
 PartyOverlay? overlay;
 RemoteHeads? heads;
 readonly NameStyle names=new();
 readonly Dictionary<ushort,(HealthPacket Packet,float Time,float Changed,float RosaryChanged,float ShardChanged)> states=new();
 readonly Dictionary<ushort,ulong> departed=new();
 readonly System.Collections.Concurrent.ConcurrentQueue<ushort> removals=new();
 readonly System.Collections.Concurrent.ConcurrentQueue<HealthPacket> incoming=new();
 float nextPublish,nextScan,nextHeartbeat;
 int lastFingerprint;
 uint sequence;
 int reset;
 internal IEnumerable<(SSMP.Api.Client.IClientPlayer Player,HealthPacket? Packet,float Age,float HealthAge,float RosaryAge,float ShardAge)> Peers() {
  var api=HealthClient.Api;if(api==null)yield break;
  foreach(var p in api.ClientManager.Players) {
   if(states.TryGetValue(p.Id,out var s))yield return (p,s.Packet,Time.realtimeSinceStartup-s.Time,Time.realtimeSinceStartup-s.Changed,Time.realtimeSinceStartup-s.RosaryChanged,Time.realtimeSinceStartup-s.ShardChanged);
   else yield return (p,null,float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity,float.PositiveInfinity);
  }
 }
 void Awake() {
  Instance=this;
  BarMode=Config.Bind("Healthbars","Mode","Original",new ConfigDescription("Original uses SSMP's existing toggle.",new AcceptableValueList<string>("Original","Bosses and enemies","Bosses","Enemies","Off")));
  BarOpacity=Config.Bind("Healthbars","Opacity",1f,new ConfigDescription("Healthbar opacity.",new AcceptableValueRange<float>(.2f,1f)));
  BarTrail=Config.Bind("Healthbars","DamageTrail",true,"Show the health lost after a hit.");
  BarNumbers=Config.Bind("Healthbars","BossNumbers",true,"Number bosses in fights with several bosses.");
  BudSound=Config.Bind("Audio","TwistedBudSound",true,"Play the Twisted Bud inventory sound.");
  NetworkCounters=Config.Bind("Network","ShowCounters",false,"Show SSMP latency and packet-loss counters at top left. This changes only the display, not network measurements.");
  PerformanceDiagnostics=Config.Bind("Diagnostics","FrameTiming",false,"Log frame stalls and presentation CPU time every ten seconds. Observation only; no FPS cap or forced garbage collection.");
  networkDisplay=new NetworkDisplay();
  NameSize=Config.Bind("Names","Size",0.5f,new ConfigDescription("Screen-space name multiplier, matching the previous addon: 0.5 = 15 points at 1080p and HUD scale 100%.",new AcceptableValueRange<float>(0.25f,1.5f)));
  NameOpacity=Config.Bind("Names","Opacity",0.4f,new ConfigDescription("Name and outline opacity; health artwork is independent.",new AcceptableValueRange<float>(0.1f,1f)));
  NameFont=Config.Bind("Names","Font","TrajanPro-Bold SDF","Loaded game TMP font name; Original retains SSMP's language-aware font. Missing glyphs retain original font.");
  HealthEnabled=Config.Bind("Health","Enabled",true,"Display each remote player's native health visuals at top right.");
  HudScale=Config.Bind("Health","Scale",1f,new ConfigDescription("Teammate HUD size relative to native masks; 1 = 100%.",new AcceptableValueRange<float>(0.65f,1.5f)));
  PlayerOpacity=Config.Bind("Players","Opacity",1f,new ConfigDescription("Entire remote-player visual opacity, independent of names and HUD: 25, 50, 75 or 100%.",new AcceptableValueList<float>(.25f,.5f,.75f,1f)));
  SilkEnabled=Config.Bind("Silk","Enabled",true,"Native teammate Silk display and owner resource values.");
  HeadsEnabled=Config.Bind("Players","HeadColours",true,"Colour only remote native Hornet heads with their owner-selected SSMP indicator colour. Your own Hornet stays unchanged.");
  EdgeArrows=Config.Bind("Players","EdgeArrows",true,"Show off-screen same-room teammate and rescue arrows, without room-name overlays.");
  OverheadHealth=Config.Bind("Health","Overhead",true,"Show smaller native masks above a nearby teammate for three seconds after their health changes.");
  RosariesEnabled=Config.Bind("Resources","Rosaries",true,"Show the owner's carried Rosaries; does not include rosary strings or shared totals.");
  ShardsEnabled=Config.Bind("Resources","ShellShards",true,"Show the owner's Shell Shards.");
  CurrencyDisplay=Config.Bind("Resources","CurrencyDisplay","On change",new ConfigDescription("Currency display: Always, On change (five seconds), or Off.",new AcceptableValueList<string>("Always","On change","Off")));
  HudCorner=Config.Bind("Layout","Corner","Original",new ConfigDescription("Original preserves the established top-right layout; other choices align the whole display block.",new AcceptableValueList<string>("Original","Top right","Top left","Bottom right","Bottom left","Custom")));
  MarginX=Config.Bind("Layout","HorizontalMargin",3f,new ConfigDescription("Horizontal margin as a percentage of the game viewport.",new AcceptableValueRange<float>(1,15)));
  MarginY=Config.Bind("Layout","VerticalMargin",7f,new ConfigDescription("Vertical margin as a percentage of the game viewport.",new AcceptableValueRange<float>(2,20)));
  RowSpacing=Config.Bind("Layout","RowSpacing",1f,new ConfigDescription("Spacing between teammate rows.",new AcceptableValueRange<float>(1,1.5f)));
  ArrowNameSize=Config.Bind("Arrows","NameSize",1f,new ConfigDescription("Edge-arrow name size relative to reference Perpetua 24pt.",new AcceptableValueRange<float>(0.5f,1.5f)));
  ArrowNameOpacity=Config.Bind("Arrows","NameOpacity",1f,new ConfigDescription("Edge-arrow text and shadow opacity, independent of overhead names.",new AcceptableValueRange<float>(0.1f,1)));
  LowHealthWarning=Config.Bind("Health","LowHealthWarning",true,"Briefly highlight the teammate name for three seconds after health changes at 25% health or less, without blue health. No flashing.");
  PingsEnabled=Config.Bind("Pings","Enabled",true,"Show/send six-second same-room teammate pings. One-second local cooldown; suppressed while typing.");
  PingKey=Config.Bind("Pings","Key",KeyCode.P,"Ping binding. Also accepts other Unity KeyCode values in this config.");
  PingTarget=Config.Bind("Pings","Target","Player",new ConfigDescription("Player marks your current location; Cursor marks the mouse location inside the game viewport.",new AcceptableValueList<string>("Player","Cursor")));
  PingType=Config.Bind("Pings","Type","Come here",new ConfigDescription("Typed ping meaning.",new AcceptableValueList<string>(PingOverlay.Meanings)));
  PingCycleKey=Config.Bind("Pings","CycleKey",KeyCode.O,"Cycle the typed ping. Suppressed while typing.");
  CoopKey=Config.Bind("Cooperation","PanelKey",KeyCode.F9,"Open/close the co-op panel.");
  ReadyChecks=Config.Bind("Cooperation","ReadyChecks",true,"Optional twenty-second ready checks; never force transitions.");
  SharedPins=Config.Bind("Cooperation","ExplorationPins",true,"Eight native-map exploration pins per player, saved in addon config per local save slot.");
  ShareLoadout=Config.Bind("Cooperation","ShareLoadout",true,"Share equipped crest/tool names with the party; read-only and optional.");
  SessionSummary=Config.Bind("Cooperation","SessionSummary",true,"Locally count observed deaths/downed recoveries and connected time. Export only when requested; nothing is uploaded.");
  Palette=Config.Bind("Accessibility","Palette","Player colours",new ConfigDescription("Optional observer-local colour-blind-friendly player palette.",new AcceptableValueList<string>("Player colours","Colour-blind friendly")));
  PlayerSymbols=Config.Bind("Accessibility","PlayerSymbols",false,"Add stable player-number badges alongside names, independent of colour.");
  HighContrast=Config.Bind("Accessibility","HighContrast",false,"Increase label opacity and outlines for readability.");
  ContextualHud=Config.Bind("Health","ContextualVisibility",false,"Fade corner teammate panels while quiet; damage, health changes, pings and urgent states reveal them.");
  IdleOpacity=Config.Bind("Health","IdleOpacity",.25f,new ConfigDescription("Corner HUD opacity during quiet exploration.",new AcceptableValueRange<float>(0,1)));
  ContextHold=Config.Bind("Health","ContextHoldSeconds",6f,new ConfigDescription("Seconds to keep corner panels visible after activity.",new AcceptableValueRange<float>(3,15)));
  CustomX=Config.Bind("Layout","CustomX",.7f,new ConfigDescription("Custom HUD left edge as a fraction of viewport width.",new AcceptableValueRange<float>(0,1)));
  CustomY=Config.Bind("Layout","CustomY",.07f,new ConfigDescription("Custom HUD top edge as a fraction of viewport height.",new AcceptableValueRange<float>(0,1)));
  WheelEnabled=Config.Bind("Pings","WheelEnabled",true,"Hold the wheel binding, choose a message with the mouse or movement stick, then release. Center cancels.");
  WheelKey=Config.Bind("Pings","WheelKey",KeyCode.G,"Hold to open the communication wheel.");
  WheelPadKey=Config.Bind("Pings","WheelPadKey",KeyCode.JoystickButton8,"Alternative controller hold binding. Change if it conflicts with your layout.");
  Editor=new HudEditor(this);Coop=new CoopFeatures(this);coopPanel=new CoopPanel(this);
  menu=new PresentationMenu(this);
  Logger.LogInfo("Presentation 3.4.0; Sea of Sorrow 1.1.33339 / Candy SSMP 0.5.36 compatibility; all 3.2.1 custom features retained. Options > Teammate HUD; native health/Silk/currency, head colours, opacity, pings/wheel, ready checks, pins, loadout, presets, accessibility, summary, preview, contextual visibility and editor. Network addon 3.4.0.");
 }
 internal void Receive(HealthPacket p){while(incoming.Count>=128)incoming.TryDequeue(out _);incoming.Enqueue(p);}
 internal void Remove(ushort id)=>removals.Enqueue(id);
 internal void ConnectionChanged()=>System.Threading.Interlocked.Exchange(ref reset,1);
 internal void ClearState(){wheel.Cancel();Context.Clear();states.Clear();departed.Clear();Pings.Clear();Coop?.ResetNetwork();mapPins.Clear();playerOpacity.Clear();pingOverlay.Clear();while(incoming.TryDequeue(out _)){}while(removals.TryDequeue(out _)){}hud?.Clear();overlay?.Clear();heads?.Clear();}
 void LateUpdate() {
  long began=PerformanceDiagnostics.Value?System.Diagnostics.Stopwatch.GetTimestamp():0;
  try {
   extraSettings.Tick(this);menu?.Update();Editor.Update();
   networkDisplay?.Update(NetworkCounters.Value);
   var connected=HealthClient.Api?.NetClient.IsConnected==true;
   Coop.Tick(connected);coopPanel.Update(connected);
   if(System.Threading.Interlocked.Exchange(ref reset,0)!=0)ClearState();
   var api=HealthClient.Api;
   if(api==null||!api.NetClient.IsConnected){if(wasConnected)ClearState();wasConnected=false;names.Clear();DrawPreview();return;}
   wasConnected=true;
   while(removals.TryDequeue(out var id)){if(states.TryGetValue(id,out var old))departed[id]=old.Packet.Connection;states.Remove(id);Pings.Remove(id);Coop.Remove(id);}
   while(incoming.TryDequeue(out var p)) {
    if(!p.Valid()||api.ClientManager.GetPlayer(p.Player)==null)continue;
    if(departed.TryGetValue(p.Player,out var watermark)&&p.Connection<=watermark)continue;
    bool seen=states.TryGetValue(p.Player,out var old);
    if(seen&&!Rules.AcceptStream(p.Connection,p.Sequence,old.Packet.Connection,old.Packet.Sequence))continue;
    float changed=seen&&p.Connection==old.Packet.Connection&&p.Current==old.Packet.Current&&p.Maximum==old.Packet.Maximum&&p.Blue==old.Packet.Blue?old.Changed:Time.realtimeSinceStartup;
    float stamp=Time.realtimeSinceStartup-Mathf.Max(0,p.TransitAge);
    bool same=seen&&p.Connection==old.Packet.Connection&&p.CurrencyKnown==old.Packet.CurrencyKnown;
    float rosaryChanged=same&&p.Rosaries==old.Packet.Rosaries?old.RosaryChanged:stamp;
    float shardChanged=same&&p.ShellShards==old.Packet.ShellShards?old.ShardChanged:stamp;
    states[p.Player]=(p,stamp,changed,rosaryChanged,shardChanged);
    Pings.Accept(p,Time.realtimeSinceStartup);
    Coop.Observe(p,api.ClientManager.GetPlayer(p.Player)!.Username);
   }
   if(Time.realtimeSinceStartup>=nextScan) {
    nextScan=Time.realtimeSinceStartup+0.25f;
    names.Scan(api.ClientManager.Players,HeroController.instance);
   }
   hud??=new NativeHealth(Logger);
   Context.Tick(this);
   if(wheel.Update(this)||!wheel.Open&&pingOverlay.Input(this)){nextPublish=0;nextHeartbeat=0;}
   if(Time.realtimeSinceStartup>=nextPublish) {
    nextPublish=Time.realtimeSinceStartup+0.1f;
    var snapshot=hud.Capture();
    Context.ObserveOwn(snapshot);
    Coop.Capture(snapshot);
    pingOverlay.Capture(snapshot,this);
    var fingerprint=Fingerprint(snapshot)^(int)Coop.Revision;
    if(fingerprint!=lastFingerprint||Time.realtimeSinceStartup>=nextHeartbeat) {
     snapshot.Sequence=++sequence;
     HealthClient.Publish(snapshot);
     lastFingerprint=fingerprint;nextHeartbeat=Time.realtimeSinceStartup+0.75f;
    }
    if(PerformanceDiagnostics.Value&&Time.realtimeSinceStartup>=nextDiagnostic) {
     nextDiagnostic=Time.realtimeSinceStartup+10;
     Logger.LogInfo($"HUD diagnostic: owner={snapshot.Status}, hp={snapshot.Current}/{snapshot.Maximum}, masks={snapshot.Layers.Count(l=>l.Kind==0)}, silk={snapshot.Silk}/{snapshot.SilkMaximum}, valid={snapshot.Valid()}, peers={api.ClientManager.Players.Count}, received={receivedPackets}, accepted={states.Count}, {hud.GeometryDiagnostic}");
    }
   }
   HealthClient.Tick();
   if(Editor.Open||menu?.PreviewActive==true)hud.Draw(this,true,true);
   else hud.Draw(this,HealthEnabled.Value||SilkEnabled.Value||CurrencyDisplay.Value!="Off"&&(RosariesEnabled.Value||ShardsEnabled.Value));
   overlay??=new PartyOverlay();overlay.Draw(this,hud);
   pingOverlay.Draw(this);
   names.Apply(this);
   heads??=new RemoteHeads(Logger);heads.Update(this);
   playerOpacity.Update(this);
   mapPins.Draw(this);if(!Editor.Open&&menu?.PreviewActive==true)overlay.DrawPreview(this);
  } catch(Exception e){
   // A presentation error must never propagate into campaign updates. Throttle diagnostics.
   hud?.Clear();overlay?.Clear();heads?.Clear();playerOpacity.Clear();pingOverlay.Clear();if(Time.realtimeSinceStartup>=nextError){nextError=Time.realtimeSinceStartup+10;Logger.LogError(e);}
  } finally {frameTiming.Sample(PerformanceDiagnostics.Value,began,Time.unscaledDeltaTime,Diagnostic);}
 }
 float nextError;
 float nextDiagnostic;
 int receivedPackets;
 internal void RecordReceive()=>System.Threading.Interlocked.Increment(ref receivedPackets);
 internal void Diagnostic(string text)=>Logger.LogInfo(text);
 static int Fingerprint(HealthPacket p) {
  unchecked {
   int hash=p.Known?1:0;hash=hash*31+p.Current;hash=hash*31+p.Maximum;hash=hash*31+p.Blue;
   hash=hash*31+(int)p.Status;hash=hash*31+p.Silk;hash=hash*31+p.SilkMaximum;
   hash=hash*31+p.Scene.GetHashCode();hash=hash*31+Mathf.RoundToInt(p.X*10);hash=hash*31+Mathf.RoundToInt(p.Y*10);
   hash=hash*31+p.Red.GetHashCode();hash=hash*31+p.Green.GetHashCode();hash=hash*31+p.ColourBlue.GetHashCode();
   hash=hash*31+(p.SilkKnown?1:0);hash=hash*31+(p.PositionKnown?1:0);hash=hash*31+(p.ColourKnown?1:0);
   hash=hash*31+(p.CurrencyKnown?1:0);hash=hash*31+p.Rosaries;hash=hash*31+p.ShellShards;
   hash=hash*31+(p.PingKnown?1:0);hash=hash*31+(int)p.PingSequence;
   foreach(var l in p.Layers){
    hash=hash*31+l.Collection.GetHashCode();hash=hash*31+l.Path.GetHashCode();
    hash=hash*31+(l.Clip.Length>0?l.Clip:l.Sprite).GetHashCode();
    foreach(var f in l.Values)hash=hash*31+f.GetHashCode();
    foreach(var f in l.ShaderValues)hash=hash*31+f.GetHashCode();
   }
   return hash;
  }
 }
 internal Rect? HealthBounds(ushort id)=>overlay?.HealthBounds(id);
 internal bool WarnsLow(ushort id)=>LowHealthWarning.Value&&states.TryGetValue(id,out var s)&&Rules.IsFresh(true,Time.realtimeSinceStartup-s.Time)&&
  s.Packet.Known&&s.Packet.Status==OwnerStatus.Alive&&Rules.LowHealth(s.Packet.Current,s.Packet.Maximum,s.Packet.Blue)&&Time.realtimeSinceStartup-s.Changed<3;
 internal void SaveSettings()=>Config.Save();
 internal void RequestPublish(){nextPublish=0;nextHeartbeat=0;}
 internal void OpenCoop(string page)=>coopPanel.Show(page);
 internal string PingNotice=>pingOverlay.TypeNotice;
 internal bool SendWheel(byte kind)=>pingOverlay.Send(this,kind,true);
 internal bool InputOverlayOpen=>Editor.Open||coopPanel.Open||menu?.IsOpen==true;
 internal Rect? HudBounds=>hud?.DisplayBounds;
 void OnGUI(){wheel.DrawGui(this);Editor.DrawGui();}
 internal string DisplayName(ushort id,string name)=>(PlayerSymbols.Value?"["+(id+1)+"] ":"")+Rules.CleanText(name,64);
 internal Color AccessibleColour(ushort id,Color original) {
  if(Palette.Value!="Colour-blind friendly")return original;
  var colours=new[]{new Color(.9f,.62f,0),new Color(.34f,.71f,.91f),new Color(0,.62f,.45f),new Color(.94f,.89f,.26f),new Color(0,.45f,.7f),new Color(.84f,.37f,0),new Color(.8f,.47f,.65f),Color.white};
  var result=colours[id%colours.Length];result.a=original.a;return result;
 }
 void DrawPreview(){if(!Editor.Open&&menu?.PreviewActive!=true){hud?.Draw(this,false);overlay?.Clear();return;}hud??=new NativeHealth(Logger);hud.Draw(this,true,true);overlay??=new PartyOverlay();if(!Editor.Open&&menu?.PreviewActive==true)overlay.DrawPreview(this);}
 void OnDestroy(){extraSettings.Restore();networkDisplay?.Dispose();wheel.Cancel();Editor?.Cancel();menu?.Dispose();coopPanel?.Dispose();Coop?.Dispose();mapPins.Dispose();playerOpacity.Dispose();heads?.Dispose();overlay?.Dispose();pingOverlay.Dispose();names.Clear();hud?.Dispose();if(Instance==this)Instance=null;}
}

internal sealed class NameStyle {
 sealed class Entry {
  public TextMeshPro Native=null!,Proxy=null!,Shadow=null!;
  public Renderer Renderer=null!;
  public bool WasEnabled;
  public ushort? Peer;
 }
 readonly Dictionary<int,Entry> entries=new();
 readonly Dictionary<string,TMP_FontAsset> fonts=new(StringComparer.OrdinalIgnoreCase);
 readonly HashSet<int> seen=new();
 float nextFonts;
 Renderer? hudRenderer;
 PlayMakerFSM? hudSource;
 public void Scan(IEnumerable<SSMP.Api.Client.IClientPlayer> players,HeroController hero) {
  seen.Clear();if(hero!=null)Find(hero.gameObject,null);
  foreach(var p in players)if(p.PlayerContainer!=null)Find(p.PlayerContainer,p.Id);
  foreach(var id in entries.Keys.Where(id=>!seen.Contains(id)).ToArray()){Restore(entries[id]);entries.Remove(id);}
  if(Time.realtimeSinceStartup>=nextFonts){nextFonts=Time.realtimeSinceStartup+5;foreach(var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())if(f!=null)fonts[f.name]=f;}
 }
 void Find(GameObject go,ushort? peer) {
  foreach(var t in go.GetComponentsInChildren<TextMeshPro>(true)) {
   if(t.name!="Username")continue;
   int id=t.GetInstanceID();seen.Add(id);if(entries.ContainsKey(id))continue;
   var renderer=t.GetComponent<Renderer>();if(renderer==null||!renderer.enabled)continue;
   var obj=new GameObject("HC screen-space player name");
   if(Plugin.Instance!=null)obj.transform.SetParent(Plugin.Instance.transform,false);
   var proxy=obj.AddComponent<TextMeshPro>();proxy.richText=false;proxy.alignment=TextAlignmentOptions.Center;
   proxy.rectTransform.sizeDelta=new Vector2(90,6);obj.SetActive(false);
   var shadowGo=new GameObject("HC player name shadow");if(Plugin.Instance!=null)shadowGo.transform.SetParent(Plugin.Instance.transform,false);
   var shadow=shadowGo.AddComponent<TextMeshPro>();shadow.richText=false;shadow.alignment=TextAlignmentOptions.Center;shadow.rectTransform.sizeDelta=new Vector2(90,6);shadowGo.SetActive(false);
   entries[id]=new Entry{Native=t,Proxy=proxy,Shadow=shadow,Renderer=renderer,WasEnabled=renderer.enabled,Peer=peer};
  }
 }
 static bool Covers(TMP_FontAsset font,string text) {
  foreach(char c in text)if(!char.IsWhiteSpace(c)&&!font.HasCharacter(c))return false;return true;
 }
 public void Apply(Plugin plugin) {
  bool visible=PartyOverlay.Visible;
  var cameras=GameCameras.instance;var game=cameras?.mainCamera;var hud=cameras?.hudCamera;
  foreach(var e in entries.Values) {
   var native=e.Native;var text=e.Proxy;
   if(native==null||e.Renderer==null||text==null)continue;
   e.Renderer.enabled=false;
   bool show=visible&&native.enabled&&native.gameObject.activeInHierarchy&&game!=null&&hud!=null;
   text.gameObject.SetActive(show);e.Shadow.gameObject.SetActive(show);if(!show)continue;
   var viewport=game!.WorldToViewportPoint(e.Renderer.bounds.center);
   if(viewport.z<=0||viewport.x<0||viewport.x>1||viewport.y<0||viewport.y>1){text.gameObject.SetActive(false);e.Shadow.gameObject.SetActive(false);continue;}
   var basis=cameras!.hudCanvasSlideOut;if(basis==null){text.gameObject.SetActive(false);e.Shadow.gameObject.SetActive(false);continue;}
   float pointSize=30*Mathf.Clamp(plugin.NameSize.Value,0.25f,1.5f)*(Screen.height/1080f)*Mathf.Clamp(plugin.HudScale.Value,0.65f,1.5f);
   if(float.IsNaN(pointSize)||float.IsInfinity(pointSize))pointSize=15;
   var projected=game.WorldToScreenPoint(e.Renderer.bounds.center);var pixel=new Vector2(projected.x,projected.y);
   if(e.Peer.HasValue&&plugin.HealthBounds(e.Peer.Value) is Rect masks) {
    float half=pointSize*0.75f;if(pixel.y+half>masks.yMin-4&&pixel.y-half<masks.yMax+4)pixel.y=masks.yMin-half-5;
   }
   float depth=hud!.WorldToScreenPoint(basis.transform.position).z;
   text.transform.position=hud.ScreenToWorldPoint(new Vector3(pixel.x,pixel.y,depth));
   text.transform.rotation=hud.transform.rotation;text.transform.localScale=Vector3.one*(hud.orthographicSize*2/Screen.height*10);
   text.gameObject.layer=basis.gameObject.layer;
   var font=native.font;if(fonts.TryGetValue(plugin.NameFont.Value,out var chosen)&&Covers(chosen,native.text))font=chosen;
   text.font=font;text.fontSize=pointSize;text.text=e.Peer.HasValue?plugin.DisplayName(e.Peer.Value,native.text):Rules.CleanText(native.text,64);
   NativeVisual.Outline(text,native.outlineWidth,native.outlineColor);
   var colour=native.color;float alpha=Mathf.Clamp(plugin.NameOpacity.Value,0.1f,1);if(float.IsNaN(alpha)||float.IsInfinity(alpha))alpha=0.4f;
   colour.a*=alpha;text.color=colour;
   if(plugin.HighContrast.Value){colour.a=Mathf.Max(colour.a,.85f);text.color=colour;text.outlineWidth=Mathf.Max(text.outlineWidth,.2f);}
   if(e.Peer.HasValue&&plugin.WarnsLow(e.Peer.Value))text.color=new Color(1,0.72f,0.45f,colour.a);
   if(hudSource!=basis||hudRenderer==null){hudSource=basis;hudRenderer=basis.GetComponentInChildren<Renderer>(true);}
   var renderer=text.GetComponent<Renderer>();var nativeHud=hudRenderer;
   if(nativeHud!=null)renderer.sortingLayerID=nativeHud.sortingLayerID;renderer.sortingOrder=200;
   var shadow=e.Shadow;shadow.gameObject.layer=text.gameObject.layer;shadow.font=text.font;shadow.fontSize=text.fontSize;shadow.text=text.text;
   shadow.color=new Color(0,0,0,colour.a*0.5f);NativeVisual.Outline(shadow,native.outlineWidth,Color.black);
   shadow.transform.rotation=text.transform.rotation;shadow.transform.localScale=text.transform.localScale;
   float shift=pointSize/15;shadow.transform.position=hud.ScreenToWorldPoint(new Vector3(pixel.x+shift,pixel.y-shift,depth));
   var sr=shadow.GetComponent<Renderer>();sr.sortingLayerID=renderer.sortingLayerID;sr.sortingOrder=199;
  }
 }
 static void Restore(Entry e){if(e.Renderer!=null)e.Renderer.enabled=e.WasEnabled;if(e.Proxy!=null)UnityEngine.Object.Destroy(e.Proxy.gameObject);if(e.Shadow!=null)UnityEngine.Object.Destroy(e.Shadow.gameObject);}
 public void Clear(){foreach(var e in entries.Values)Restore(e);entries.Clear();fonts.Clear();}
}
