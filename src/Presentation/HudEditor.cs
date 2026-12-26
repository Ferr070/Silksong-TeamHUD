using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace SilksongCoop.Presentation;

internal sealed class HudEditor {
 readonly Plugin plugin;
 internal bool Open;
 bool dragging,snap=true;
 bool autoSave;
 Vector2 grab;
 float savedX,savedY,savedMarginX,savedMarginY,nextNudge,openedAt;
 string savedCorner="Original";
 GameObject? selection;
 Action? finished;
 internal HudEditor(Plugin owner){plugin=owner;}
 internal void Show(Action onFinish) {
  if(Open)return;
  savedMarginX=plugin.MarginX.Value;savedMarginY=plugin.MarginY.Value;savedX=plugin.CustomX.Value;savedY=plugin.CustomY.Value;savedCorner=plugin.HudCorner.Value;
  selection=EventSystem.current?.currentSelectedGameObject;EventSystem.current?.SetSelectedGameObject(null);
  finished=onFinish;Open=true;dragging=false;
  openedAt=Time.realtimeSinceStartup;autoSave=plugin.Config.SaveOnConfigSet;plugin.Config.SaveOnConfigSet=false;
 }
 internal void Cancel()=>Finish(false);
 void Finish(bool save) {
  if(!Open)return;Open=false;dragging=false;
  if(!save){plugin.MarginX.Value=savedMarginX;plugin.MarginY.Value=savedMarginY;plugin.CustomX.Value=savedX;plugin.CustomY.Value=savedY;plugin.HudCorner.Value=savedCorner;}
  plugin.Config.SaveOnConfigSet=autoSave;plugin.SaveSettings();var callback=finished;finished=null;callback?.Invoke();
  if(selection!=null&&selection.activeInHierarchy)EventSystem.current?.SetSelectedGameObject(selection);
 }
 internal void Update() {
  if(!Open)return;
  if(!Application.isFocused||HeroController.instance==null||HudInput.Typing){Cancel();return;}
  if(Time.realtimeSinceStartup-openedAt<.25f)return;
  if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return;}
  if(Input.GetKeyDown(KeyCode.Return)||InputHandler.Instance?.inputActions?.MenuSubmit.WasPressed==true){Finish(true);return;}
  if(InputHandler.Instance?.inputActions?.MenuCancel.WasPressed==true){Cancel();return;}
  if(Input.GetKeyDown(KeyCode.R)||Input.GetKeyDown(KeyCode.JoystickButton3))Reset();
  if(Input.GetKeyDown(KeyCode.Tab)||Input.GetKeyDown(KeyCode.JoystickButton2))snap=!snap;
  if(plugin.HudBounds is not Rect bounds||GameCameras.instance?.mainCamera==null)return;
  var viewport=GameCameras.instance.mainCamera.pixelRect;
  Vector2 mouse=Input.mousePosition;
  if(Input.GetMouseButtonDown(0)&&bounds.Contains(mouse)&&mouse.y<Screen.height-100*Scale){dragging=true;grab=new Vector2(mouse.x-bounds.xMin,bounds.yMax-mouse.y);}
  if(!Input.GetMouseButton(0))dragging=false;
  if(dragging)Move((mouse.x-grab.x-viewport.xMin)/viewport.width,(viewport.yMax-mouse.y-grab.y)/viewport.height,bounds,viewport,snap&&!Input.GetKey(KeyCode.LeftShift));
  var direction=HudInput.Direction();
  if(direction.sqrMagnitude>.25f&&Time.realtimeSinceStartup>=nextNudge) {
   nextNudge=Time.realtimeSinceStartup+.15f;
   float step=snap?.05f:.002f;
   float x=(bounds.xMin-viewport.xMin)/viewport.width+Mathf.Sign(direction.x)*(Mathf.Abs(direction.x)>.4f?step:0);
   float y=(viewport.yMax-bounds.yMax)/viewport.height-Mathf.Sign(direction.y)*(Mathf.Abs(direction.y)>.4f?step:0);
   Move(x,y,bounds,viewport,snap);
  }
 }
 void Move(float x,float y,Rect bounds,Rect viewport,bool snapping) {
  var at=Rules.EditorPosition(x,y,bounds.width/viewport.width,bounds.height/viewport.height,snapping);
  plugin.HudCorner.Value="Custom";plugin.CustomX.Value=at.X;plugin.CustomY.Value=at.Y;
 }
 void Reset(){plugin.HudCorner.Value="Original";plugin.MarginX.Value=3;plugin.MarginY.Value=7;}
 static float Scale=>Mathf.Max(.5f,Screen.height/1080f);
 internal void DrawGui() {
  if(!Open)return;
  float s=Scale;
  var style=HudGui.Style(Mathf.RoundToInt(19*s));style.normal.textColor=Color.white;
  var header=new Rect(Screen.width/2f-470*s,12*s,940*s,86*s);HudGui.Panel(header);
  GUI.Label(new Rect(header.x,header.y,header.width,32*s),"HUD layout editor · drag the outlined preview · arrows / movement stick to nudge",style);
  float x=Screen.width/2f-440*s;
  if(HudGui.Button(new Rect(x,48*s,150*s,32*s),"Save · Enter",style))Finish(true);
  if(HudGui.Button(new Rect(x+160*s,48*s,150*s,32*s),"Cancel · Escape",style))Cancel();
  if(HudGui.Button(new Rect(x+320*s,48*s,150*s,32*s),"Reset · R",style))Reset();
  if(HudGui.Button(new Rect(x+480*s,48*s,180*s,32*s),"Snap 5%: "+(snap?"On":"Off")+" · Tab",style))snap=!snap;
  style.fontSize=Mathf.RoundToInt(15*s);GUI.Label(new Rect(x+675*s,48*s,220*s,42*s),"Pad: submit / cancel\nButton 3 reset · 2 snap",style);
  if(plugin.HudBounds is not Rect bounds) {
   var notice=new Rect(Screen.width/2f-280*s,Screen.height/2f-40*s,560*s,80*s);HudGui.Panel(notice);GUI.Label(notice,"Native HUD artwork is unavailable.\nLoad a save and open the editor again.",style);return;
  }
  var rect=new Rect(bounds.xMin,Screen.height-bounds.yMax,bounds.width,bounds.height);
  var colour=GUI.color;GUI.color=new Color(1,.85f,.5f,.9f);
  GUI.DrawTexture(new Rect(rect.x-3,rect.y-3,rect.width+6,2),Texture2D.whiteTexture);
  GUI.DrawTexture(new Rect(rect.x-3,rect.yMax+1,rect.width+6,2),Texture2D.whiteTexture);
  GUI.DrawTexture(new Rect(rect.x-3,rect.y-3,2,rect.height+6),Texture2D.whiteTexture);
  GUI.DrawTexture(new Rect(rect.xMax+1,rect.y-3,2,rect.height+6),Texture2D.whiteTexture);GUI.color=colour;
 }
}
