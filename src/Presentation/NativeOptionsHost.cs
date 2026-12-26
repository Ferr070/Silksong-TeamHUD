using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace SilksongCoop.Presentation;

// Adds one entry to the game's own Options screen. The HUD page is a sibling
// under the same native canvas; multiplayer's settings hierarchy is untouched.
internal sealed class NativeOptionsHost : IDisposable {
 MenuScreen? options;
 GameObject? page,entry;
 RectTransform? frame;
 CanvasGroup? nativeGroup;
 MenuButton? originalBack,ourBack;
 Selectable? previous;
 readonly Dictionary<Selectable,Navigation> navigation=new();
 readonly Dictionary<RectTransform,Vector2> positions=new();
 float alpha;bool interactive,raycasts;
 float nextLayout;
 internal RectTransform? Content;
 internal Font? BodyFont,TitleFont;
 internal bool IsOpen=>page!=null&&page.activeSelf&&options!=null&&options.gameObject.activeInHierarchy;
 internal Action? Closed;
 internal Func<bool>? BackIntercept;
 internal bool Ensure() {
  var found=UIManager.instance?.optionsMenuScreen;if(found==null)return false;
  if(options!=found||page==null||entry==null){Dispose();options=found;Build();}
  if(page==null||Content==null)return false;
  if(page!.activeSelf&&!options!.gameObject.activeInHierarchy)Close(false);
  if(options!.gameObject.activeInHierarchy&&!page.activeSelf&&Time.realtimeSinceStartup>=nextLayout){nextLayout=Time.realtimeSinceStartup+.25f;PositionEntry();}
  return Content!=null;
 }
 void Build() {
  var all=options!.GetComponentsInChildren<MenuButton>(true);originalBack=options.backButton;
  var reference=all.FirstOrDefault(b=>b!=originalBack);if(reference==null)return;
  var fonts=Resources.FindObjectsOfTypeAll<Font>();var native=reference.GetComponentInChildren<Text>(true)?.font;
  BodyFont=fonts.FirstOrDefault(f=>f.name.IndexOf("Perpetua",StringComparison.OrdinalIgnoreCase)>=0)??native??Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
  TitleFont=fonts.FirstOrDefault(f=>f.name.IndexOf("TrajanPro-Bold",StringComparison.OrdinalIgnoreCase)>=0)??BodyFont;
  entry=new GameObject("HC Teammate HUD option",typeof(RectTransform),typeof(Image),typeof(Button));entry.transform.SetParent(reference.transform.parent,false);entry.layer=reference.gameObject.layer;
  entry.GetComponent<Image>().color=Color.clear;var entryButton=entry.GetComponent<Button>();entryButton.targetGraphic=entry.GetComponent<Image>();entryButton.onClick.AddListener(Open);
  var caption=Text(entry.transform,"Teammate HUD",TitleFont,reference.GetComponentInChildren<Text>(true)?.fontSize??32);caption.alignment=TextAnchor.MiddleCenter;
  var trigger=entry.AddComponent<EventTrigger>();
  foreach(var kind in new[]{EventTriggerType.Select,EventTriggerType.PointerEnter}){var e=new EventTrigger.Entry{eventID=kind};e.callback.AddListener(_=>caption.color=new Color(1,.87f,.63f));trigger.triggers.Add(e);}
  foreach(var kind in new[]{EventTriggerType.Deselect,EventTriggerType.PointerExit}){var e=new EventTrigger.Entry{eventID=kind};e.callback.AddListener(_=>caption.color=Color.white);trigger.triggers.Add(e);}
  var cancel=new EventTrigger.Entry{eventID=EventTriggerType.Cancel};cancel.callback.AddListener(_=>options?.GoBack());trigger.triggers.Add(cancel);
  page=new GameObject("HC native Teammate HUD page",typeof(RectTransform),typeof(Image));page.transform.SetParent(options.transform.parent,false);page.layer=options.gameObject.layer;
  var root=page.GetComponent<RectTransform>();root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.offsetMin=root.offsetMax=Vector2.zero;page.GetComponent<Image>().color=Color.clear;
  frame=NewRect(page.transform,"HUD settings frame",new Vector2(0,0),new Vector2(960,880));
  frame.gameObject.AddComponent<Image>().color=new Color(0,0,0,.92f);
  var scrollRect=NewRect(frame,"Scroll viewport",new Vector2(0,30),new Vector2(920,710));scrollRect.gameObject.AddComponent<Image>().color=new Color(0,0,0,.01f);scrollRect.gameObject.AddComponent<RectMask2D>();
  Content=new GameObject("HUD settings content",typeof(RectTransform)).GetComponent<RectTransform>();Content.SetParent(scrollRect,false);Content.anchorMin=new Vector2(0,1);Content.anchorMax=new Vector2(1,1);Content.pivot=new Vector2(.5f,1);Content.anchoredPosition=Vector2.zero;Content.sizeDelta=new Vector2(0,1000);
  Content.gameObject.layer=scrollRect.gameObject.layer;
  var scroll=scrollRect.gameObject.AddComponent<ScrollRect>();scroll.content=Content;scroll.viewport=scrollRect;scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
  var backRect=NewRect(frame,"Back",new Vector2(0,-390),new Vector2(360,52));backRect.gameObject.AddComponent<Image>().color=Color.clear;
  var label=Text(backRect,"Back",TitleFont,28);label.alignment=TextAnchor.MiddleCenter;
  ourBack=backRect.gameObject.AddComponent<MenuButton>();ourBack.buttonType=MenuButton.MenuButtonType.Activate;ourBack.targetGraphic=label;ourBack.OnSubmitPressed=new UnityEvent();ourBack.OnSubmitPressed.AddListener(()=>Close());
  var backEvents=backRect.gameObject.AddComponent<EventTrigger>();var backCancel=new EventTrigger.Entry{eventID=EventTriggerType.Cancel};backCancel.callback.AddListener(_=>Close());backEvents.triggers.Add(backCancel);
  ourBack.navigation=new Navigation{mode=Navigation.Mode.Automatic};page.SetActive(false);PositionEntry();
 }
 void PositionEntry() {
  if(entry==null||options==null)return;
  var buttons=options.GetComponentsInChildren<MenuButton>(true).Where(b=>b!=ourBack&&b!=originalBack&&b.gameObject.activeInHierarchy).OrderByDescending(b=>b.transform.position.y).ToArray();
  if(buttons.Length==0)return;var last=buttons.Last();var source=last.GetComponent<RectTransform>();if(source==null)return;
  var rect=entry.GetComponent<RectTransform>();rect.SetParent(source.parent,false);rect.anchorMin=source.anchorMin;rect.anchorMax=source.anchorMax;rect.pivot=source.pivot;rect.sizeDelta=source.sizeDelta;rect.localScale=source.localScale;
  bool layout=source.parent.GetComponent<LayoutGroup>()?.isActiveAndEnabled==true;
  if(layout){var element=entry.GetComponent<LayoutElement>()??entry.AddComponent<LayoutElement>();element.preferredHeight=Mathf.Max(40,source.rect.height);element.preferredWidth=source.rect.width;entry.transform.SetSiblingIndex(source.GetSiblingIndex()+1);}
  // Native options use separate positioned containers; their button-local
  // anchored positions are all zero. Measure both centers in our parent's space.
  float step=buttons.Length>1?Mathf.Abs(source.localPosition.y-source.parent.InverseTransformPoint(buttons[buttons.Length-2].transform.position).y):Mathf.Max(60,source.rect.height);
  step=Mathf.Max(step,source.rect.height+8);if(!layout)rect.anchoredPosition=source.anchoredPosition+Vector2.down*step;
  if(!layout&&originalBack!=null&&originalBack.transform.parent==source.parent){var back=originalBack.GetComponent<RectTransform>();if(!positions.ContainsKey(back))positions[back]=back.anchoredPosition;if(back.anchoredPosition.y>rect.anchoredPosition.y-step)back.anchoredPosition=new Vector2(back.anchoredPosition.x,rect.anchoredPosition.y-step);}
  if(!navigation.ContainsKey(last))navigation[last]=last.navigation;
  var nav=last.navigation;nav.selectOnDown=entry.GetComponent<Button>();last.navigation=nav;
  entry.GetComponent<Button>().navigation=new Navigation{mode=Navigation.Mode.Explicit,selectOnUp=last,selectOnDown=originalBack};
  if(originalBack!=null){if(!navigation.ContainsKey(originalBack))navigation[originalBack]=originalBack.navigation;var backNav=originalBack.navigation;backNav.selectOnUp=entry.GetComponent<Button>();originalBack.navigation=backNav;}
 }
 internal void SetEditing(bool editing){if(frame!=null)frame.gameObject.SetActive(!editing);}
 internal void Open() {
  if(page==null||options==null)return;
  SetEditing(false);previous=EventSystem.current?.currentSelectedGameObject?.GetComponent<Selectable>();nativeGroup=options.ScreenCanvasGroup;
  if(nativeGroup!=null){alpha=nativeGroup.alpha;interactive=nativeGroup.interactable;raycasts=nativeGroup.blocksRaycasts;nativeGroup.alpha=0;nativeGroup.interactable=false;nativeGroup.blocksRaycasts=false;}
  originalBack=options.backButton;options.backButton=ourBack;page.SetActive(true);page.transform.SetAsLastSibling();
  var first=Content?.GetComponentsInChildren<Button>(true).FirstOrDefault();EventSystem.current?.SetSelectedGameObject(first!=null?first.gameObject:ourBack!.gameObject);
 }
 internal void Close(bool focus=true) {
  if(focus&&BackIntercept?.Invoke()==true)return;
  if(page==null||!page.activeSelf)return;page.SetActive(false);
  if(options!=null&&options.backButton==ourBack)options.backButton=originalBack;
  if(nativeGroup!=null){nativeGroup.alpha=alpha;nativeGroup.interactable=interactive;nativeGroup.blocksRaycasts=raycasts;}
  Closed?.Invoke();if(focus&&entry!=null&&entry.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(entry);
 }
 internal void Reveal(RectTransform target) {
  if(Content==null||!IsOpen)return;var scroll=Content.GetComponentInParent<ScrollRect>();if(scroll==null)return;
  var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,target);var viewport=scroll.viewport.rect;
  var at=Content.anchoredPosition;
  if(bounds.min.y<viewport.yMin+8)at.y+=viewport.yMin+8-bounds.min.y;
  else if(bounds.max.y>viewport.yMax-8)at.y-=bounds.max.y-(viewport.yMax-8);
  at.y=Mathf.Clamp(at.y,0,Mathf.Max(0,Content.rect.height-viewport.height));Content.anchoredPosition=at;
 }
 static RectTransform NewRect(Transform parent,string name,Vector2 at,Vector2 size){var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.gameObject.layer=parent.gameObject.layer;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=at;rect.sizeDelta=size;return rect;}
 static Text Text(Transform parent,string value,Font? font,int size){var text=new GameObject(value,typeof(RectTransform),typeof(Text)).GetComponent<Text>();text.transform.SetParent(parent,false);text.gameObject.layer=parent.gameObject.layer;var rect=text.rectTransform;rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;text.font=font;text.fontSize=size;text.text=value;text.color=Color.white;text.raycastTarget=false;text.supportRichText=false;text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;return text;}
 public void Dispose(){Close(false);foreach(var pair in navigation)if(pair.Key!=null)pair.Key.navigation=pair.Value;navigation.Clear();foreach(var pair in positions)if(pair.Key!=null)pair.Key.anchoredPosition=pair.Value;positions.Clear();if(entry!=null)Object.Destroy(entry);if(page!=null)Object.Destroy(page);entry=page=null;Content=null;}
}
