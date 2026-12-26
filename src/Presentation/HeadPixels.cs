// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Threading;
namespace SilksongCoop.Presentation {
    public struct HeadFrame {
        public int X,Y,Width,Height;
        public bool Detached;
        public HeadFrame(int x,int y,int width,int height,bool detached=false){X=x;Y=y;Width=width;Height=height;Detached=detached;}
    }
    // CPU-only processing: no Unity objects, renderer state or network state is touched by worker tasks.
    public static class HeadPixels {
        // Only detached native head frames bypass the red-cloak guard; effects and weapons do not.
        public static bool HeadWithoutCloak(string name) {
            return name!=null && name.StartsWith("death_head",StringComparison.Ordinal);
        }
        static bool Neutral(byte[] rgba,int p) {
            int r=rgba[p],g=rgba[p+1],b=rgba[p+2];
            return rgba[p+3]>0 && Math.Min(r,Math.Min(g,b))>=100 && Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<=24;
        }
        static bool Core(byte[] rgba,int p){return rgba[p+3]>=128 && Math.Min(rgba[p],Math.Min(rgba[p+1],rgba[p+2]))>=190;}
        public static byte[] BuildMask(byte[] rgba,int width,int height,HeadFrame[] frames,CancellationToken cancel=default(CancellationToken)) {
            if(rgba==null || rgba.Length!=checked(width*height*4))throw new ArgumentException("Invalid RGBA source");
            var mask=new byte[width*height];
            foreach(var frame in frames) {
                cancel.ThrowIfCancellationRequested();
                if(frame.Width<=0 || frame.Height<=0 || frame.X<0 || frame.Y<0 || frame.X+frame.Width>width || frame.Y+frame.Height>height)continue;
                int area=checked(frame.Width*frame.Height),cloak=0;
                for(int y=0;y<frame.Height;y++)for(int x=0;x<frame.Width;x++) {
                    int p=((frame.Y+y)*width+frame.X+x)*4;
                    if(rgba[p+3]>=128 && rgba[p]>=45 && rgba[p]>=rgba[p+1]+15 && rgba[p]>=rgba[p+2]+12)cloak++;
                }
                if(!frame.Detached && cloak<Math.Max(12,area/250))continue;
                var candidates=new byte[area];var queue=new int[area];int[]? best=null;int bestCount=0;
                var pieces=new System.Collections.Generic.List<int[]>();
                var bounds=new System.Collections.Generic.List<int[]>();int bestPiece=-1;
                for(int y=0;y<frame.Height;y++)for(int x=0;x<frame.Width;x++) {
                    int at=y*frame.Width+x,p=((frame.Y+y)*width+frame.X+x)*4;
                    if(Neutral(rgba,p))candidates[at]=1;
                }
                for(int start=0;start<area;start++) {
                    if(candidates[start]!=1)continue;
                    int read=0,count=1,cores=0,minX=frame.Width,minY=frame.Height,maxX=0,maxY=0;queue[0]=start;candidates[start]=2;
                    while(read<count) {
                        int at=queue[read++],y=at/frame.Width,x=at-y*frame.Width;
                        minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);minY=Math.Min(minY,y);maxY=Math.Max(maxY,y);
                        int p=((frame.Y+y)*width+frame.X+x)*4;if(Core(rgba,p))cores++;
                        for(int dy=-1;dy<=1;dy++)for(int dx=-1;dx<=1;dx++) {
                            int xx=x+dx,yy=y+dy;if(xx<0||xx>=frame.Width||yy<0||yy>=frame.Height)continue;
                            int next=yy*frame.Width+xx;if(candidates[next]!=1)continue;
                            candidates[next]=2;queue[count++]=next;
                        }
                    }
                    if(cores<4)continue;
                    var piece=new int[count];Array.Copy(queue,piece,count);pieces.Add(piece);bounds.Add(new[]{minX,minY,maxX,maxY});
                    int w=maxX-minX+1,h=maxY-minY+1,ink=0;
                    if(w>h*3 || h>w*3)continue;
                    if(count>bestCount && cores>=Math.Max(8,Math.Min(1024,area/100))) {
                        for(int yy=minY;yy<=maxY;yy++)for(int xx=minX;xx<=maxX;xx++) {
                            int p=((frame.Y+yy)*width+frame.X+xx)*4;
                            if(rgba[p+3]>=128 && Math.Max(rgba[p],Math.Max(rgba[p+1],rgba[p+2]))<80)ink++;
                        }
                        if(ink>=Math.Max(4,w*h/50)){bestCount=count;best=piece;bestPiece=pieces.Count-1;}
                    }
                }
                if(best==null)continue;
                var main=bounds[bestPiece];int margin=Math.Max(4,Math.Max(main[2]-main[0]+1,main[3]-main[1]+1)*35/100);
                for(int piece=0;piece<pieces.Count;piece++) {
                    var b=bounds[piece];
                    if(piece!=bestPiece && (pieces[piece].Length>bestCount/2 || b[0]<main[0]-margin || b[1]<main[1]-margin || b[2]>main[2]+margin || b[3]>main[3]+margin))continue;
                    foreach(int at in pieces[piece]){int y=at/frame.Width,x=at-y*frame.Width;mask[(frame.Y+y)*width+frame.X+x]=255;}
                }
            }
            return mask;
        }
        public static byte[] Tint(byte[] original,byte[] mask,byte red,byte green,byte blue,CancellationToken cancel=default(CancellationToken)) {
            if(original.Length!=mask.Length*4)throw new ArgumentException("Mask dimensions differ");
            var output=(byte[])original.Clone();
            for(int i=0;i<mask.Length;i++) {
                if((i&65535)==0)cancel.ThrowIfCancellationRequested();
                if(mask[i]==0)continue;
                int p=i*4;output[p]=(byte)((original[p]*red+127)/255);output[p+1]=(byte)((original[p+1]*green+127)/255);output[p+2]=(byte)((original[p+2]*blue+127)/255);
                // Alpha, ink, clothing and all pixels outside the selected component are byte-for-byte unchanged.
            }
            return output;
        }
    }
}
