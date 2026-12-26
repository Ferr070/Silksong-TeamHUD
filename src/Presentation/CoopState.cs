using System;
using System.Collections.Generic;
using System.Linq;

namespace SilksongCoop.Presentation;

[Serializable] public sealed class ExplorationPin {
 public ulong Id;
 public byte Kind;
 public string Scene="",Label="";
 public float X,Y;
 public bool Valid()=>Id!=0&&Kind<3&&Scene!=null&&Scene.Length>0&&Scene.Length<=128&&Label!=null&&Label.Length<=48&&
  !float.IsNaN(X)&&!float.IsInfinity(X)&&Math.Abs(X)<=10000&&!float.IsNaN(Y)&&!float.IsInfinity(Y)&&Math.Abs(Y)<=10000;
}
public sealed class ReadyAnswer {public ulong Token;public bool Accepted;}
public sealed class ReadyRequest {
 public ushort Owner;public ulong Connection,Token;public uint Sequence;public double Expires;
}
public sealed class ReadyState {
 readonly Dictionary<ushort,ReadyRequest> requests=new();
 public void Observe(HealthPacket p,double now) {
  if(p.ReadyToken==0||!p.Valid())return;
  double expires=now+Math.Max(0,20-p.ReadyAge-p.TransitAge);if(expires<=now)return;
  if(requests.TryGetValue(p.Player,out var old)) {
   if(old.Connection>p.Connection)return;
   if(old.Connection==p.Connection&&old.Token==p.ReadyToken){old.Expires=Math.Min(old.Expires,expires);if(Rules.IsNewer(p.Sequence,old.Sequence))old.Sequence=p.Sequence;return;}
   if(old.Connection==p.Connection&&!Rules.IsNewer(p.Sequence,old.Sequence))return;
  }
  if(requests.Count<128||requests.ContainsKey(p.Player))requests[p.Player]=new ReadyRequest{Owner=p.Player,Connection=p.Connection,Token=p.ReadyToken,Sequence=p.Sequence,Expires=expires};
 }
 public ReadyRequest[] Active(double now)=>requests.Values.Where(r=>r.Expires>now).OrderBy(r=>r.Owner).ToArray();
 public void Remove(ushort id)=>requests.Remove(id);
 public void Clear()=>requests.Clear();
}
public sealed class SessionCounts {
 public int Deaths,Downed,Recoveries;
 public OwnerStatus Last=OwnerStatus.Unavailable;
 public void Observe(OwnerStatus status) {
  if(status!=OwnerStatus.Alive&&status!=OwnerStatus.Downed&&status!=OwnerStatus.Dead)return;
  if(Last!=OwnerStatus.Unavailable&&Last!=status) {
   if(status==OwnerStatus.Dead)Deaths++;
   if(status==OwnerStatus.Downed)Downed++;
   if(Last==OwnerStatus.Downed&&status==OwnerStatus.Alive)Recoveries++;
  }
  Last=status;
 }
}
