using System.Reflection;
using System.Text.Json;
using SilksongCoop.Presentation;

internal static class NativeHeadProof {
 internal static void Run(string directory) {
  var normalize=typeof(HeadPixels).Assembly.GetType("SilksongCoop.Presentation.NativeHornetSignature")!.GetMethod("Normalize",BindingFlags.Static|BindingFlags.NonPublic)!;
  using var document=JsonDocument.Parse(File.ReadAllText(Path.Combine(directory,"manifest.json")));
  int frames=0,selected=0;
  foreach(var atlas in document.RootElement.EnumerateArray()) {
   string name=atlas.GetProperty("name").GetString()!;int width=atlas.GetProperty("width").GetInt32(),height=atlas.GetProperty("height").GetInt32();
   var pixels=File.ReadAllBytes(Path.Combine(directory,name+".rgba"));
   if(!(bool)normalize.Invoke(null,new object[]{pixels,width,height})!)throw new Exception("Native atlas signature mismatch "+name);
   var defs=atlas.GetProperty("frames").EnumerateArray().Select(d=>new HeadFrame(d.GetProperty("x").GetInt32(),d.GetProperty("y").GetInt32(),d.GetProperty("w").GetInt32(),d.GetProperty("h").GetInt32(),HeadPixels.HeadWithoutCloak(d.GetProperty("name").GetString()!))).ToArray();
   var mask=HeadPixels.BuildMask(pixels,width,height,defs);int count=mask.Count(v=>v!=0);selected+=count;frames+=defs.Length;
   foreach(var colour in new[]{(R:(byte)80,G:(byte)190,B:(byte)240),(R:(byte)240,G:(byte)110,B:(byte)70)}) {
    var tinted=HeadPixels.Tint(pixels,mask,colour.R,colour.G,colour.B);
    for(int i=0;i<mask.Length;i++) {
     int at=i*4;if(tinted[at+3]!=pixels[at+3])throw new Exception("Alpha changed");
     if(mask[i]==0&&(tinted[at]!=pixels[at]||tinted[at+1]!=pixels[at+1]||tinted[at+2]!=pixels[at+2]))throw new Exception("Unselected pixel changed");
    }
   }
   File.WriteAllBytes(Path.Combine(directory,name+".mask"),mask);
   Console.WriteLine($"PASS native {name}: {defs.Length} definitions; {count} selected pixels; two colours preserve alpha and unselected pixels");
  }
  if(selected<10000)throw new Exception("No plausible native head selection");
  Console.WriteLine($"PASS native atlas proof: {frames} total definitions. This is CPU evidence, not a live GPU or two-player claim.");
 }
}
