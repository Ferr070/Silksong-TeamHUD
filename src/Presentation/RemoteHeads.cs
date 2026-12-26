// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BepInEx.Logging;
using UnityEngine;
using Object=UnityEngine.Object;

namespace SilksongCoop.Presentation;

// Adapted from the confirmed TeammateHud 1.2.2 private-material/CPU-mask design.
// The local hero, shared game assets, clothing, ink, alpha and property blocks are never changed.
internal sealed class RemoteHeads : IDisposable {
 sealed class Target {public Renderer Renderer=null!;public tk2dBaseSprite Sprite=null!;public Material Original=null!;public Material? Owned;public int Colour;}
 sealed class Variant {public Texture2D Texture=null!;public float Used;}
 sealed class Atlas : IDisposable {
  public Texture2D Source=null!;public byte[] Pixels=null!;public byte[]? Mask;
  public Task<byte[]>? MaskJob,ColourJob;public int Pending;public float Used;public bool Rejected;
  public readonly CancellationTokenSource Cancel=new();public readonly Dictionary<int,Variant> Variants=new();
  public void Dispose(){Cancel.Cancel();foreach(var v in Variants.Values)if(v.Texture!=null)Object.Destroy(v.Texture);Variants.Clear();Pixels=null!;Mask=null;}
 }
 readonly Dictionary<Renderer,Target> targets=new();readonly Dictionary<Texture2D,Atlas> atlases=new();
 readonly MaterialPropertyBlock properties=new();readonly ManualLogSource log;
 float nextScan,nextError;bool failed;
 public RemoteHeads(ManualLogSource logger){log=logger;}
 static bool Native(tk2dBaseSprite s)=>s!=null&&s.Collection!=null&&s.Collection.spriteCollectionGUID==NativeHornetSignature.Guid;
 static byte[] Read(Texture2D source) {
  var old=RenderTexture.active;bool srgb=GL.sRGBWrite;Texture2D? readable=null;
  var temporary=RenderTexture.GetTemporary(source.width,source.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
  try {
   GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear;Graphics.Blit(source,temporary);RenderTexture.active=temporary;
   readable=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false,false);
   readable.ReadPixels(new Rect(0,0,source.width,source.height),0,0,false);readable.Apply(false,false);return readable.GetRawTextureData();
  } finally {RenderTexture.active=old;GL.sRGBWrite=srgb;if(readable!=null)Object.Destroy(readable);RenderTexture.ReleaseTemporary(temporary);}
 }
 Atlas Get(Target target,Texture2D source) {
  if(atlases.TryGetValue(source,out var existing))return existing;
  // Four signed native atlases. Keep warm data across room/actor recreation,
  // bounded by capacity rather than short absence timers that caused repeated readbacks.
  if(atlases.Count>=4) {
   var oldest=atlases.OrderBy(p=>p.Value.Used).First();
   atlases.Remove(oldest.Key);oldest.Value.Dispose();
  }
  var atlas=new Atlas{Source=source,Used=Time.realtimeSinceStartup};atlases[source]=atlas;
  atlas.Pixels=Read(source);
  if(!NativeHornetSignature.Normalize(atlas.Pixels,source.width,source.height)) {
   atlas.Rejected=true;atlas.Pixels=null!;log.LogWarning("Head colours: unrecognized atlas/readback; original remote appearance retained.");return atlas;
  }
  var frames=new List<HeadFrame>();
  foreach(var d in target.Sprite.Collection.spriteDefinitions) {
   if(d==null||d.material==null||d.material.mainTexture!=source||d.uvs==null||d.uvs.Length<4)continue;
   float x0=d.uvs.Min(v=>v.x),x1=d.uvs.Max(v=>v.x),y0=d.uvs.Min(v=>v.y),y1=d.uvs.Max(v=>v.y);
   int x=Mathf.RoundToInt(x0*source.width),y=Mathf.RoundToInt(y0*source.height);
   frames.Add(new HeadFrame(x,y,Mathf.RoundToInt(x1*source.width)-x,Mathf.RoundToInt(y1*source.height)-y,HeadPixels.HeadWithoutCloak(d.name)));
  }
  byte[] pixels=atlas.Pixels;int width=source.width,height=source.height;var token=atlas.Cancel.Token;
  atlas.MaskJob=Task.Run(()=>HeadPixels.BuildMask(pixels,width,height,frames.ToArray(),token),token);return atlas;
 }
 static void Restore(Target t) {
  if(t.Owned==null)return;
  if(t.Renderer!=null&&t.Renderer.sharedMaterial==t.Owned)t.Renderer.sharedMaterial=t.Sprite!=null&&t.Sprite.GetCurrentSpriteDef()?.material!=null?t.Sprite.GetCurrentSpriteDef().material:t.Original;
  Object.Destroy(t.Owned);t.Owned=null;
 }
 void Complete(Atlas a) {
  if(a.MaskJob is {IsCompleted:true}){a.Mask=a.MaskJob.GetAwaiter().GetResult();a.MaskJob=null;log.LogInfo("Native Hornet head mask prepared.");}
  if(a.ColourJob is {IsCompleted:true}) {
   byte[] pixels=a.ColourJob.GetAwaiter().GetResult();a.ColourJob=null;
   var texture=new Texture2D(a.Source.width,a.Source.height,TextureFormat.RGBA32,false,false){name="HC remote head "+a.Pending,filterMode=a.Source.filterMode,wrapMode=a.Source.wrapMode};
   texture.LoadRawTextureData(pixels);texture.Apply(false,true);a.Variants[a.Pending]=new Variant{Texture=texture,Used=Time.realtimeSinceStartup};
  }
 }
 public void Update(Plugin plugin) {
  if(!plugin.HeadsEnabled.Value){Clear();failed=false;return;}if(failed)return;
  try {
   float now=Time.realtimeSinceStartup;
   foreach(var a in atlases.Values)if(!a.Rejected)Complete(a);
   if(now>=nextScan) {
    nextScan=now+0.25f;var found=new HashSet<Renderer>();
    foreach(var peer in plugin.Peers()) {
     var player=peer.Player;var actor=player.PlayerObject;var p=peer.Packet;
     if(actor==null||actor==HeroController.instance?.gameObject||!player.IsInLocalScene||player.Skin.Length!=0||p==null||!Rules.IsFresh(p.ColourKnown,peer.Age))continue;
     var sprite=actor.GetComponent<tk2dBaseSprite>();if(sprite==null||!Native(sprite))continue;
     var renderer=sprite.GetComponent<Renderer>();if(renderer==null)continue;found.Add(renderer);
     if(!targets.TryGetValue(renderer,out var target))targets[renderer]=target=new Target{Renderer=renderer,Sprite=sprite,Original=renderer.sharedMaterial};
     var colour=plugin.AccessibleColour(player.Id,new Color(p.Red,p.Green,p.ColourBlue,1));
     target.Colour=Mathf.RoundToInt(colour.r*255)|(Mathf.RoundToInt(colour.g*255)<<8)|(Mathf.RoundToInt(colour.b*255)<<16);
    }
    foreach(var r in targets.Keys.Where(r=>r==null||!found.Contains(r)).ToArray()){Restore(targets[r]);targets.Remove(r);}
   }
   foreach(var target in targets.Values) {
    var renderer=target.Renderer;var sprite=target.Sprite;if(renderer==null||sprite==null)continue;
    var current=renderer.sharedMaterial;
    if(current!=target.Owned&&current!=target.Original){Restore(target);target.Original=current;}
    if(!Native(sprite)||target.Original==null){Restore(target);continue;}
    var source=target.Original.mainTexture as Texture2D;renderer.GetPropertyBlock(properties);
    if(source==null||source.width!=4096||source.height!=4096||properties.GetTexture("_MainTex")!=null){Restore(target);continue;}
    var atlas=Get(target,source);atlas.Used=now;if(atlas.Rejected){Restore(target);continue;}
    if(!atlas.Variants.TryGetValue(target.Colour,out var variant)) {
     Restore(target);
     if(atlas.Mask!=null&&atlas.ColourJob==null) {
      int colour=target.Colour;atlas.Pending=colour;byte[] pixels=atlas.Pixels,mask=atlas.Mask;var token=atlas.Cancel.Token;
      atlas.ColourJob=Task.Run(()=>HeadPixels.Tint(pixels,mask,(byte)colour,(byte)(colour>>8),(byte)(colour>>16),token),token);
     }
     continue;
    }
    variant.Used=now;
    if(target.Owned==null)target.Owned=new Material(target.Original){name="HC private Hornet head"};
    target.Owned.mainTexture=variant.Texture;renderer.sharedMaterial=target.Owned;
   }
   foreach(var texture in atlases.Keys.Where(t=>t==null).ToArray()){atlases[texture].Dispose();atlases.Remove(texture);}
   // Bound user-driven colour changes, but retain the two-player variants during exploration.
   foreach(var atlas in atlases.Values)while(atlas.Variants.Count>Math.Max(2,targets.Count+1)) {
    var oldest=atlas.Variants.OrderBy(p=>p.Value.Used).First();
    Object.Destroy(oldest.Value.Texture);atlas.Variants.Remove(oldest.Key);
   }
  } catch(Exception error){Clear();failed=true;if(Time.realtimeSinceStartup>=nextError){nextError=Time.realtimeSinceStartup+10;log.LogError("Head colours restored safely: "+error);}}
 }
 public void Clear(){foreach(var t in targets.Values)Restore(t);targets.Clear();foreach(var a in atlases.Values)a.Dispose();atlases.Clear();nextScan=0;failed=false;}
 public void Dispose()=>Clear();
}
