namespace SilksongCoop.Presentation;
public static class Rules {
 public static int WheelSector(float x,float y,float deadZone=.25f) {
  if(float.IsNaN(x)||float.IsNaN(y)||x*x+y*y<deadZone*deadZone)return -1;
  double angle=System.Math.Atan2(x,y);if(angle<0)angle+=System.Math.PI*2;
  return (int)System.Math.Floor(angle/(System.Math.PI/4)+.5)%8;
 }
 public static float ContextOpacity(bool enabled,bool urgent,float eventAge,float hold,float idle)=>
  !enabled||urgent||eventAge<hold?1:System.Math.Max(0,System.Math.Min(1,idle));
 public static (float X,float Y) EditorPosition(float x,float y,float boxWidth,float boxHeight,bool snap) {
  if(snap){x=(float)System.Math.Round(x/.05f)*.05f;y=(float)System.Math.Round(y/.05f)*.05f;}
  return (System.Math.Max(0,System.Math.Min(System.Math.Max(0,1-boxWidth),x)),System.Math.Max(0,System.Math.Min(System.Math.Max(0,1-boxHeight),y)));
 }
 public static (float X,float Y) CustomHudPosition(float width,float height,float boxWidth,float boxHeight,float x,float y,float stack) {
  // Clamp the combined block after all rows are measured, never individual rows:
  // independently clamping later rows would make them overlap near the bottom.
  return (System.Math.Max(0,System.Math.Min(1,x))*width,height-System.Math.Max(0,System.Math.Min(1,y))*height-boxHeight-stack);
 }
 public static (float X,float Y) HudBlockCorrection(float left,float bottom,float boxWidth,float boxHeight,float width,float height) {
  return (System.Math.Max(0,System.Math.Min(System.Math.Max(0,width-boxWidth),left))-left,
   System.Math.Max(0,System.Math.Min(System.Math.Max(0,height-boxHeight),bottom))-bottom);
 }
 public static (float Native,float Applied) RemoteAlpha(float current,float previous,float native,float opacity,bool written) {
  if(!written||System.Math.Abs(current-previous)>0.00001f)native=current;
  return (native,System.Math.Max(0,System.Math.Min(1,native))*opacity);
 }
 public static (float X,float Y,float Z) ResourcePosition(float[] values,float legacyX,float legacyY,float legacyZ) {
  bool legacy=values[14]==0&&values[15]==0&&values[16]==0;
  return (values[0]+(legacy?legacyX:values[14]),values[1]+(legacy?legacyY:values[15]),values[2]+(legacy?legacyZ:values[16]));
 }
 public static bool CanPing(double now,double previous)=>now-previous>=1;
 public static bool LowHealth(int current,int maximum,int blue)=>current>0&&maximum>0&&blue==0&&(long)current*4<=maximum;
 public static (float X,float Y) PlaceHud(string corner,float width,float height,float boxWidth,float boxHeight,float marginX,float marginY,float stack) {
  float x=corner.EndsWith("left",System.StringComparison.OrdinalIgnoreCase)?marginX:width-marginX-boxWidth;
  float y=corner.StartsWith("Bottom",System.StringComparison.OrdinalIgnoreCase)?marginY+stack:height-marginY-stack-boxHeight;
  return (System.Math.Max(0,System.Math.Min(System.Math.Max(0,width-boxWidth),x)),System.Math.Max(0,System.Math.Min(System.Math.Max(0,height-boxHeight),y)));
 }
 public static bool CurrencyVisible(bool enabled,string mode,bool known,float snapshotAge,float changeAge)=>
  enabled&&mode!="Off"&&IsFresh(true,snapshotAge)&&(mode=="Always"||known&&changeAge>=0&&changeAge<5);
 public static string CleanText(string value,int max) {
  if(string.IsNullOrEmpty(value))return "";
  var text=new System.Text.StringBuilder();foreach(char c in value){if(!char.IsControl(c))text.Append(c);if(text.Length>=max)break;}return text.ToString();
 }
 public static bool IsNewer(uint incoming,uint previous)=>unchecked((int)(incoming-previous))>0;
 public static bool AcceptStream(ulong incoming,uint sequence,ulong previous,uint previousSequence)=>incoming>previous||(incoming==previous&&IsNewer(sequence,previousSequence));
 public static bool IsFresh(bool known,float age)=>known&&age>=0&&age<=3;
 public static (float X,float Y) EdgePoint(float dx,float dy,float width,float height,float margin) {
  float halfX=System.Math.Max(1,width/2-margin),halfY=System.Math.Max(1,height/2-margin);
  float divisor=System.Math.Max(System.Math.Abs(dx)/halfX,System.Math.Abs(dy)/halfY);
  if(divisor<0.00001f)return (width/2,height/2);
  return (width/2+dx/divisor,height/2+dy/divisor);
 }
 public static int Column(int slot,int columns)=>slot%System.Math.Max(1,columns);
 public static int Line(int slot,int columns)=>slot/System.Math.Max(1,columns);
 public static string StatusLabel(OwnerStatus status)=>status switch {
  OwnerStatus.Alive=>"",OwnerStatus.Paused=>"Paused",OwnerStatus.Downed=>"Downed — rescue",
  OwnerStatus.Dead=>"Dead",OwnerStatus.Loading=>"Loading",OwnerStatus.Spectating=>"Spectating",_=>"Unavailable"
 };
 // tk2d enum: Loop=0, LoopSection=1, Once=2, PingPong=3, RandomFrame=4,
 // RandomLoop=5. Random clips hold the owner's sampled frame; do not invent random events.
 public static int AnimationFrame(int start,float age,float fps,int count,int mode,int loopStart) {
  if(count<=1)return 0;
  int frame=start+(int)(System.Math.Max(0,age)*System.Math.Max(0,fps));
  if(mode==0)return frame%count;
  if(mode==1){int first=System.Math.Max(0,System.Math.Min(count-1,loopStart));return frame<first?System.Math.Min(frame,count-1):first+(frame-first)%(count-first);}
  if(mode==3){int phase=frame%(count*2-2);return phase<count?phase:count*2-2-phase;}
  if(mode==4||mode==5)return System.Math.Max(0,System.Math.Min(count-1,start));
  return System.Math.Min(frame,count-1);
 }
 public static int NativeFrame(LayerState layer,float age,int count,int mode,int loopStart) {
  if(layer.Fps<=0)return System.Math.Max(0,System.Math.Min(count-1,layer.Frame));
  if(mode==4||mode==5||mode==6)return System.Math.Max(0,System.Math.Min(count-1,layer.Frame));
  return AnimationFrame((int)(layer.ClipTime*layer.Fps),age,layer.Fps,count,mode,loopStart);
 }
}
