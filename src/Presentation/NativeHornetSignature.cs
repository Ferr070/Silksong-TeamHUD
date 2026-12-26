// Native atlas metadata only; no extracted pixels or game assets are distributed.
using System;
using System.Security.Cryptography;
namespace SilksongCoop.Presentation;
internal static class NativeHornetSignature {
 internal const string Guid="1a44b7722e6b7c34aaf4a5bedbaa1eac";
 static readonly string[] Top={"D09505B379A25E63A5998A03F29B0F2EA4131AB1B4EB70B2A335B447D109DE2A","7CDCC5BB94A03513087A8D612646D9D003AC30893C9A3DC3F8BC9B9462C7BB76","B39834201DEC34982E4B4EFB6FCDD0F217E16BB7F4794EE97789D63419588590","0F8410472862E8A1FF73CA4816E92D35ADCB9CC7904EAFA63C19D4B96507F13B"};
 static readonly string[] Bottom={"9B8ACDC47FF9C6B1652FEC7F70925AD1CD3905719A594F77CB743646434082EF","2717416C4EEF006220EC25C5C2B5D2ABC36A580A887D6B2BEA4CC88F51A8540B","E3726DD2726BC2DB0A41B162CC5092E0A0CBC46A8151638C407F6CFD62042C48","D9741CA668CBD6379789FA3FF3542FC69D336D9D1270E8E829D65D2F97D0E8EE"};
 // Normalize GPU readback to bottom-left before processing native UV rectangles.
 internal static bool Normalize(byte[] pixels,int width,int height) {
  if(width!=4096||height!=4096||pixels.Length!=width*height*4)return false;
  uint seed=0x48c0122;var sample=new byte[1024];
  for(int i=0;i<256;i++){seed=unchecked(1664525*seed+1013904223);int at=(int)(seed%(uint)(width*height))*4;Array.Copy(pixels,at,sample,i*4,4);}
  using var sha=SHA256.Create();string digest=BitConverter.ToString(sha.ComputeHash(sample)).Replace("-","");
  if(Array.IndexOf(Bottom,digest)>=0)return true;
  if(Array.IndexOf(Top,digest)<0)return false;
  int stride=width*4;for(int y=0;y<height/2;y++)for(int x=0;x<stride;x++){int a=y*stride+x,b=(height-1-y)*stride+x;byte old=pixels[a];pixels[a]=pixels[b];pixels[b]=old;}
  return true;
 }
}
