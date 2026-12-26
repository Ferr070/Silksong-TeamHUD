using System;
using System.Collections.Generic;

namespace SilksongCoop.Presentation;

public sealed class PingMark {
 public ulong Connection;
 public uint Sequence;
 public byte Kind;
 public string Scene="";
 public float X,Y;
 public double Expires;
}
// Tracks event identity separately from snapshot sequence: heartbeats cannot replay
// or extend a marker, and a reused player ID starts a new connection generation.
public sealed class PingState {
 readonly Dictionary<ushort,PingMark> marks=new();
 public void Accept(HealthPacket p,double now) {
  if(!p.PingKnown||!p.Valid())return;
  double expires=now+Math.Max(0,6-p.PingAge-p.TransitAge);
  if(expires<=now)return;
  if(marks.TryGetValue(p.Player,out var old)) {
   if(p.Connection==old.Connection&&p.PingSequence==old.Sequence){old.Expires=Math.Min(old.Expires,expires);return;}
   if(!Rules.AcceptStream(p.Connection,p.PingSequence,old.Connection,old.Sequence))return;
  } else if(marks.Count>=128)return;
  marks[p.Player]=new PingMark{Connection=p.Connection,Sequence=p.PingSequence,Kind=p.PingKind,Scene=p.PingScene,X=p.PingX,Y=p.PingY,Expires=expires};
 }
 public PingMark? Active(ushort id,string scene,double now)=>marks.TryGetValue(id,out var mark)&&mark.Scene==scene&&mark.Expires>now?mark:null;
 public void Remove(ushort id)=>marks.Remove(id);
 public void Clear()=>marks.Clear();
}
