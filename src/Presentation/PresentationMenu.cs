using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

// Dedicated page reached from the native game Options menu.
internal sealed class PresentationMenu : IDisposable {
 sealed class Option {
  public string Name="",Description="";
  public Func<string> Value=null!;
  public Action<int> Change=null!;
  public Text Label=null!;
 }
 readonly Plugin plugin;
 readonly NativeOptionsHost host=new();
 readonly List<Option> options=new();
 RectTransform? content,section;
 Text? description;
 Font? bodyFont,titleFont;
 float height;
 bool preview;
 string category="Health & Resources";
 internal bool IsOpen=>host.IsOpen;
 internal bool PreviewActive=>preview&&host.IsOpen&&section!=null;
 static readonly float[] PlayerOpacities={.25f,.5f,.75f,1};
 static readonly float[] Sizes={0.25f,0.4f,0.5f,0.65f,0.8f,1f,1.5f};
 static readonly float[] Opacities={0.1f,0.2f,0.4f,0.6f,0.8f,1f};
 static readonly float[] Scales={0.65f,0.8f,1f,1.2f,1.5f};
 static readonly string[] Fonts={"Original","TrajanPro-Bold SDF","Perpetua-SDF"};
 static readonly string[] CurrencyModes={"Always","On change","Off"};
 static readonly string[] Corners={"Original","Top right","Top left","Bottom right","Bottom left","Custom"};
 static readonly string[] PingTargets={"Player","Cursor"};
 static readonly KeyCode[] PingKeys={KeyCode.P,KeyCode.F6,KeyCode.F8,KeyCode.Mouse2,KeyCode.JoystickButton8,KeyCode.None};
 static readonly float[] MarginsX={1,2,3,5,7,10,15},MarginsY={2,4,7,10,15,20},Spacing={1,1.15f,1.3f,1.5f},ArrowSizes={0.5f,0.65f,0.8f,1,1.2f,1.5f};
 public PresentationMenu(Plugin instance){plugin=instance;host.Closed=()=>{preview=false;plugin.Editor.Cancel();};host.BackIntercept=()=>{if(!plugin.Editor.Open)return false;plugin.Editor.Cancel();return true;};}
 public void Update() {
  if(!host.Ensure())return;
  if(content!=host.Content||section==null) {
   if(section!=null)Object.Destroy(section.gameObject);
   content=host.Content;bodyFont=host.BodyFont;titleFont=host.TitleFont;
   Build();
  }
  if(plugin.Editor.Open&&!host.IsOpen)plugin.Editor.Cancel();
  section!.anchoredPosition=Vector2.zero;content!.sizeDelta=new Vector2(content.sizeDelta.x,height);
  if(host.IsOpen)foreach(var option in options)option.Label.text=option.Value();
 }
 static string Percent(float value)=>Mathf.RoundToInt(value*100)+"%";
 static string On(bool value)=>value?"On":"Off";
 static float Next(float value,float[] choices,int direction) {
  int nearest=0;for(int i=1;i<choices.Length;i++)if(Mathf.Abs(choices[i]-value)<Mathf.Abs(choices[nearest]-value))nearest=i;
  return choices[(nearest+direction+choices.Length)%choices.Length];
 }
 static string Next(string value,string[] choices,int direction) {
  int at=Mathf.Max(0,Array.IndexOf(choices,value));return choices[(at+direction+choices.Length)%choices.Length];
 }
 void Build() {
  options.Clear();height=720;
  section=Rect(content!,"HC Teammate HUD settings",0,1,0,height);
  Label(section,"Title","TEAMMATE HUD",0.03f,0.97f,0,42,30,Color.white,true).alignment=TextAnchor.MiddleCenter;
  string[] groups={"Health & Resources","Names & Head Colours","Arrows & Pings","Layout & Appearance"};
  string[] tabs={"Health","Players","Co-op","Layout"};
  for(int i=0;i<groups.Length;i++) {
   string chosen=groups[i];
   Button(section,"Tab "+chosen,tabs[i],.02f+i*.245f,.245f+i*.245f,54,()=>{
    category=chosen;section!.gameObject.SetActive(false);Object.Destroy(section.gameObject);section=null;Build();content!.anchoredPosition=Vector2.zero;Update();
    var selected=section!.GetComponentsInChildren<Button>().FirstOrDefault(b=>b.name=="Tab "+chosen);if(selected!=null)EventSystem.current?.SetSelectedGameObject(selected.gameObject);
   },"Teammate HUD — "+chosen);
  }
  float top=106;bool active=false;
  void Group(string name) {
   active=name==category;if(!active)return;
   if(top>56)top+=10;
   Label(section!,"Group "+name,name.ToUpperInvariant(),0.03f,0.97f,top,34,20,new Color(0.85f,0.78f,0.65f),true);
   top+=40;
  }
  void Add(string name,string help,Func<string> value,Action<int> change) {
   if(!active)return;
   var option=new Option{Name=name,Description=help,Value=value,Change=change};options.Add(option);
   Label(section!,name,name,0.05f,0.57f,top,40,22,Color.white);
   option.Label=Label(section!,name+" value","",0.65f,0.89f,top,40,20,Color.white);option.Label.alignment=TextAnchor.MiddleCenter;
   void Change(int direction){option.Change(direction);plugin.SaveSettings();Describe(option.Description);Update();}
   Button(section!,name+" previous","‹",0.58f,0.65f,top,()=>Change(-1),help);
   Button(section!,name+" next","›",0.90f,0.97f,top,()=>Change(1),help);
   top+=46;
  }
  Group("Health & Resources");
  Add("Creature healthbars","Choose bosses, enemies, both, Off, or the original SSMP toggle.",()=>plugin.BarMode.Value,d=>plugin.BarMode.Value=Next(plugin.BarMode.Value,new[]{"Original","Bosses and enemies","Bosses","Enemies","Off"},d));
  Add("Healthbar opacity","Opacity for enemy and boss bars.",()=>Percent(plugin.BarOpacity.Value),d=>plugin.BarOpacity.Value=Next(plugin.BarOpacity.Value,new[]{.2f,.4f,.6f,.8f,1f},d));
  Add("Healthbar damage trail","Show recently lost health.",()=>On(plugin.BarTrail.Value),_=>plugin.BarTrail.Value=!plugin.BarTrail.Value);
  Add("Boss identification numbers","Number bosses when several fight together.",()=>On(plugin.BarNumbers.Value),_=>plugin.BarNumbers.Value=!plugin.BarNumbers.Value);
  Add("Twisted Bud sound","Toggle the Bud inventory sound locally.",()=>On(plugin.BudSound.Value),_=>plugin.BudSound.Value=!plugin.BudSound.Value);

  Add("Contextual visibility","Fade only corner panels during quiet exploration. Damage, health changes and pings reveal them. Urgent or unavailable teammate states stay visible.",()=>On(plugin.ContextualHud.Value),_=>plugin.ContextualHud.Value=!plugin.ContextualHud.Value);
  Add("Quiet HUD opacity","Opacity of corner panels after the activity hold ends. World names, rescue arrows and ping markers stay independent.",()=>Percent(plugin.IdleOpacity.Value),d=>plugin.IdleOpacity.Value=Next(plugin.IdleOpacity.Value,new[]{0f,.15f,.25f,.5f,.75f},d));
  Add("Activity hold","Seconds at full visibility after health changes, own damage/healing or a teammate ping. Fade-out is smooth.",()=>plugin.ContextHold.Value.ToString("0")+"s",d=>plugin.ContextHold.Value=Next(plugin.ContextHold.Value,new[]{3f,6f,10f,15f},d));
  Add("Teammate health","Display native teammate masks. Health updates continue while hidden.",()=>On(plugin.HealthEnabled.Value),_=>plugin.HealthEnabled.Value=!plugin.HealthEnabled.Value);
  Add("Temporary overhead masks","Show smaller masks above a nearby teammate for three seconds after health changes.",()=>On(plugin.OverheadHealth.Value),_=>plugin.OverheadHealth.Value=!plugin.OverheadHealth.Value);
  Add("Low-health highlight","Briefly warm the teammate name after a health change at 25% health or less, without blue health. No flashing.",()=>On(plugin.LowHealthWarning.Value),_=>plugin.LowHealthWarning.Value=!plugin.LowHealthWarning.Value);
  Add("Silk display","Show native Silk artwork, with its needle/spool behind the masks and Silk bar below.",()=>On(plugin.SilkEnabled.Value),_=>plugin.SilkEnabled.Value=!plugin.SilkEnabled.Value);
  Add("Rosaries","Show carried Rosaries with the native icon. Rosary strings are not included.",()=>On(plugin.RosariesEnabled.Value),_=>plugin.RosariesEnabled.Value=!plugin.RosariesEnabled.Value);
  Add("Shell Shards","Show the teammate's own Shell Shard count with the native icon.",()=>On(plugin.ShardsEnabled.Value),_=>plugin.ShardsEnabled.Value=!plugin.ShardsEnabled.Value);
  Add("Currency visibility","Always, five seconds after that currency changes, or Off. Other HUD elements are independent.",()=>plugin.CurrencyDisplay.Value=="On change"?"On change (5s)":plugin.CurrencyDisplay.Value,d=>plugin.CurrencyDisplay.Value=Next(plugin.CurrencyDisplay.Value,CurrencyModes,d));
  Group("Names & Head Colours");
  Add("Other player opacity","Fade remote players including head, cloak and attached visuals. Own avatar, names and HUD stay independent.",()=>Percent(plugin.PlayerOpacity.Value),d=>plugin.PlayerOpacity.Value=Next(plugin.PlayerOpacity.Value,PlayerOpacities,d));
  Add("Overhead name size","50% is the subtle original default. Edge-arrow names keep their reference styling.",()=>Percent(plugin.NameSize.Value),d=>plugin.NameSize.Value=Next(plugin.NameSize.Value,Sizes,d));
  Add("Overhead name opacity","Fade overhead names and shadows together; health and head colours remain independent.",()=>Percent(plugin.NameOpacity.Value),d=>plugin.NameOpacity.Value=Next(plugin.NameOpacity.Value,Opacities,d));
  Add("Name font","Choose the overhead name font. Missing glyphs retain the game's original font.",()=>plugin.NameFont.Value.Replace(" SDF","").Replace("-SDF",""),d=>plugin.NameFont.Value=Next(plugin.NameFont.Value,Fonts,d));
  Add("Player head colours","Tint other native Hornet heads using their chosen player colour. Your own Hornet stays original.",()=>On(plugin.HeadsEnabled.Value),_=>plugin.HeadsEnabled.Value=!plugin.HeadsEnabled.Value);
  Group("Arrows & Pings");
  Add("Ping & packet-loss counters","Show or hide SSMP's top-left network counters. Saved locally; network measurements and gameplay are unchanged.",()=>On(plugin.NetworkCounters.Value),_=>plugin.NetworkCounters.Value=!plugin.NetworkCounters.Value);
  Add("Performance diagnostics","Optional ten-second frame-stall and presentation-time summaries in BepInEx/LogOutput.log. Useful for comparing the same route on both PCs.",()=>On(plugin.PerformanceDiagnostics.Value),_=>plugin.PerformanceDiagnostics.Value=!plugin.PerformanceDiagnostics.Value);
  Add("Edge arrows & names","Follow off-screen teammates in the same room. Rescue arrows point to their cocoon.",()=>On(plugin.EdgeArrows.Value),_=>plugin.EdgeArrows.Value=!plugin.EdgeArrows.Value);
  Add("Arrow name size","Size of Perpetua edge-arrow labels; 100% matches the old HUD's 24pt. Overhead names are independent.",()=>Percent(plugin.ArrowNameSize.Value),d=>plugin.ArrowNameSize.Value=Next(plugin.ArrowNameSize.Value,ArrowSizes,d));
  Add("Arrow name opacity","Opacity of edge names and their shadows. Arrow pointers and overhead names stay independent.",()=>Percent(plugin.ArrowNameOpacity.Value),d=>plugin.ArrowNameOpacity.Value=Next(plugin.ArrowNameOpacity.Value,Opacities,d));
  Add("Teammate pings","Send and display six-second same-room markers. One marker per player; one-second cooldown.",()=>On(plugin.PingsEnabled.Value),_=>plugin.PingsEnabled.Value=!plugin.PingsEnabled.Value);
  Add("Communication wheel","Hold G or the configured controller button, choose with mouse or movement stick and release. Center cancels; gameplay continues.",()=>On(plugin.WheelEnabled.Value),_=>plugin.WheelEnabled.Value=!plugin.WheelEnabled.Value);
  Add("Wheel keyboard binding","Hold this key to choose a quick message. Release to send; Escape cancels.",()=>plugin.WheelKey.Value.ToString(),d=>plugin.WheelKey.Value=PingKeysNext(plugin.WheelKey.Value,new[]{KeyCode.G,KeyCode.F6,KeyCode.F8,KeyCode.Mouse2,KeyCode.None},d));
  Add("Wheel controller binding","Select an unused controller hold button. Button numbers depend on your controller.",()=>plugin.WheelPadKey.Value.ToString(),d=>plugin.WheelPadKey.Value=PingKeysNext(plugin.WheelPadKey.Value,new[]{KeyCode.JoystickButton8,KeyCode.JoystickButton9,KeyCode.JoystickButton4,KeyCode.JoystickButton5,KeyCode.None},d));
  Add("Ping binding","P, F6/F8, middle mouse or controller button 8. Disabled while typing. Other Unity keys can be set in the config.",()=>plugin.PingKey.Value==KeyCode.Mouse2?"Middle mouse":plugin.PingKey.Value==KeyCode.JoystickButton8?"Pad button 8":plugin.PingKey.Value.ToString(),d=>{
   int at=Mathf.Max(0,Array.IndexOf(PingKeys,plugin.PingKey.Value));plugin.PingKey.Value=PingKeys[(at+d+PingKeys.Length)%PingKeys.Length];
  });
  Add("Ping target","Player marks your current position. Cursor marks where your mouse points inside the game viewport.",()=>plugin.PingTarget.Value,d=>plugin.PingTarget.Value=Next(plugin.PingTarget.Value,PingTargets,d));
  Add("Ping meaning","Come here, Danger, Secret or Ready. O cycles the meaning during gameplay.",()=>plugin.PingType.Value,d=>plugin.PingType.Value=Next(plugin.PingType.Value,PingOverlay.Meanings,d));
  Add("Ready checks","Twenty-second party ready checks. Respond from the co-op panel; no forced transitions.",()=>On(plugin.ReadyChecks.Value),_=>plugin.ReadyChecks.Value=!plugin.ReadyChecks.Value);
  Add("Exploration map pins","Own saved pins persist per local save slot. Connected teammates see them on the native map.",()=>On(plugin.SharedPins.Value),_=>plugin.SharedPins.Value=!plugin.SharedPins.Value);
  Add("Share equipped loadout","Let the party inspect your equipped crest and tools. This never equips or unlocks anything.",()=>On(plugin.ShareLoadout.Value),_=>plugin.ShareLoadout.Value=!plugin.ShareLoadout.Value);
  Add("Local session summary","Track connected time and sampled deaths/downed recoveries. Nothing is uploaded; export is optional.",()=>On(plugin.SessionSummary.Value),_=>plugin.SessionSummary.Value=!plugin.SessionSummary.Value);
  Add("Co-op panel","F9 opens party loadouts, ready checks, exploration pins, presets and session summary.",()=>"Open",_=>plugin.OpenCoop("Party"));
  Group("Layout & Appearance");
  Add("Move HUD / layout editor","Load a save first. Drag native artwork, snap to a 5% grid or nudge with arrows/controller. Save, Cancel and Reset are available.",()=>"Open",_=>{
   if(HeroController.instance==null){Describe("Load a save before opening the HUD editor.");return;}
   host.SetEditing(true);plugin.Editor.Show(()=>host.SetEditing(false));
  });
  Add("HUD scale","100% preserves native mask size. Text, counters and arrow spacing scale with the HUD.",()=>Percent(plugin.HudScale.Value),d=>plugin.HudScale.Value=Next(plugin.HudScale.Value,Scales,d));
  Add("HUD corner","Original keeps the established top-right appearance. Other corners align the entire teammate display block.",()=>plugin.HudCorner.Value,d=>plugin.HudCorner.Value=Next(plugin.HudCorner.Value,Corners,d));
  Add("Horizontal margin","Space from the left or right edge, as a percentage of the game viewport width.",()=>plugin.MarginX.Value.ToString("0")+"%",d=>plugin.MarginX.Value=Next(plugin.MarginX.Value,MarginsX,d));
  Add("Vertical margin","Space from the top or bottom edge, as a percentage of the game viewport height.",()=>plugin.MarginY.Value.ToString("0")+"%",d=>plugin.MarginY.Value=Next(plugin.MarginY.Value,MarginsY,d));
  Add("Teammate row spacing","Increase separation between teammate display rows. Native mask size stays unchanged.",()=>Percent(plugin.RowSpacing.Value),d=>plugin.RowSpacing.Value=Next(plugin.RowSpacing.Value,Spacing,d));
  Add("Display presets","Minimal, Exploration and Combat presets; save your own layouts in three local custom slots.",()=>"Open",_=>plugin.OpenCoop("Presets"));
  Add("Player colour palette","Keep selected player colours or use an observer-local colour-blind-friendly palette.",()=>plugin.Palette.Value=="Player colours"?"Player colours":"Accessible",_=>plugin.Palette.Value=plugin.Palette.Value=="Player colours"?"Colour-blind friendly":"Player colours");
  Add("Player number badges","Distinct stable player numbers identify teammates independently of colour.",()=>On(plugin.PlayerSymbols.Value),_=>plugin.PlayerSymbols.Value=!plugin.PlayerSymbols.Value);
  Add("High-contrast labels","Increase label opacity and outlines. Native artwork keeps its shading.",()=>On(plugin.HighContrast.Value),_=>plugin.HighContrast.Value=!plugin.HighContrast.Value);
  Add("Live HUD preview","Show native masks, Silk, counters and a sample arrow while changing settings. Load a save first for native artwork.",()=>On(preview),_=>preview=!preview);
  top+=8;
  Button(section,"Reset display defaults","Reset display defaults",0.23f,0.77f,top,Reset,"Restore only Teammate HUD preferences. Multiplayer and campaign settings are untouched.");top+=40;
  description=Label(section,"Selected setting help","Local display settings · saved automatically",0.05f,0.95f,top,64,18,new Color(1,1,1,0.7f));
  description.alignment=TextAnchor.UpperCenter;description.horizontalOverflow=HorizontalWrapMode.Wrap;
  height=top+64;
  section.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
 }
 void Reset() {
  plugin.ContextualHud.Value=false;plugin.IdleOpacity.Value=.25f;plugin.ContextHold.Value=6;plugin.CustomX.Value=.7f;plugin.CustomY.Value=.07f;
  plugin.WheelEnabled.Value=true;plugin.WheelKey.Value=KeyCode.G;plugin.WheelPadKey.Value=KeyCode.JoystickButton8;
  plugin.NameSize.Value=0.5f;plugin.NameOpacity.Value=0.4f;plugin.NameFont.Value="TrajanPro-Bold SDF";
  plugin.HealthEnabled.Value=true;plugin.HudScale.Value=1;plugin.SilkEnabled.Value=true;plugin.HeadsEnabled.Value=true;
  plugin.PlayerOpacity.Value=1;plugin.EdgeArrows.Value=true;plugin.OverheadHealth.Value=true;plugin.RosariesEnabled.Value=true;plugin.ShardsEnabled.Value=true;plugin.CurrencyDisplay.Value="On change";
  plugin.HudCorner.Value="Original";plugin.MarginX.Value=3;plugin.MarginY.Value=7;plugin.RowSpacing.Value=1;
  plugin.ArrowNameSize.Value=1;plugin.ArrowNameOpacity.Value=1;plugin.LowHealthWarning.Value=true;
  plugin.PingsEnabled.Value=true;plugin.PingKey.Value=KeyCode.P;plugin.PingTarget.Value="Player";
  plugin.PingType.Value="Come here";plugin.Palette.Value="Player colours";plugin.PlayerSymbols.Value=false;plugin.HighContrast.Value=false;
  plugin.SaveSettings();Describe("Teammate HUD defaults restored.");Update();
 }
 static KeyCode PingKeysNext(KeyCode value,KeyCode[] choices,int d){int at=Mathf.Max(0,Array.IndexOf(choices,value));return choices[(at+d+choices.Length)%choices.Length];}
 void Describe(string help){if(description!=null)description.text=help;}
 static RectTransform Rect(Transform parent,string name,float left,float right,float top,float height) {
  var go=new GameObject(name);var rect=go.AddComponent<RectTransform>();rect.SetParent(parent,false);go.layer=parent.gameObject.layer;
  rect.anchorMin=new Vector2(left,1);rect.anchorMax=new Vector2(right,1);rect.pivot=new Vector2(0.5f,1);
  rect.offsetMin=new Vector2(0,-top-height);rect.offsetMax=new Vector2(0,-top);return rect;
 }
 Text Label(Transform parent,string name,string value,float left,float right,float top,float height,int size,Color colour,bool title=false) {
  var rect=Rect(parent,name,left,right,top,height);var text=rect.gameObject.AddComponent<Text>();
  text.font=title?titleFont:bodyFont;text.text=value;text.fontSize=size;text.color=colour;text.alignment=TextAnchor.MiddleLeft;
  text.raycastTarget=false;text.supportRichText=false;return text;
 }
 void Button(Transform parent,string name,string value,float left,float right,float top,Action action,string help) {
  var rect=Rect(parent,name,left,right,top,38);var image=rect.gameObject.AddComponent<Image>();image.color=new Color(1,1,1,0.04f);
  var text=Label(rect,"Text",value,0,1,0,38,24,Color.white);text.alignment=TextAnchor.MiddleCenter;
  var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;button.navigation=new Navigation{mode=Navigation.Mode.Automatic};
  var colours=button.colors;colours.highlightedColor=new Color(1,0.9f,0.7f,1);colours.selectedColor=colours.highlightedColor;colours.colorMultiplier=2;button.colors=colours;
  button.onClick.AddListener(()=>action());
  var trigger=rect.gameObject.AddComponent<EventTrigger>();
  foreach(var kind in new[]{EventTriggerType.Select,EventTriggerType.PointerEnter}) {
   var entry=new EventTrigger.Entry{eventID=kind};entry.callback.AddListener(_=>{Describe(help);text.color=new Color(1,0.87f,0.63f);host.Reveal(rect);});trigger.triggers.Add(entry);
  }
  var cancel=new EventTrigger.Entry{eventID=EventTriggerType.Cancel};cancel.callback.AddListener(_=>host.Close());trigger.triggers.Add(cancel);
  foreach(var kind in new[]{EventTriggerType.Deselect,EventTriggerType.PointerExit}) {
   var entry=new EventTrigger.Entry{eventID=kind};entry.callback.AddListener(_=>{
    if(EventSystem.current==null||EventSystem.current.currentSelectedGameObject!=rect.gameObject)text.color=Color.white;
   });trigger.triggers.Add(entry);
  }
 }
 public void Dispose(){host.Dispose();options.Clear();}
}
