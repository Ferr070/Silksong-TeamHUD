using System;
using System.Diagnostics;
namespace SilksongCoop.Presentation;

// Optional observation only; never changes frame caps, simulation or garbage collection.
internal sealed class FrameTiming {
 int frames,over33,over50,startGc;
 double total,max,start;
 internal void Sample(bool enabled,long began,float delta,Action<string> write) {
  if(!enabled){frames=0;return;}
  double now=Stopwatch.GetTimestamp()/(double)Stopwatch.Frequency;
  if(frames==0){start=now;startGc=GC.CollectionCount(0);total=max=0;over33=over50=0;}
  double elapsed=(Stopwatch.GetTimestamp()-began)*1000.0/Stopwatch.Frequency;
  frames++;if(delta>1f/30)over33++;if(delta>.05f)over50++;total+=elapsed;max=Math.Max(max,elapsed);
  if(now-start<10)return;
  write($"Frame timing: frames={frames}, >33ms={over33}, >50ms={over50}, presentation mean={total/frames:F3}ms, max={max:F3}ms, gen0 collections={GC.CollectionCount(0)-startGc}");
  frames=0;
 }
}
