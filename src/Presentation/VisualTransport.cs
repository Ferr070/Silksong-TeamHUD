using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using SSMP.Networking.Packet;

namespace SilksongCoop.Presentation;

// Small application fragments over the supported update API. Never invoke the SSMP
// >64 KiB chunk API for a small snapshot, or send a multi-kilobyte update record.
public sealed class VisualFragment : IPacketData {
 public const int PayloadLimit=512, PackedLimit=8192, RawLimit=32768;
 public ushort Player,Total,RawLength,AgeMilliseconds;
 public ulong Connection;
 public uint Sequence;
 public byte Index,Count;
 public byte[] Data=Array.Empty<byte>();
 public bool IsReliable=>false;
 public bool DropReliableDataIfNewerExists=>true;
 public bool Valid()=>Count>0&&Count<=16&&Index<Count&&Total>0&&Total<=PackedLimit&&RawLength>0&&RawLength<=RawLimit&&
  Count==(Total+PayloadLimit-1)/PayloadLimit&&Data!=null&&Data.Length==Math.Min(PayloadLimit,Total-Index*PayloadLimit)&&AgeMilliseconds<=3000;
 public void WriteData(IPacket packet) {
  if(!Valid())throw new FormatException("Invalid visual fragment");
  packet.Write(Player);packet.Write(Connection);packet.Write(Sequence);packet.Write(Index);packet.Write(Count);
  packet.Write(Total);packet.Write(RawLength);packet.Write(AgeMilliseconds);packet.Write(Data);
 }
 public void ReadData(IPacket packet) {
  Player=packet.ReadUShort();Connection=packet.ReadULong();Sequence=packet.ReadUInt();Index=packet.ReadByte();Count=packet.ReadByte();
  Total=packet.ReadUShort();RawLength=packet.ReadUShort();AgeMilliseconds=packet.ReadUShort();
  int size=Math.Min(PayloadLimit,Total-Index*PayloadLimit);
  if(size<1||size>PayloadLimit)throw new FormatException("Invalid fragment length");
  Data=packet.ReadBytes(size);if(!Valid())throw new FormatException("Invalid visual fragment");
 }
}

public static class SnapshotCodec {
 static readonly Type PacketType=typeof(IPacket).Assembly.GetType("SSMP.Networking.Packet.Packet",true)!;
 static readonly MethodInfo BytesMethod=PacketType.GetMethod("ToArray")!;
 internal static double Now=>System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
 public static byte[] Serialize(HealthPacket health) {
  if(!health.Valid())throw new FormatException("Invalid owner snapshot");
  var packet=(IPacket)Activator.CreateInstance(PacketType)!;health.WriteData(packet);
  var bytes=(byte[])BytesMethod.Invoke(packet,null)!;
  if(bytes.Length>VisualFragment.RawLimit)throw new FormatException("Snapshot exceeds raw budget");return bytes;
 }
 public static VisualFragment[] Encode(HealthPacket health) {
  byte[] raw=Serialize(health);using var output=new MemoryStream();
  using(var stream=new DeflateStream(output,CompressionLevel.Fastest,true))stream.Write(raw,0,raw.Length);
  byte[] compressed=output.ToArray();if(compressed.Length>VisualFragment.PackedLimit)throw new FormatException("Snapshot exceeds compressed budget");
  int count=(compressed.Length+VisualFragment.PayloadLimit-1)/VisualFragment.PayloadLimit;var result=new VisualFragment[count];
  for(int i=0;i<count;i++) {
   int size=Math.Min(VisualFragment.PayloadLimit,compressed.Length-i*VisualFragment.PayloadLimit);var data=new byte[size];Array.Copy(compressed,i*VisualFragment.PayloadLimit,data,0,size);
   result[i]=new VisualFragment{Player=health.Player,Connection=health.Connection,Sequence=health.Sequence,Index=(byte)i,Count=(byte)count,Total=(ushort)compressed.Length,RawLength=(ushort)raw.Length,Data=data};
  }
  return result;
 }
 internal static HealthPacket Decode(byte[] compressed,int rawLength) {
  using var input=new MemoryStream(compressed,false);using var deflate=new DeflateStream(input,CompressionMode.Decompress);
  var raw=new byte[rawLength];int total=0;
  while(total<raw.Length){int read=deflate.Read(raw,total,raw.Length-total);if(read==0)throw new FormatException("Truncated visual snapshot");total+=read;}
  if(deflate.ReadByte()!=-1)throw new FormatException("Expanded visual snapshot exceeds declared length");
  var packet=(IPacket)Activator.CreateInstance(PacketType,new object[]{raw})!;var health=new HealthPacket();health.ReadData(packet);return health;
 }
}

public sealed class VisualAssembler {
 VisualFragment? first;
 byte[]? bytes;
 bool[]? seen;
 int received;
 double started,ageOrigin;
 ulong completedConnection;
 uint completedSequence;
 bool completed;
 public HealthPacket? Accept(VisualFragment fragment,double now) {
  if(!fragment.Valid())return null;
  if(completed&&!Rules.AcceptStream(fragment.Connection,fragment.Sequence,completedConnection,completedSequence))return null;
  if(first!=null&&(fragment.Connection!=first.Connection||fragment.Sequence!=first.Sequence)) {
   if(!Rules.AcceptStream(fragment.Connection,fragment.Sequence,first.Connection,first.Sequence))return null;first=null;
  }
  if(first!=null&&now-started>2.5){first=null;bytes=null;seen=null;return null;}
  if(first==null) {
   first=fragment;bytes=new byte[fragment.Total];seen=new bool[fragment.Count];received=0;started=now;ageOrigin=now-fragment.AgeMilliseconds/1000.0;
  }
  if(fragment.Player!=first.Player||fragment.Total!=first.Total||fragment.RawLength!=first.RawLength||fragment.Count!=first.Count)return null;
  ageOrigin=Math.Min(ageOrigin,now-fragment.AgeMilliseconds/1000.0);
  if(seen![fragment.Index])return null;
  Array.Copy(fragment.Data,0,bytes!,fragment.Index*VisualFragment.PayloadLimit,fragment.Data.Length);seen[fragment.Index]=true;received++;
  if(received!=first.Count)return null;
  var header=first;var buffer=bytes!;first=null;bytes=null;seen=null;
  try {
   var health=SnapshotCodec.Decode(buffer,header.RawLength);
   if(health.Player!=header.Player||health.Sequence!=header.Sequence||health.Connection!=header.Connection)return null;
   health.TransitAge=(float)Math.Max(0,now-ageOrigin);
   if(health.TransitAge>3)return null;
   completed=true;completedConnection=health.Connection;completedSequence=health.Sequence;return health;
  } catch(Exception e) when(e is FormatException||e is InvalidDataException||e is EndOfStreamException){return null;}
 }
}

// At most one active and one latest snapshot per source. Only one fragment is put
// into the update channel per 100 ms, preventing unsent fragments being overwritten.
public sealed class VisualOutbox {
 VisualFragment[]? active,pending;
 double activeAt,pendingAt,activeBase,pendingBase,lastSend=double.NegativeInfinity;
 int index;
 public void Submit(HealthPacket health,double now) {pending=SnapshotCodec.Encode(health);pendingAt=now;pendingBase=health.TransitAge;}
 public VisualFragment? Take(double now) {
  if(now-lastSend<0.1-0.000001)return null;
  if(active!=null&&now-activeAt+activeBase>2.5){active=null;index=0;}
  if(active==null||index>=active.Length){active=pending;activeAt=pendingAt;activeBase=pendingBase;pending=null;index=0;}
  if(active==null)return null;
  double age=now-activeAt+activeBase;if(age>2.5){active=null;return null;}
  var next=active[index++];next.AgeMilliseconds=(ushort)Math.Min(3000,Math.Max(0,age*1000));lastSend=now;return next;
 }
}

public sealed class VisualRelayQueue {
 readonly Dictionary<ushort,VisualOutbox> sources=new();
 int cursor;
 double lastSend=double.NegativeInfinity;
 public void Submit(HealthPacket health,double now) {if(!sources.TryGetValue(health.Player,out var box))sources[health.Player]=box=new VisualOutbox();box.Submit(health,now);}
 public void Remove(ushort owner)=>sources.Remove(owner);
 public VisualFragment? Take(double now) {
  if(sources.Count==0||now-lastSend<0.1-0.000001)return null;
  var owners=sources.Keys.OrderBy(id=>id).ToArray();
  for(int i=0;i<owners.Length;i++){int at=(cursor+i)%owners.Length;var fragment=sources[owners[at]].Take(now);if(fragment==null)continue;cursor=(at+1)%owners.Length;lastSend=now;return fragment;}return null;
 }
}
