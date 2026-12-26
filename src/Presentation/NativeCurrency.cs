using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMProOld;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

// Currency is owner-authored, read-only state. Reuse only native icon definitions;
// no native currency counter/controller/FSM is cloned or driven.
internal sealed class NativeCurrency : IDisposable {
 sealed class Item {public TextMeshPro Text=null!;public tk2dSprite Icon=null!;}
 sealed class Row {public GameObject Root=null!;public Item[] Items=null!;}
 readonly Dictionary<ushort,Row> rows=new();
 readonly Dictionary<int,Material> materials=new();
 Row Create(ushort id,int layer) {
  var root=new GameObject("HC teammate currency "+id);root.layer=layer;root.transform.SetParent(Plugin.Instance!.transform,false);
  var font=Resources.FindObjectsOfTypeAll<TMP_FontAsset>().FirstOrDefault(f=>f.name=="Perpetua-SDF");
  var items=new Item[2];
  for(int i=0;i<2;i++) {
   var go=new GameObject(i==0?"Rosaries":"Shell Shards");go.layer=layer;go.transform.SetParent(root.transform,false);
   var label=go.AddComponent<TextMeshPro>();label.richText=false;label.alignment=TextAlignmentOptions.Right;label.enableWordWrapping=false;
   label.rectTransform.pivot=new Vector2(1,0.5f);label.color=new Color(1,1,1,0.7f);if(font!=null)label.font=font;
   var icon=new GameObject("Native currency icon");icon.layer=layer;icon.transform.SetParent(root.transform,false);
   items[i]=new Item{Text=label,Icon=icon.AddComponent<tk2dSprite>()};
  }
  return new Row{Root=root,Items=items};
 }
 Material Private(Material original) {
  int key=original.GetInstanceID();if(materials.TryGetValue(key,out var material)&&material!=null)return material;
  material=new Material(original){name="HC currency private "+original.name};
  if(material.HasProperty("_FlashAmount"))material.SetFloat("_FlashAmount",0);
  if(material.HasProperty("_Color"))material.SetColor("_Color",Color.white);
  materials[key]=material;return material;
 }
 public float Draw(ushort id,HealthPacket? packet,float age,float rosaryAge,float shardAge,Vector3 target,float scale,tk2dBaseSprite native,Plugin plugin,Transform group) {
  bool fresh=packet!=null&&Rules.IsFresh(true,age),known=fresh&&packet!.CurrencyKnown;
  bool[] show={Rules.CurrencyVisible(plugin.RosariesEnabled.Value,plugin.CurrencyDisplay.Value,known,age,rosaryAge),
   Rules.CurrencyVisible(plugin.ShardsEnabled.Value,plugin.CurrencyDisplay.Value,known,age,shardAge)};
  if(!fresh||!show.Any(x=>x)){Hide(id);return 0;}
  if(!rows.TryGetValue(id,out var row))rows[id]=row=Create(id,native.gameObject.layer);
  row.Root.transform.SetParent(group,false);row.Root.transform.localPosition=Vector3.zero;
  row.Root.SetActive(true);
  var camera=GameCameras.instance.hudCamera;float units=camera.orthographicSize*2/Screen.height;
  float factor=Screen.height/1080f*scale;
  var anchor=camera.WorldToScreenPoint(target);float right=anchor.x;
  var source=native.GetComponent<Renderer>();
  for(int i=1;i>=0;i--) {
   var item=row.Items[i];item.Text.gameObject.SetActive(show[i]);item.Icon.gameObject.SetActive(false);if(!show[i])continue;
   // Coin frame 0000 is a one-pixel appear placeholder, not the visible icon.
   string iconName=i==0?"HUD_coin_v020003":"shell_shard_icon0000";
   int spriteId=native.Collection.GetSpriteIdByName(iconName,-1);bool iconKnown=spriteId>=0;
   string name=i==0?"Rosaries":"Shell Shards";
   int count=i==0?packet!.Rosaries:packet!.ShellShards;
   var text=item.Text;text.text=known?(iconKnown?"":name+" ")+count.ToString("N0",CultureInfo.InvariantCulture):name+" unavailable";
   text.color=new Color(1,1,1,plugin.HighContrast.Value?1:.7f);text.outlineWidth=plugin.HighContrast.Value?.2f:0;text.outlineColor=Color.black;
   text.fontSize=17*factor;
   var preferred=text.GetPreferredValues(text.text);text.rectTransform.sizeDelta=new Vector2(Mathf.Max(1,preferred.x+1),Mathf.Max(1,preferred.y+1));
   text.transform.position=camera.ScreenToWorldPoint(new Vector3(right,anchor.y,anchor.z));
   text.transform.rotation=camera.transform.rotation;text.transform.localScale=Vector3.one*(units*10);
   var renderer=text.GetComponent<Renderer>();renderer.sortingLayerID=source.sortingLayerID;renderer.sortingOrder=210;
   right-=preferred.x*10+8*factor;
   if(iconKnown&&known) {
    var icon=item.Icon;icon.gameObject.SetActive(true);NativeVisual.SetSprite(icon,native.Collection,spriteId);icon.scale=Vector3.one;icon.color=new Color(1,1,1,0.8f);
    var definition=icon.GetCurrentSpriteDef();var bounds=new Bounds(definition.positions[0],Vector3.zero);foreach(var v in definition.positions)bounds.Encapsulate(v);
    float size=22*factor*units/Mathf.Max(0.01f,bounds.size.y);
    icon.transform.rotation=camera.transform.rotation;icon.transform.localScale=Vector3.one*size;
    icon.transform.position=camera.ScreenToWorldPoint(new Vector3(right-11*factor,anchor.y,anchor.z))-camera.transform.rotation*(bounds.center*size);
    var r=icon.GetComponent<Renderer>();r.sharedMaterial=Private(definition.material);r.sortingLayerID=source.sortingLayerID;r.sortingOrder=210;

    right-=22*factor;
   }
   right-=18*factor;
  }
  return 32*factor*units;
 }
 public void Hide(ushort id){if(rows.TryGetValue(id,out var row))row.Root.SetActive(false);}
 public void HideAll(){foreach(var row in rows.Values)row.Root.SetActive(false);}
 public void Retain(HashSet<ushort> ids){foreach(var id in rows.Keys.Where(id=>!ids.Contains(id)).ToArray()){Object.Destroy(rows[id].Root);rows.Remove(id);}}
 public void Clear(){foreach(var row in rows.Values)Object.Destroy(row.Root);rows.Clear();}
 public void Dispose(){Clear();foreach(var m in materials.Values)if(m!=null)Object.Destroy(m);materials.Clear();}
}
