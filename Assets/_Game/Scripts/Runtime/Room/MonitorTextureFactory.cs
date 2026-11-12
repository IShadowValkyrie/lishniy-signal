using UnityEngine;

namespace Signal.Room
{
    public static class MonitorTextureFactory
    {
        public static readonly Vector2[] MapNodes =
        {
            new Vector2(.19f,.20f),new Vector2(.25f,.49f),new Vector2(.51f,.75f),
            new Vector2(.78f,.53f),new Vector2(.77f,.22f),new Vector2(.48f,.15f),
            new Vector2(.50f,.44f)
        };

        public static Texture2D Create(int variant)
        {
            const int width = 512, height = 384;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false) { name = "CRT display " + variant, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[width * height];
            var source = variant < 2 ? Resources.Load<Texture2D>(variant == 0 ? "Art/MountainRelief" : "Art/GateCamera") : null;
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                Color c = new Color(.025f,.055f,.075f);
                if(source != null)
                {
                    c = source.GetPixelBilinear((float)x/(width-1),(float)y/(height-1));
                    if(variant == 0) c = Color.Lerp(new Color(.025f,.055f,.08f),c,.62f);
                }
                else if(variant!=2 && (x % 32 == 0 || y % 32 == 0)) c = new Color(.04f,.085f,.10f);
                pixels[y * width + x] = c;
            }
            var bright = new Color(.72f,.83f,.83f);
            var dim = new Color(.23f,.37f,.41f);
            if(variant == 0)
            {
                for(int i=0;i<6;i++)
                {
                    var a=MapNodes[i];var b=MapNodes[(i+1)%6];
                    Dashed(pixels,width,height,(int)(a.x*width),(int)(a.y*height),(int)(b.x*width),(int)(b.y*height),bright);
                }
                foreach(int branch in new[]{1,3,5})
                {
                    var a=MapNodes[branch];var b=MapNodes[6];
                    Dashed(pixels,width,height,(int)(a.x*width),(int)(a.y*height),(int)(b.x*width),(int)(b.y*height),bright);
                }
                foreach(var p in MapNodes)
                {
                    int x=(int)(p.x*width),y=(int)(p.y*height);
                    Disc(pixels,width,height,x,y,12,new Color(.08f,.16f,.21f));
                    Circle(pixels,width,height,x,y,12,bright);
                    if(p==MapNodes[0])
                    {
                        Line(pixels,width,height,x-7,y,x,y+7,bright,2);
                        Line(pixels,width,height,x,y+7,x+7,y,bright,2);
                        Line(pixels,width,height,x-5,y,x-5,y-6,bright,2);
                        Line(pixels,width,height,x+5,y,x+5,y-6,bright,2);
                        Line(pixels,width,height,x-5,y-6,x+5,y-6,bright,2);
                        Rect(pixels,width,height,x-1,y-6,3,5,bright);
                    }
                    else NodeDigit(pixels,width,height,x,y,System.Array.IndexOf(MapNodes,p),bright);
                }
            }
            else if(variant == 2)
            {
                Rect(pixels,width,height,26,235,460,82,new Color(.035f,.09f,.11f));
                int lastY=274;
                for(int x=31;x<481;x++)
                {
                    float envelope=.3f+.7f*Mathf.Pow(Mathf.Sin(x*.037f),4);
                    int y=274+Mathf.RoundToInt(Mathf.Sin(x*1.71f)*Mathf.Sin(x*.197f)*envelope*25);
                    Line(pixels,width,height,x-1,lastY,x,y,new Color(.3f,.85f,.53f),2);lastY=y;
                }
                for(int i=0;i<4;i++)
                {
                    int y=45+i*43;
                    Rect(pixels,width,height,30,y,450,36,new Color(.055f,.10f,.13f));
                    Circle(pixels,width,height,103,y+18,5,new Color(.25f,.38f,.35f));
                    Line(pixels,width,height,141,y+18,365,y+18,dim,1);
                    for(int k=0;k<4;k++)Rect(pixels,width,height,423+k*9,y+8,5,5+k*5,dim);
                }
            }
            texture.SetPixels(pixels);texture.Apply(false,true);return texture;
        }
        private static void NodeDigit(Color[] pixels,int width,int height,int cx,int cy,int digit,Color color)
        {
            // Center the visible 5x7 glyph itself, not a font line box with asymmetric ascenders.
            string[] glyphs={"00100011000010000100001000010001110","01110100010000100010001000100011111","11110000010000101110000010000111110","00010001100101010010111110001000010","11111100001000011110000010000111110","01110100001000011110100011000101110","11111000010001000100010000100001000"};
            string glyph=glyphs[digit-1];
            float massX=0,massY=0,count=0;
            for(int y=0;y<7;y++)for(int x=0;x<5;x++)if(glyph[y*5+x]=='1'){massX+=x*2+.5f;massY+=-y*2+.5f;count++;}
            // Optical centering: the ink mass of narrow/asymmetric digits sits on the node center.
            float originX=cx-massX/count,originY=cy-massY/count;
            for(int py=cy-9;py<=cy+9;py++)for(int px=cx-8;px<=cx+8;px++)
            {
                int covered=0;
                for(int sy=0;sy<4;sy++)for(int sx=0;sx<4;sx++)
                {
                    float u=px-.5f+(sx+.5f)/4-originX,v=py-.5f+(sy+.5f)/4-originY;
                    int gx=Mathf.FloorToInt((u+.5f)/2),gy=Mathf.FloorToInt((1.5f-v)/2);
                    if(gx>=0&&gx<5&&gy>=0&&gy<7&&glyph[gy*5+gx]=='1')covered++;
                }
                if(covered>0&&px>=0&&px<width&&py>=0&&py<height)pixels[py*width+px]=Color.Lerp(pixels[py*width+px],color,covered/16f);
            }
        }
        private static void Put(Color[] p,int w,int h,int x,int y,Color c){if(x>=0&&x<w&&y>=0&&y<h)p[y*w+x]=c;}
        private static void Rect(Color[] p,int w,int h,int x,int y,int rw,int rh,Color c){for(int j=y;j<y+rh;j++)for(int i=x;i<x+rw;i++)Put(p,w,h,i,j,c);}
        private static void Disc(Color[] p,int w,int h,int cx,int cy,int radius,Color c){for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++)if(x*x+y*y<=radius*radius)Put(p,w,h,cx+x,cy+y,c);}
        private static void Circle(Color[] p,int w,int h,int cx,int cy,int radius,Color c){for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++)if(Mathf.Abs(x*x+y*y-radius*radius)<radius*2)Put(p,w,h,cx+x,cy+y,c);}
        private static void Dashed(Color[] p,int w,int h,int x0,int y0,int x1,int y1,Color c)
        {
            int steps=Mathf.CeilToInt(Vector2.Distance(new Vector2(x0,y0),new Vector2(x1,y1)));
            for(int i=0;i<=steps;i++)if(i%15<9){float t=(float)i/Mathf.Max(1,steps);Rect(p,w,h,Mathf.RoundToInt(Mathf.Lerp(x0,x1,t)),Mathf.RoundToInt(Mathf.Lerp(y0,y1,t)),2,2,c);}
        }
        private static void Line(Color[] p,int w,int h,int x0,int y0,int x1,int y1,Color c,int thickness)
        {
            int steps=Mathf.Max(Mathf.Abs(x1-x0),Mathf.Abs(y1-y0));
            for(int i=0;i<=steps;i++){float t=steps==0?0:i/(float)steps;Rect(p,w,h,Mathf.RoundToInt(Mathf.Lerp(x0,x1,t)),Mathf.RoundToInt(Mathf.Lerp(y0,y1,t)),thickness,thickness,c);}
        }
    }
}
