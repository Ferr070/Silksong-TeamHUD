using System;
using InControl;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SilksongCoop.Presentation;

internal static class HudInput {
 internal static Vector2 Direction() {
  var module=EventSystem.current?.currentInputModule as HollowKnightInputModule;
  var move=module?.MoveAction??InputHandler.Instance?.inputActions?.MoveVector;
  return move==null?Vector2.zero:new Vector2(move.X,move.Y);
 }
 internal static bool Held(KeyCode key)=>key!=KeyCode.None&&Input.GetKey(key);
 internal static bool Down(KeyCode key)=>key!=KeyCode.None&&Input.GetKeyDown(key);
 internal static bool Typing=>HealthClient.Api?.UiManager.ChatBox.IsOpen==true||EventSystem.current?.currentSelectedGameObject?.GetComponent<InputField>()?.isFocused==true;
}

internal sealed class CommunicationWheel {
 internal bool Open;
 int selected=-1;
 Vector2 lastMouse;
 bool mouseMode;
 internal void Cancel(){Open=false;selected=-1;}
 internal bool Update(Plugin plugin) {
  if(!Application.isFocused||!plugin.WheelEnabled.Value||!plugin.PingsEnabled.Value||!PartyOverlay.Visible||plugin.InputOverlayOpen||HudInput.Typing){Cancel();return false;}
  var ui=EventSystem.current?.currentSelectedGameObject;
  if(!Open&&ui!=null&&ui.activeInHierarchy&&ui.GetComponentInParent<Selectable>()!=null)return false;
  bool held=HudInput.Held(plugin.WheelKey.Value)||HudInput.Held(plugin.WheelPadKey.Value);
  if(!Open) {
   if(!HudInput.Down(plugin.WheelKey.Value)&&!HudInput.Down(plugin.WheelPadKey.Value))return false;
   var owner=new HealthPacket();OwnerProbe.Capture(owner);if(owner.Status!=OwnerStatus.Alive)return false;
   Open=true;selected=-1;lastMouse=Input.mousePosition;mouseMode=false;
  }
  if(Input.GetKeyDown(KeyCode.Escape)){Cancel();return false;}
  Vector2 mouse=Input.mousePosition;
  var direction=HudInput.Direction();
  if(direction.sqrMagnitude>.15f){mouseMode=false;selected=Rules.WheelSector(direction.x,direction.y);}
  if((mouse-lastMouse).sqrMagnitude>4)mouseMode=true;
  lastMouse=mouse;
  if(mouseMode){var delta=mouse-new Vector2(Screen.width/2f,Screen.height/2f);selected=Rules.WheelSector(delta.x,delta.y,42*Scale);}
  else if(direction.sqrMagnitude<=.15f)selected=-1;
  if(held)return false;
  int choice=selected;Cancel();return choice>=0&&plugin.SendWheel((byte)choice);
 }
 static float Scale=>Mathf.Max(.5f,Screen.height/1080f);
 internal void DrawGui(Plugin plugin) {
  if(!Open)return;
  float scale=Scale,cx=Screen.width/2f,cy=Screen.height/2f;
  var style=HudGui.Style(Mathf.RoundToInt(21*scale));
  for(int i=0;i<8;i++) {
   float angle=i*Mathf.PI/4;
   var at=new Rect(cx+Mathf.Sin(angle)*255*scale-88*scale,cy-Mathf.Cos(angle)*220*scale-30*scale,176*scale,60*scale);
   style.normal.textColor=i==selected?new Color(1,.87f,.63f):Color.white;
   HudGui.Panel(at,i==selected);GUI.Label(at,PingOverlay.Meanings[i],style);
  }
  style.normal.textColor=new Color(1,.87f,.63f);
  GUI.Label(new Rect(cx-110*scale,cy-45*scale,220*scale,90*scale),selected<0?"Move to choose\nCenter cancels":PingOverlay.Meanings[selected]+"\nRelease to send",style);
  style.fontSize=Mathf.RoundToInt(17*scale);style.normal.textColor=Color.white;
  GUI.Label(new Rect(cx-350*scale,cy+265*scale,700*scale,65*scale),"Hold "+plugin.WheelKey.Value+" / "+plugin.WheelPadKey.Value+" · mouse or movement stick\nGameplay continues · Escape cancels",style);
 }
}
