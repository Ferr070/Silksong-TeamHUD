using System;
using UnityEngine;
using TMProOld;

namespace SilksongCoop.Presentation;

internal static class NativeVisual {
 static readonly System.Collections.Generic.List<Collider> Colliders=new();
 static readonly System.Collections.Generic.List<Collider2D> Colliders2D=new();
 internal static void SetSprite(tk2dSprite sprite,tk2dSpriteCollectionData collection,int id) {
  if(sprite.Collection==collection&&sprite.spriteId==id)return;
  sprite.SetSprite(collection,id);
  Colliders.Clear();sprite.GetComponents(Colliders);foreach(var c in Colliders)c.enabled=false;
  Colliders2D.Clear();sprite.GetComponents(Colliders2D);foreach(var c in Colliders2D)c.enabled=false;
 }
 internal static void Outline(TextMeshPro text,float width,Color colour) {
  if(text.outlineWidth!=width)text.outlineWidth=width;
  if(text.outlineColor!=colour)text.outlineColor=colour;
 }
 internal static readonly string[] ShaderNames={"_Arc1","_Arc2","_Angle","_EdgeFade","_FlashAmount"};
 static readonly MaterialPropertyBlock Block=new();
 internal static string Path(Transform t,Transform root) {
  string path=t.name;while(t.parent!=null&&t.parent!=root){t=t.parent;path=t.name+"/"+path;}return path;
 }
 internal static bool Active(Transform t,Transform root) {
  while(t!=root){if(!t.gameObject.activeSelf)return false;t=t.parent;if(t==null)return false;}return true;
 }
 internal static LayerState? Capture(Transform t,Renderer renderer,Transform origin,Vector3 anchor,byte kind) {
  var basis=origin.lossyScale;if(Math.Abs(basis.x)<0.0001f||Math.Abs(basis.y)<0.0001f||Math.Abs(basis.z)<0.0001f)return null;
  var pos=origin.InverseTransformPoint(t.position)-anchor;
  var rot=Quaternion.Inverse(origin.rotation)*t.rotation;var scale=t.lossyScale;
  Color colour;Vector3 nativeScale=Vector3.one;string collection,sprite;
  var layer=new LayerState{Kind=kind};
  if(kind==2) {
   var s=(SpriteRenderer)renderer;if(s.sprite==null)return null;
   collection=s.sprite.texture.name;sprite=s.sprite.name;colour=s.color;
   nativeScale=new Vector3(s.flipX?-1:1,s.flipY?-1:1,1);
  } else {
   var s=t.GetComponent<tk2dBaseSprite>();if(s==null||s.Collection==null||s.GetCurrentSpriteDef()==null)return null;
   collection=s.Collection.spriteCollectionName;sprite=s.GetCurrentSpriteDef().name;colour=s.color;nativeScale=s.scale;
   var anim=t.GetComponent<tk2dSpriteAnimator>();
   if(anim!=null&&anim.Playing&&anim.CurrentClip!=null){layer.Clip=anim.CurrentClip.name;layer.Frame=anim.CurrentFrame;layer.ClipTime=anim.ClipTimeSeconds;layer.Fps=anim.ClipFps>0?anim.ClipFps:anim.CurrentClip.fps;}
  }
  layer.Collection=collection;layer.Sprite=sprite;layer.Sort=renderer.sortingOrder;
  layer.Values=new[]{pos.x,pos.y,pos.z,rot.x,rot.y,rot.z,rot.w,scale.x/basis.x*nativeScale.x,scale.y/basis.y*nativeScale.y,scale.z/basis.z*nativeScale.z,colour.r,colour.g,colour.b,colour.a,0f,0f,0f};
  renderer.GetPropertyBlock(Block);
  for(int i=0;i<ShaderNames.Length;i++) {
   string property=ShaderNames[i];int id=Shader.PropertyToID(property);
   if(Block.HasFloat(id)){layer.ShaderMask|=(byte)(1<<i);layer.ShaderValues[i]=Block.GetFloat(id);}
   else if(renderer.sharedMaterial!=null&&renderer.sharedMaterial.HasProperty(id)){layer.ShaderMask|=(byte)(1<<i);layer.ShaderValues[i]=renderer.sharedMaterial.GetFloat(id);}
  }
  return layer;
 }
}
