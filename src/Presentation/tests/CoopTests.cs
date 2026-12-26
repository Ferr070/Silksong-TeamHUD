using SilksongCoop.Presentation;
internal static class CoopTests {
 internal static void Run(Action<bool,string> check) {
  var pin=new ExplorationPin{Id=71,Kind=2,Scene="MossGrotto",Label="Revisit",X=2.25f,Y=-4.5f};
  var packet=new HealthPacket{Player=3,Connection=77,Sequence=8,PingKind=2,LoadoutKnown=true,Crest="Hunter",Tools=new[]{"Straight Pin","Compass"},ReadyToken=981,ReadyAge=3,
   ReadyAnswers=new[]{new ReadyAnswer{Token=911,Accepted=false}},Pins=new[]{pin}};
  var receiver=new VisualAssembler();HealthPacket result=null;
  foreach(var fragment in SnapshotCodec.Encode(packet))result=receiver.Accept(fragment,.5)??result;
  check(result!=null&&result.PingKind==2&&result.LoadoutKnown&&result.Crest=="Hunter"&&result.Tools.SequenceEqual(packet.Tools),"typed ping and actual loadout fields survive real SSMP compressed codec");
  check(result!=null&&result.ReadyToken==981&&result.ReadyAge==3&&result.ReadyAnswers[0].Token==911&&!result.ReadyAnswers[0].Accepted,"ready request and negative response survive real codec without converting decline to ready");
  check(result!=null&&result.Pins.Length==1&&result.Pins[0].Id==71&&result.Pins[0].Scene=="MossGrotto"&&result.Pins[0].X==2.25f&&result.Pins[0].Y==-4.5f,"exploration pin identity, scene and map-space coordinates roundtrip");
  packet.Tools=new string[17];check(!packet.Valid(),"excessive equipped-tool entries rejected");packet.Tools=Array.Empty<string>();
  packet.Crest=new string('x',97);check(!packet.Valid(),"oversized crest name rejected");packet.Crest="Hunter";
  packet.ReadyAnswers=new ReadyAnswer[9];check(!packet.Valid(),"excessive ready replies rejected");packet.ReadyAnswers=Array.Empty<ReadyAnswer>();
  packet.Pins=Enumerable.Repeat(pin,9).ToArray();check(!packet.Valid(),"excessive persistent pins rejected");packet.Pins=new[]{pin,pin};check(!packet.Valid(),"duplicate pin identities rejected");packet.Pins=new[]{pin};
  packet.ReadyAnswers=new[]{new ReadyAnswer{Token=1},new ReadyAnswer{Token=1}};check(!packet.Valid(),"ambiguous duplicate ready responses rejected");packet.ReadyAnswers=Array.Empty<ReadyAnswer>();
  pin.X=float.PositiveInfinity;check(!packet.Valid(),"nonfinite map-pin coordinates rejected");pin.X=2;
  pin.Label=new string('x',49);check(!packet.Valid(),"oversized exploration labels rejected");pin.Label="Route";
  pin.Kind=3;check(!packet.Valid(),"unknown exploration pin type rejected");pin.Kind=0;
  packet.PingKind=8;check(!packet.Valid(),"unknown typed ping meaning rejected");packet.PingKind=0;
  packet.ReadyAge=20;check(!packet.Valid(),"expired ready request rejected");packet.ReadyAge=-1;check(!packet.Valid(),"negative ready age rejected");packet.ReadyAge=5;
  packet.TransitAge=.5f;var ready=new ReadyState();ready.Observe(packet,10);
  check(ready.Active(10).Single().Expires==24.5,"ready request expiry includes owner and transit age");
  packet.ReadyAge=0;ready.Observe(packet,11);check(ready.Active(11).Single().Expires==24.5,"ready heartbeats cannot prolong the decision window");
  check(ready.Active(24.5).Length==0,"ready request vanishes at its deadline");ready.Observe(packet,30);check(ready.Active(30).Length==0,"expired ready request cannot replay from a duplicate packet");
  packet.ReadyToken=982;packet.Sequence=9;ready.Observe(packet,31);check(ready.Active(31).Single().Token==982,"new ordered ready request replaces the old request");
  packet.ReadyToken=981;packet.Sequence=8;ready.Observe(packet,32);check(ready.Active(32).Single().Token==982,"out-of-order ready request rejected");
  packet.Connection=78;packet.Sequence=1;ready.Observe(packet,33);check(ready.Active(33).Single().Connection==78,"new connection can start a fresh ready check");
  packet.Connection=77;packet.Sequence=99;ready.Observe(packet,34);check(ready.Active(34).Single().Connection==78,"old connection cannot replace reconnected ready state");
  ready.Remove(3);check(ready.Active(34).Length==0,"disconnect clears incoming ready request");
  var stats=new SessionCounts();stats.Observe(OwnerStatus.Dead);check(stats.Deaths==0,"joining an already-dead player does not invent a new session death");
  stats.Observe(OwnerStatus.Alive);stats.Observe(OwnerStatus.Downed);stats.Observe(OwnerStatus.Loading);stats.Observe(OwnerStatus.Paused);stats.Observe(OwnerStatus.Alive);
  check(stats.Downed==1&&stats.Recoveries==1&&stats.Deaths==0,"sampled downed recovery is tracked across transient states without crediting a rescuer");
  stats.Observe(OwnerStatus.Dead);stats.Observe(OwnerStatus.Dead);check(stats.Deaths==1,"repeated dead snapshots count a death only once");
  stats.Observe(OwnerStatus.Alive);stats.Observe(OwnerStatus.Dead);check(stats.Deaths==2,"a later alive-to-dead transition counts separately");
 }
}
