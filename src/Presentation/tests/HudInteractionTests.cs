using SilksongCoop.Presentation;
internal static class HudInteractionTests {
 internal static void Run(Action<bool,string> check) {
  check(Rules.WheelSector(0,0)==-1&&Rules.WheelSector(.1f,-.1f)==-1,"wheel dead zone cancels instead of sending a default message");
  for(int i=0;i<8;i++) {
   double angle=i*Math.PI/4;
   check(Rules.WheelSector((float)Math.Sin(angle),(float)Math.Cos(angle))==i,"wheel sector "+i+" matches mouse/stick direction");
   var packet=new HealthPacket{PingKnown=true,PingSequence=(uint)i+1,PingKind=(byte)i,PingScene="Room",Scene="Room"};
   var receiver=new VisualAssembler();HealthPacket round=null;
   foreach(var fragment in SnapshotCodec.Encode(packet))round=receiver.Accept(fragment,0)??round;
   check(round!=null&&round.PingKind==i,"wheel meaning "+i+" survives the actual compressed SSMP codec");
  }
  check(Rules.WheelSector(-.001f,1)==0,"wheel direction wraps cleanly across north");
  check(Rules.ContextOpacity(false,false,100,6,.25f)==1,"disabled contextual visibility preserves the full existing HUD");
  check(Rules.ContextOpacity(true,true,100,6,0)==1,"urgent/unavailable teammates remain visible even with zero quiet opacity");
  check(Rules.ContextOpacity(true,false,5.99f,6,.25f)==1&&Rules.ContextOpacity(true,false,6,6,.25f)==.25f,"context hold expires at the configured deadline");
  check(Rules.ContextOpacity(true,false,0,6,.25f)==1,"fresh health/ping activity reveals the HUD immediately");
  var snap=Rules.EditorPosition(.327f,.129f,.2f,.1f,true);
  check(Math.Abs(snap.X-.35f)<.0001&&Math.Abs(snap.Y-.15f)<.0001,"editor snaps both viewport coordinates to the 5 percent grid");
  var edges=Rules.EditorPosition(1.2f,-.1f,.3f,.2f,false);
  check(Math.Abs(edges.X-.7f)<.0001&&edges.Y==0,"editor clamps the entire artwork inside the viewport");
  check(Rules.EditorPosition(.8f,.8f,2,2,true)==(0f,0f),"oversized preview cannot create negative placement limits");
  var custom=Rules.CustomHudPosition(1920,1080,300,100,.2f,.1f,150);
  check(Math.Abs(custom.X-384)<.001&&Math.Abs(custom.Y-722)<.001,"custom layout anchors from the top left and stacks later teammate rows below it");
  var correction=Rules.HudBlockCorrection(1700,-200,300,600,1920,1080);
  check(correction==(-80f,200f),"custom layout shifts the entire multi-player block together at viewport boundaries");
  var first=Rules.CustomHudPosition(1920,1080,300,100,.2f,.95f,0);
  var later=Rules.CustomHudPosition(1920,1080,300,100,.2f,.95f,150);
  check(Math.Abs(first.Y-later.Y-150)<.001,"later custom rows preserve their separation near the bottom edge");
  var resized=Rules.CustomHudPosition(960,540,150,50,.2f,.1f,75);
  check(Math.Abs(custom.X/2-resized.X)<.001&&Math.Abs(custom.Y/2-resized.Y)<.001,"custom normalized layout follows viewport resizing");
 }
}
