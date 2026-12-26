using System;
using System.Linq;
using UnityEngine;

namespace SilksongCoop.Presentation;
internal static class HudGui {
 static Font? font;
 internal static GUIStyle Style(int size) {
  if(font==null)font=Resources.FindObjectsOfTypeAll<Font>().FirstOrDefault(f=>f.name.IndexOf("Perpetua",StringComparison.OrdinalIgnoreCase)>=0);
  return new GUIStyle(GUI.skin.label){font=font??GUI.skin.font,fontSize=size,alignment=TextAnchor.MiddleCenter,wordWrap=true};
 }
 internal static void Panel(Rect rect,bool selected=false) {
  var old=GUI.color;
  GUI.color=selected?new Color(.8f,.68f,.43f,.95f):new Color(.42f,.4f,.34f,.9f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
  GUI.color=new Color(.025f,.022f,.02f,.97f);GUI.DrawTexture(new Rect(rect.x+1,rect.y+1,rect.width-2,rect.height-2),Texture2D.whiteTexture);GUI.color=old;
 }
 internal static bool Button(Rect rect,string text,GUIStyle style) {
  bool hovered=rect.Contains(Event.current.mousePosition);Panel(rect,hovered);
  var button=new GUIStyle(style);button.normal.textColor=hovered?new Color(1,.87f,.63f):Color.white;
  return GUI.Button(rect,text,button);
 }
}
