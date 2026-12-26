using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMProOld;
using UnityEngine;
using Object=UnityEngine.Object;
namespace SilksongCoop.Presentation;
internal sealed class MapPins : IDisposable {
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 sealed class Marker {public GameObject Root=null!;public TextMeshPro Text=null!;}
 readonly Dictionary<string,Marker> markers=new();
 static object? Manager=>HealthClient.Api?.ClientManager.MapManager;
 static bool Showing(object manager)=>manager.GetType().GetField("_displayingIcons",Flags)?.GetValue(manager) is true;
 internal static bool TryOwnPosition(out Vector2 position) {
  position=Vector2.zero;var manager=Manager;if(manager==null||!Showing(manager))return false;
  var method=manager.GetType().GetMethod("TryGetMapPosition",Flags);if(method==null)return false;
  object[] args={Vector2.zero};if(method.Invoke(manager,args) is not true)return false;position=(Vector2)args[0];return true;
 }
 internal void Draw(Plugin plugin) {
  var manager=Manager;var map=GameManager.instance?.gameMap;
  var own=map!=null?typeof(GameMap).GetField("compassIcon",Flags)?.GetValue(map) as GameObject:null;
  if(!plugin.SharedPins.Value||manager==null||!Showing(manager)||map==null||own==null){Hide();return;}
  var keep=new HashSet<string>();
  var source=own.GetComponent<Renderer>();
  float radius=source!=null?source.bounds.size.y/Mathf.Max(.001f,Mathf.Abs(map.transform.lossyScale.y))*.45f:.1f;
  radius=Mathf.Clamp(radius,.04f,1);
  GameMapIsolatedSceneGroup group;var mapKey=map.IsOnIslandMap(out group)?group.name:"Main";
  foreach(var entry in plugin.Coop.AllPins().Take(512)) {
   if(entry.Pin.Scene.StartsWith("@map:")&&(entry.Id==ushort.MaxValue||entry.Pin.Scene!="@map:"+mapKey))continue;
   string key=entry.Id+":"+entry.Pin.Id;keep.Add(key);
   if(!markers.TryGetValue(key,out var marker)||marker.Root==null) {
    var root=new GameObject("HC exploration map pin");root.layer=own.layer;root.transform.SetParent(map.transform,false);
    var text=root.AddComponent<TextMeshPro>();text.richText=false;text.alignment=TextAlignmentOptions.Center;text.enableWordWrapping=false;
    var font=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f=>f.name=="Perpetua-SDF");if(font!=null)text.font=font;
    markers[key]=marker=new Marker{Root=root,Text=text};
   }
   marker.Root.SetActive(true);marker.Root.transform.localPosition=new Vector3(entry.Pin.X,entry.Pin.Y,own.transform.localPosition.z-.01f);
   marker.Root.transform.localRotation=Quaternion.identity;marker.Root.transform.localScale=Vector3.one*radius;
   marker.Text.fontSize=16;marker.Text.text=new[]{"[R]","[!]","[V]"}[entry.Pin.Kind]+"\n"+Rules.CleanText(entry.Name,32)+": "+Rules.CleanText(entry.Pin.Label,48);
   marker.Text.color=plugin.AccessibleColour(entry.Id,Color.white);marker.Text.outlineWidth=.2f;marker.Text.outlineColor=Color.black;
   marker.Text.rectTransform.sizeDelta=new Vector2(50,8);
   var renderer=marker.Text.GetComponent<Renderer>();if(source!=null){renderer.sortingLayerID=source.sortingLayerID;renderer.sortingOrder=source.sortingOrder+3;}
  }
  foreach(var key in markers.Keys.Where(k=>!keep.Contains(k)).ToArray()){Object.Destroy(markers[key].Root);markers.Remove(key);}
 }
 void Hide(){foreach(var marker in markers.Values)if(marker.Root!=null)marker.Root.SetActive(false);}
 internal void Clear(){foreach(var marker in markers.Values)if(marker.Root!=null)Object.Destroy(marker.Root);markers.Clear();}
 public void Dispose()=>Clear();
}
