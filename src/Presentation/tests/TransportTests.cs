#nullable enable
using System.Reflection;
using SilksongCoop.Presentation;
using SSMP.Networking.Packet;

internal static class TransportTests {
 internal static void Run(Action<bool,string> check) {
  var type=typeof(IPacket).Assembly.GetType("SSMP.Networking.Packet.Packet",true)!;
  var random=new Random(421);
  HealthPacket Make(ushort owner,uint sequence,ulong connection=17)=>new(){Player=owner,Connection=connection,Sequence=sequence,Known=true,Current=4,Maximum=9,SilkKnown=true,Silk=3,SilkMaximum=12,Status=OwnerStatus.Alive,
   Layers=Enumerable.Range(0,32).Select(i=>new LayerState{Collection="HUD",Sprite="mask_"+i,Path="Mask/"+i,Values=Enumerable.Range(0,17).Select(_=>(float)random.NextDouble()*2).ToArray()}).ToArray()};
  VisualFragment ThroughCodec(VisualFragment fragment) {
   var writer=(IPacket)Activator.CreateInstance(type)!;fragment.WriteData(writer);var bytes=(byte[])type.GetMethod("ToArray")!.Invoke(writer,null)!;
   if(bytes.Length>540)throw new Exception("Fragment exceeds wire budget");
   var copy=new VisualFragment();copy.ReadData((IPacket)Activator.CreateInstance(type,new object[]{bytes})!);return copy;
  }
  var health=Make(3,9);var frames=SnapshotCodec.Encode(health);
  check(frames.Length>1&&frames.All(f=>f.Valid()&&f.Data.Length<=512),"large native snapshots split into multiple bounded update fragments");
  var receiver=new VisualAssembler();HealthPacket? result=null;double now=1;
  foreach(var f in frames.Reverse())result=receiver.Accept(ThroughCodec(f),now+=0.01)??result;
  check(result!=null&&result.Player==3&&result.Connection==17&&result.Sequence==9&&result.Layers.Length==32&&result.Layers[31].Values.SequenceEqual(health.Layers[31].Values),"actual SSMP fragment codec reassembles reordered visual data exactly");
  check(receiver.Accept(ThroughCodec(frames[0]),now+0.01)==null,"completed snapshot duplicates cannot refresh stale remote state");
  var duplicate=new VisualAssembler();duplicate.Accept(ThroughCodec(frames[0]),0);
  check(duplicate.Accept(ThroughCodec(frames[0]),0.01)==null,"duplicate fragment does not count twice");
  foreach(var f in frames.Skip(1))result=duplicate.Accept(ThroughCodec(f),0.1)??result;
  check(result!=null&&result.Sequence==9,"remaining fragments complete after duplicate rejection");
  var missing=new VisualAssembler();bool completed=false;
  foreach(var f in frames.Skip(1))completed|=missing.Accept(ThroughCodec(f),0.1)!=null;
  check(!completed,"missing fragment never produces partial or invented health");
  var expired=new VisualAssembler();expired.Accept(ThroughCodec(frames[0]),0);completed=false;
  foreach(var f in frames.Skip(1))completed|=expired.Accept(ThroughCodec(f),3)!=null;
  check(!completed,"expired incomplete visual snapshot is discarded");
  var next=SnapshotCodec.Encode(Make(3,10));result=null;
  foreach(var f in next)result=missing.Accept(ThroughCodec(f),0.5)??result;
  check(result?.Sequence==10&&missing.Accept(ThroughCodec(frames[^1]),0.6)==null,"new snapshot recovers packet loss and rejects delayed old fragments");
  var malformed=ThroughCodec(frames[0]);malformed.Count=99;
  check(!malformed.Valid()&&new VisualAssembler().Accept(malformed,0)==null,"malformed fragment dimensions rejected before buffer allocation");
  var aged=SnapshotCodec.Encode(Make(4,11));var agedReceiver=new VisualAssembler();result=null;
  foreach(var f in aged){f.AgeMilliseconds=2700;result=agedReceiver.Accept(ThroughCodec(f),0.5)??result;}
  check(result!=null&&result.TransitAge>=2.699,"owner/relay age survives reassembly rather than resetting freshness");
  var stale=SnapshotCodec.Encode(Make(4,12));var staleReceiver=new VisualAssembler();result=null;
  for(int i=0;i<stale.Length;i++){stale[i].AgeMilliseconds=2900;result=staleReceiver.Accept(ThroughCodec(stale[i]),i*0.1)??result;}
  check(result==null,"delivery age exceeding freshness limit cannot revive stale health");
  var outbox=new VisualOutbox();var initial=Make(1,1);var activeCount=SnapshotCodec.Encode(initial).Length;outbox.Submit(initial,0);
  var sent=new List<VisualFragment>{outbox.Take(0)!};
  check(outbox.Take(0.01)==null,"fragment sender paces updates to avoid overwriting unsent single-data slots");
  for(int i=1;i<activeCount;i++){outbox.Submit(Make(1,(uint)(i+1)),i*0.1-0.01);sent.Add(outbox.Take(i*0.1)!);}
  check(sent.All(f=>f.Sequence==1)&&sent.Select(f=>f.Index).Distinct().Count()==activeCount,"new updates do not interrupt the active multi-fragment snapshot");
  var latest=outbox.Take(activeCount*0.1);
  check(latest!=null&&latest.Sequence==(uint)activeCount,"pending queue retains only latest snapshot rather than an unbounded backlog");
  var fair=new VisualRelayQueue();fair.Submit(Make(5,1),0);fair.Submit(Make(6,1),0);
  var first=fair.Take(0);var second=fair.Take(0.1);
  check(first!=null&&second!=null&&first.Player!=second.Player&&fair.Take(0.11)==null,"server relay fairly schedules owners within one bounded fragment per tick");
 }
}
