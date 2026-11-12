using System;
using System.Collections.Generic;
using UnityEngine;

namespace Signal.Room
{
    /// <summary>One leaf's pencil mask. Printed dossier content is never part of this buffer.</summary>
    public sealed class JournalInkPage
    {
        public const int Width=512,Height=640;
        public byte[] Pixels { get; } = new byte[Width*Height];

        public void Draw(Vector2 from,Vector2 to)
        {
            int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(from,to)*2));
            for(int i=0;i<=steps;i++)Stamp(Vector2.Lerp(from,to,(float)i/steps));
        }
        private void Stamp(Vector2 p)
        {
            const float radius=1.35f;
            int x0=Mathf.Max(0,Mathf.FloorToInt(p.x-radius-1)),x1=Mathf.Min(Width-1,Mathf.CeilToInt(p.x+radius+1));
            int y0=Mathf.Max(0,Mathf.FloorToInt(p.y-radius-1)),y1=Mathf.Min(Height-1,Mathf.CeilToInt(p.y+radius+1));
            for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
            {
                float coverage=Mathf.Clamp01(radius+.5f-Vector2.Distance(new Vector2(x,y),p));
                uint grain=unchecked((uint)(x*73856093)^(uint)(y*19349663));
                byte alpha=(byte)(coverage*(195+(grain%43)));
                int index=y*Width+x;if(alpha>Pixels[index])Pixels[index]=alpha;
            }
        }

        public bool Erase(IReadOnlyList<Vector2> polygon)
        {
            if(polygon.Count<3)return false;
            float minY=Height,maxY=0;
            foreach(var p in polygon){minY=Mathf.Min(minY,p.y);maxY=Mathf.Max(maxY,p.y);}
            var crossings=new float[polygon.Count];bool changed=false;
            int first=Mathf.Max(0,Mathf.CeilToInt(minY)),last=Mathf.Min(Height-1,Mathf.FloorToInt(maxY));
            // Even/odd scanline fill supports concave contours without testing every pixel against every edge.
            for(int y=first;y<=last;y++)
            {
                int count=0;float scan=y+.0001f;
                for(int i=0,j=polygon.Count-1;i<polygon.Count;j=i++)
                {
                    var a=polygon[j];var b=polygon[i];
                    if((a.y>scan)==(b.y>scan))continue;
                    crossings[count++]=a.x+(scan-a.y)*(b.x-a.x)/(b.y-a.y);
                }
                Array.Sort(crossings,0,count);
                for(int i=0;i+1<count;i+=2)
                {
                    int lo=Mathf.Max(0,Mathf.CeilToInt(crossings[i])),hi=Mathf.Min(Width-1,Mathf.FloorToInt(crossings[i+1]));
                    for(int x=lo;x<=hi;x++){int index=y*Width+x;if(Pixels[index]!=0){Pixels[index]=0;changed=true;}}
                }
            }
            return changed;
        }
    }
}
