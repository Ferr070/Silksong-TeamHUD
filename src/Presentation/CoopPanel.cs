using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace SilksongCoop.Presentation;
internal sealed class CoopPanel : IDisposable {
 readonly Plugin plugin;
 GameObject? root,panel,actions;
 RectTransform? content;
 Text? body,note,banner,title;
 ScrollRect? scroll;
 Font? font;
 string tab="Party";
 int preset,slot=1,request;
 float nextRefresh;
 internal bool Open;
 GameObject? previousSelection;
 static readonly string[] Presets={"Minimal","Exploration","Combat","Custom 1","Custom 2","Custom 3"};
 internal CoopPanel(Plugin owner){plugin=owner;}
 internal void Toggle(){if(!Open){previousSelection=EventSystem.current?.currentSelectedGameObject;Open=true;Ensure();BuildActions();panel!.SetActive(true);SelectPanel();}else{Open=false;if(panel!=null)panel.SetActive(false);if(previousSelection!=null&&previousSelection.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(previousSelection);}}
 internal void Show(string page){if(!Open)previousSelection=EventSystem.current?.currentSelectedGameObject;tab=page;Open=true;Ensure();BuildActions();panel!.SetActive(true);SelectPanel();}
 void SelectPanel(){var first=panel?.GetComponentsInChildren<Button>().FirstOrDefault();if(first!=null)EventSystem.current?.SetSelectedGameObject(first.gameObject);}
 void Ensure() {
  if(root!=null)return;
  var fonts=Resources.FindObjectsOfTypeAll<Font>();font=fonts.FirstOrDefault(f=>f.name.IndexOf("Perpetua",StringComparison.OrdinalIgnoreCase)>=0)??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  root=new GameObject("HC co-op panel");root.transform.SetParent(plugin.transform,false);var canvas=root.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=900;
  var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;root.AddComponent<GraphicRaycaster>();
  panel=Box(root.transform,"Co-op panel",new Vector2(0,0),new Vector2(780,660));panel.GetComponent<Image>().color=new Color(.025f,.025f,.035f,.96f);
  title=Label(panel.transform,"Title","TEAMMATE HUD · CO-OP",new Vector2(0,295),new Vector2(730,34),24);title.alignment=TextAnchor.MiddleCenter;
  string[] tabs={"Party","Ready","Pins","Presets","Summary"};for(int i=0;i<tabs.Length;i++){string page=tabs[i];Button(panel.transform,page,new Vector2(-290+i*145,245),new Vector2(138,34),()=>{tab=page;BuildActions();});}
  var viewport=Box(panel.transform,"Scroll viewport",new Vector2(0,25),new Vector2(720,370));viewport.GetComponent<Image>().color=Color.clear;viewport.AddComponent<RectMask2D>();
  content=new GameObject("Content").AddComponent<RectTransform>();content.SetParent(viewport.transform,false);content.anchorMin=new Vector2(0,1);content.anchorMax=new Vector2(1,1);content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(0,370);content.anchoredPosition=Vector2.zero;
  body=content.gameObject.AddComponent<Text>();body.font=font;body.fontSize=20;body.color=Color.white;body.supportRichText=false;body.alignment=TextAnchor.UpperLeft;body.horizontalOverflow=HorizontalWrapMode.Wrap;body.verticalOverflow=VerticalWrapMode.Overflow;body.raycastTarget=false;
  scroll=viewport.AddComponent<ScrollRect>();scroll.viewport=viewport.GetComponent<RectTransform>();scroll.content=content;scroll.horizontal=false;
  actions=new GameObject("Actions",typeof(RectTransform));actions.transform.SetParent(panel.transform,false);
  note=Label(panel.transform,"Feedback","",new Vector2(0,-260),new Vector2(730,48),17);note.alignment=TextAnchor.MiddleCenter;
  Label(panel.transform,"Footer","F9 closes · multiplayer continues while this panel is open",new Vector2(0,-305),new Vector2(730,28),16).alignment=TextAnchor.MiddleCenter;
  banner=Label(root.transform,"Ready check","",new Vector2(0,440),new Vector2(920,130),20);banner.alignment=TextAnchor.MiddleCenter;banner.gameObject.SetActive(false);
  panel.SetActive(Open);
 }
 void BuildActions() {
  if(actions==null)return;foreach(Transform child in actions.transform)Object.Destroy(child.gameObject);
  if(title!=null)title.text="TEAMMATE HUD · "+tab.ToUpperInvariant();
  int number=0;
  void Action(string name,Action callback){Button(actions.transform,name,new Vector2(-260+(number++%3)*260,-190-(number>3?42:0)),new Vector2(250,34),callback);}
  if(tab=="Ready") {
   Action("Start ready check",()=>plugin.Coop.StartReady());
   Action("Next request",()=>{request++;plugin.Coop.Message="Selected request "+(request+1);});
   Action("Ready",()=>{var all=plugin.Coop.Requests();if(all.Length>0)plugin.Coop.Answer(all[request%all.Length],true);});
   Action("Not ready",()=>{var all=plugin.Coop.Requests();if(all.Length>0)plugin.Coop.Answer(all[request%all.Length],false);});
  } else if(tab=="Pins") {
   Action("Pin type",()=>{plugin.Coop.SelectedPinKind=(byte)((plugin.Coop.SelectedPinKind+1)%3);});
   Action("Place at my map location",()=>plugin.Coop.AddPin());Action("Remove newest own pin",()=>plugin.Coop.RemoveLastPin());
  } else if(tab=="Presets") {
   Action("Next preset",()=>preset=(preset+1)%Presets.Length);Action("Apply selected preset",()=>plugin.Coop.ApplyPreset(Presets[preset]));
   Action("Custom slot",()=>slot=slot%3+1);Action("Save current to slot",()=>plugin.Coop.SavePreset(slot));
  } else if(tab=="Summary")Action("Save local summary",()=>plugin.Coop.SaveSummary());
  Action("Close",()=>Toggle());nextRefresh=0;if(scroll!=null)scroll.verticalNormalizedPosition=1;
 }
 internal void Update(bool connected) {
  bool typing=HealthClient.Api?.UiManager.ChatBox.IsOpen==true;
  var selected=EventSystem.current?.currentSelectedGameObject;
  typing|=selected!=null&&selected.GetComponent<InputField>()?.isFocused==true;
  if(!plugin.Editor.Open&&Application.isFocused&&!typing&&plugin.CoopKey.Value!=KeyCode.None&&Input.GetKeyDown(plugin.CoopKey.Value))Toggle();
  string ready=connected&&plugin.ReadyChecks.Value&&PartyOverlay.Visible?plugin.Coop.ReadyBanner():"";
  if(ready.Length==0&&connected&&PartyOverlay.Visible)ready=plugin.PingNotice;
  if(Open||ready.Length>0)Ensure();
  if(banner!=null){banner.gameObject.SetActive(!Open&&ready.Length>0);banner.text=ready;}
  if(!Open||body==null||Time.realtimeSinceStartup<nextRefresh)return;nextRefresh=Time.realtimeSinceStartup+.25f;
  body.text=tab switch {
   "Ready"=>plugin.Coop.ReadyText()+"\n\nSelected incoming request: "+(plugin.Coop.Requests().Length==0?"none":(request%plugin.Coop.Requests().Length+1).ToString()),
   "Pins"=>"Selected type: "+new[]{"Unopened route","Interesting place","Revisit"}[plugin.Coop.SelectedPinKind]+"\n\n"+plugin.Coop.PinsText(),
   "Presets"=>"Selected preset: "+Presets[preset]+"\nCustom save slot: "+slot+"\n\nMinimal: masks and Silk, quieter overhead display.\nExploration: currency always visible, arrows and names.\nCombat: masks, Silk and temporary overhead health.\n\nCustom presets save display preferences locally; network bindings are independent.",
   "Summary"=>plugin.Coop.SummaryText(),_=>plugin.Coop.PartyText()};
  if(content!=null)content.sizeDelta=new Vector2(0,Mathf.Max(370,body.preferredHeight+20));
  if(note!=null)note.text=plugin.Coop.Message;
 }
 GameObject Box(Transform parent,string name,Vector2 at,Vector2 size) {
  var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=at;rect.sizeDelta=size;return go;
 }
 Text Label(Transform parent,string name,string text,Vector2 at,Vector2 size,int points) {
  var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);var rect=go.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=at;rect.sizeDelta=size;
  var label=go.GetComponent<Text>();label.font=font;label.fontSize=points;label.color=Color.white;label.text=text;label.supportRichText=false;label.raycastTarget=false;return label;
 }
 void Button(Transform parent,string name,Vector2 at,Vector2 size,Action action) {
  var go=Box(parent,name,at,size);go.GetComponent<Image>().color=new Color(.17f,.16f,.14f,.9f);var label=Label(go.transform,"Label",name,Vector2.zero,size,18);label.alignment=TextAnchor.MiddleCenter;
  var button=go.AddComponent<Button>();button.targetGraphic=go.GetComponent<Image>();button.onClick.AddListener(()=>{try{action();plugin.RequestPublish();nextRefresh=0;}catch(Exception e){plugin.Coop.Message=e.Message;}});
 }
 public void Dispose(){if(root!=null)Object.Destroy(root);}
}
