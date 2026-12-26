using System;
using SSMP.Api.Client;
using SSMP.Api.Server;
using SSMP.Api.Client.Networking;
using SSMP.Networking.Packet;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace SilksongCoop.Presentation;

public enum Channel : byte { Health }
public enum OwnerStatus : byte { Unavailable, Alive, Downed, Dead, Loading, Paused, Spectating }

// Cosmetic snapshots travel exclusively through SSMP's versioned addon channel.
// No base-game or SSMP packets are extended. The server stamps the actual sender ID.
public sealed class HealthPacket : IPacketData {
 public ushort Player;
 public uint Sequence;
 public ulong Connection;
 public float TransitAge; // Receiver-only age, carried by fragment headers on relay.
 public bool Known;
 public int Current, Maximum, Blue;
 public OwnerStatus Status;
 public bool SilkKnown,PositionKnown,ColourKnown;
 public int Silk,SilkMaximum;
 public bool CurrencyKnown;
 public int Rosaries,ShellShards;
 public bool PingKnown;
 public uint PingSequence;
 public float PingAge,PingX,PingY;
 public string PingScene="";
 public byte PingKind;
 public bool LoadoutKnown;
 public string Crest="";
 public string[] Tools=Array.Empty<string>();
 public ulong ReadyToken;
 public float ReadyAge;
 public ReadyAnswer[] ReadyAnswers=Array.Empty<ReadyAnswer>();
 public ExplorationPin[] Pins=Array.Empty<ExplorationPin>();
 public string Scene="";
 public float X,Y,Red=1,Green=1,ColourBlue=1;
 public LayerState[] Layers=Array.Empty<LayerState>();
 public bool IsReliable=>false;
 public bool DropReliableDataIfNewerExists=>true;
 public void WriteData(IPacket p) {
  p.Write(Player);p.Write(Sequence);p.Write(Known);p.Write(Current);p.Write(Maximum);p.Write(Blue);
  p.Write(Connection);p.Write((byte)Status);p.Write(SilkKnown);p.Write(Silk);p.Write(SilkMaximum);
  p.Write(PositionKnown);p.Write(Scene);p.Write(X);p.Write(Y);
  p.Write(ColourKnown);p.Write(Red);p.Write(Green);p.Write(ColourBlue);
  p.Write(CurrencyKnown);p.Write(Rosaries);p.Write(ShellShards);
  p.Write(PingKnown);p.Write(PingSequence);p.Write(PingAge);p.Write(PingX);p.Write(PingY);p.Write(PingScene);
  p.Write(PingKind);p.Write(LoadoutKnown);p.Write(Crest);p.Write((byte)Tools.Length);foreach(var tool in Tools)p.Write(tool);
  p.Write(ReadyToken);p.Write(ReadyAge);p.Write((byte)ReadyAnswers.Length);foreach(var answer in ReadyAnswers){p.Write(answer.Token);p.Write(answer.Accepted);}
  p.Write((byte)Pins.Length);foreach(var pin in Pins){p.Write(pin.Id);p.Write(pin.Kind);p.Write(pin.Scene);p.Write(pin.Label);p.Write(pin.X);p.Write(pin.Y);}
  p.Write((byte)Layers.Length);
  foreach(var l in Layers) {
   p.Write(l.Kind);p.Write(l.Collection);p.Write(l.Sprite);p.Write(l.Path);p.Write(l.Clip);p.Write(l.Frame);p.Write(l.ClipTime);p.Write(l.Fps);p.Write(l.Sort);p.Write(l.ShaderMask);
   foreach(var f in l.Values)p.Write(f);
   foreach(var f in l.ShaderValues)p.Write(f);
  }
 }
 public void ReadData(IPacket p) {
  Player=p.ReadUShort();Sequence=p.ReadUInt();Known=p.ReadBool();Current=p.ReadInt();Maximum=p.ReadInt();Blue=p.ReadInt();
  Connection=p.ReadULong();Status=(OwnerStatus)p.ReadByte();SilkKnown=p.ReadBool();Silk=p.ReadInt();SilkMaximum=p.ReadInt();
  PositionKnown=p.ReadBool();Scene=p.ReadString();X=p.ReadFloat();Y=p.ReadFloat();
  ColourKnown=p.ReadBool();Red=p.ReadFloat();Green=p.ReadFloat();ColourBlue=p.ReadFloat();
  CurrencyKnown=p.ReadBool();Rosaries=p.ReadInt();ShellShards=p.ReadInt();
  PingKnown=p.ReadBool();PingSequence=p.ReadUInt();PingAge=p.ReadFloat();PingX=p.ReadFloat();PingY=p.ReadFloat();PingScene=p.ReadString();
  PingKind=p.ReadByte();LoadoutKnown=p.ReadBool();Crest=p.ReadString();int toolCount=p.ReadByte();if(toolCount>16)throw new FormatException("Too many equipped tools");
  Tools=new string[toolCount];for(int i=0;i<toolCount;i++)Tools[i]=p.ReadString();
  ReadyToken=p.ReadULong();ReadyAge=p.ReadFloat();int answers=p.ReadByte();if(answers>8)throw new FormatException("Too many ready replies");
  ReadyAnswers=new ReadyAnswer[answers];for(int i=0;i<answers;i++)ReadyAnswers[i]=new ReadyAnswer{Token=p.ReadULong(),Accepted=p.ReadBool()};
  int pins=p.ReadByte();if(pins>64)throw new FormatException("Too many exploration pins");Pins=new ExplorationPin[pins];
  for(int i=0;i<pins;i++)Pins[i]=new ExplorationPin{Id=p.ReadULong(),Kind=p.ReadByte(),Scene=p.ReadString(),Label=p.ReadString(),X=p.ReadFloat(),Y=p.ReadFloat()};
  var count=p.ReadByte();if(count>96)throw new FormatException("Too many visual layers");
  Layers=new LayerState[count];
  for(int i=0;i<count;i++) {
   var l=new LayerState {Kind=p.ReadByte(),Collection=p.ReadString(),Sprite=p.ReadString(),Path=p.ReadString(),Clip=p.ReadString(),Frame=p.ReadInt(),ClipTime=p.ReadFloat(),Fps=p.ReadFloat(),Sort=p.ReadInt(),ShaderMask=p.ReadByte()};
   for(int j=0;j<l.Values.Length;j++)l.Values[j]=p.ReadFloat();
   for(int j=0;j<l.ShaderValues.Length;j++)l.ShaderValues[j]=p.ReadFloat();
   Layers[i]=l;
  }
  if(!Valid())throw new FormatException("Invalid presentation snapshot");
 }
 public bool Valid() {
  if(Current<0||Maximum<0||Maximum>64||Blue<0||Blue>64||Current>64||Layers==null||Layers.Length>96)return false;
  if((byte)Status>6||Silk<0||SilkMaximum<0||SilkMaximum>999||Silk>999||Scene==null||Scene.Length>128)return false;
  if(SilkKnown&&SilkMaximum==0)return false;
  if(Rosaries<0||ShellShards<0)return false;
  if(PingKind>7||Crest==null||Crest.Length>96||Tools==null||Tools.Length>16||Array.Exists(Tools,t=>t==null||t.Length>96))return false;
  if(!Finite(ReadyAge,20)||ReadyAge<0||ReadyToken!=0&&ReadyAge>=20||ReadyAnswers==null||ReadyAnswers.Length>8||Array.Exists(ReadyAnswers,a=>a==null||a.Token==0))return false;
  if(Pins==null||Pins.Length>64||Array.Exists(Pins,p=>p==null||!p.Valid()))return false;
  if(Pins.Select(p=>p.Id).Distinct().Count()!=Pins.Length||ReadyAnswers.Select(a=>a.Token).Distinct().Count()!=ReadyAnswers.Length)return false;
  if(PingScene==null||PingScene.Length>128||!Finite(PingX,1000000)||!Finite(PingY,1000000)||!Finite(PingAge,6)||PingAge<0)return false;
  if(PingKnown&&(PingSequence==0||PingScene.Length==0||PingAge>=6))return false;
  if(!Finite(X,1000000)||!Finite(Y,1000000)||!Unit(Red)||!Unit(Green)||!Unit(ColourBlue))return false;
  int masks=0,bytes=256+System.Text.Encoding.UTF8.GetByteCount(Scene)+System.Text.Encoding.UTF8.GetByteCount(PingScene)+System.Text.Encoding.UTF8.GetByteCount(Crest);
  foreach(var tool in Tools)bytes+=4+System.Text.Encoding.UTF8.GetByteCount(tool);
  foreach(var pin in Pins)bytes+=24+System.Text.Encoding.UTF8.GetByteCount(pin.Scene)+System.Text.Encoding.UTF8.GetByteCount(pin.Label);
  bytes+=ReadyAnswers.Length*9;
  foreach(var l in Layers) {
   if(l==null||l.Values==null||l.Values.Length!=17||l.Collection==null||l.Sprite==null||l.Path==null||l.Clip==null)return false;
   if(l.ShaderValues==null||l.ShaderValues.Length!=5||l.ShaderMask>31||Math.Abs((long)l.Sort)>10000)return false;
   if(!Finite(l.ClipTime,1000000)||l.ClipTime<0||!Finite(l.Fps,1000)||l.Fps<0)return false;
   foreach(var f in l.ShaderValues)if(!Finite(f,1000))return false;
   if(l.Kind>2||l.Collection.Length>128||l.Sprite.Length>128||l.Path.Length>256||l.Clip.Length>128||l.Frame<0||l.Frame>10000)return false;
   foreach(var f in l.Values)if(float.IsNaN(f)||float.IsInfinity(f)||Math.Abs(f)>200)return false;
   if(l.Kind==0)masks++;
   bytes+=120+System.Text.Encoding.UTF8.GetByteCount(l.Collection)+System.Text.Encoding.UTF8.GetByteCount(l.Sprite)+System.Text.Encoding.UTF8.GetByteCount(l.Path)+System.Text.Encoding.UTF8.GetByteCount(l.Clip);
  }
  return bytes<=24576&&masks<=64&&(!Known||(Maximum>0&&masks>0));
 }
 static bool Finite(float value,float max)=>!float.IsNaN(value)&&!float.IsInfinity(value)&&Math.Abs(value)<=max;
 static bool Unit(float value)=>Finite(value,1)&&value>=0;
}
public sealed class LayerState {
 public byte Kind; // 0 native mask, 1 native silk tk2d, 2 native silk SpriteRenderer.
 public string Collection="",Sprite="",Path="",Clip="";
 public int Frame;
 public float ClipTime,Fps;
 public int Sort;
 public byte ShaderMask;
 public float[] ShaderValues=new float[5]; // _Arc1, _Arc2, _Angle, _EdgeFade, _FlashAmount.
 // Position XYZ, rotation quaternion XYZW, scale XYZ, native vertex RGBA.
 public float[] Values=new float[17];
}
public sealed class HealthClient : ClientAddon {
 protected override string Name=>"HC Presentation";
 protected override string Version=>"3.4.0";
 public override uint ApiVersion=>1;
 public override bool NeedsNetwork=>true;
 internal static IClientApi? Api;
 internal static IClientAddonNetworkSender<Channel>? Sender;
 static readonly object Gate=new();
 static VisualOutbox outgoing=new();
 static readonly Dictionary<ushort,VisualAssembler> receivers=new();
 internal static void Publish(HealthPacket health){lock(Gate)outgoing.Submit(health,SnapshotCodec.Now);}
 internal static void Tick() {
  VisualFragment? fragment;lock(Gate)fragment=outgoing.Take(SnapshotCodec.Now);
  if(fragment!=null)try{Sender?.SendSingleData(Channel.Health,fragment);}catch(InvalidOperationException){}
 }
 static void Reset(){lock(Gate){receivers.Clear();outgoing=new VisualOutbox();}Plugin.Instance?.ConnectionChanged();}
 public override void Initialize(IClientApi api) {
  Api=api;Sender=api.NetClient.GetNetworkSender<Channel>(this);
  api.NetClient.GetNetworkReceiver<Channel>(this,_=>new VisualFragment()).RegisterPacketHandler<VisualFragment>(Channel.Health,fragment=>{
   HealthPacket? health;
   lock(Gate){if(!receivers.TryGetValue(fragment.Player,out var assembler)){if(receivers.Count>=128)return;receivers[fragment.Player]=assembler=new VisualAssembler();}health=assembler.Accept(fragment,SnapshotCodec.Now);}
   if(health!=null){Plugin.Instance?.RecordReceive();Plugin.Instance?.Receive(health);}
  });
  api.ClientManager.DisconnectEvent+=Reset;api.ClientManager.ConnectEvent+=Reset;
  api.ClientManager.PlayerDisconnectEvent+=p=>{if(p!=null){lock(Gate)receivers.Remove(p.Id);Plugin.Instance?.Remove(p.Id);}};
 }
}
public sealed class HealthServer : ServerAddon {
 protected override string Name=>"HC Presentation";
 protected override string Version=>"3.4.0";
 public override uint ApiVersion=>1;
 public override bool NeedsNetwork=>true;
 readonly object gate=new();
 readonly Dictionary<ushort,(IServerPlayer Player,ulong Connection,uint Sequence,long Accepted)> streams=new();
 readonly Dictionary<ushort,VisualAssembler> incoming=new();
 readonly Dictionary<ushort,VisualRelayQueue> outgoing=new();
 System.Threading.Timer? timer;
 ulong nextConnection=(ulong)DateTime.UtcNow.Ticks;
 int relayed;
 public override void Initialize(IServerApi api) {
  var sender=api.NetServer.GetNetworkSender<Channel>(this);
  foreach(var peer in api.ServerManager.Players)outgoing[peer.Id]=new VisualRelayQueue();
  api.ServerManager.PlayerConnectEvent+=p=>{lock(gate){outgoing[p.Id]=new VisualRelayQueue();incoming.Remove(p.Id);streams.Remove(p.Id);timer??=new System.Threading.Timer(_=>Flush(),null,0,50);}};
  api.ServerManager.PlayerDisconnectEvent+=p=>{lock(gate){outgoing.Remove(p.Id);incoming.Remove(p.Id);streams.Remove(p.Id);foreach(var queue in outgoing.Values)queue.Remove(p.Id);}};
  api.ServerManager.ServerShutdownEvent+=()=>{timer?.Dispose();timer=null;lock(gate){incoming.Clear();outgoing.Clear();streams.Clear();}};
  api.NetServer.GetNetworkReceiver<Channel>(this,_=>new VisualFragment()).RegisterPacketHandler<VisualFragment>(Channel.Health,(id,fragment)=>{
   lock(gate) {
    var owner=api.ServerManager.GetPlayer(id);if(owner==null||fragment.Connection!=0)return;
    if(!incoming.TryGetValue(id,out var assembler))incoming[id]=assembler=new VisualAssembler();
    var p=assembler.Accept(fragment,SnapshotCodec.Now);if(p==null)return;
    long now=Stopwatch.GetTimestamp();bool exists=streams.TryGetValue(id,out var old)&&ReferenceEquals(old.Player,owner);
    if(exists&&(!Rules.IsNewer(p.Sequence,old.Sequence)||(now-old.Accepted)/(double)Stopwatch.Frequency<0.075))return;
    p.Player=id;p.Connection=exists?old.Connection:++nextConnection;streams[id]=(owner,p.Connection,p.Sequence,now);
    if(relayed++==0)Plugin.Instance?.Diagnostic($"HUD relay: owner snapshot accepted; hp={p.Current}/{p.Maximum}, layers={p.Layers.Length}; bounded fragment transport");
    foreach(var peer in outgoing)if(peer.Key!=id)peer.Value.Submit(p,SnapshotCodec.Now);
   }
  });
  void Flush() {
   var ready=new List<(ushort Id,VisualFragment Fragment)>();
   lock(gate){foreach(var peer in outgoing){var fragment=peer.Value.Take(SnapshotCodec.Now);if(fragment!=null)ready.Add((peer.Key,fragment));}}
   foreach(var item in ready)try{sender.SendSingleData(Channel.Health,item.Fragment,item.Id);}catch(InvalidOperationException){}
  }
  timer=new System.Threading.Timer(_=>Flush(),null,0,50);
 }
}
