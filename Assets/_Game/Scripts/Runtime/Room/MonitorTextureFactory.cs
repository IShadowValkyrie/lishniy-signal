using UnityEngine;

namespace Signal.Room
{
    public static class MonitorTextureFactory
    {
        public static Texture2D Create(int variant)
        {
            const int width = 512, height = 384;
            var texture = new Texture2D(width, height, TextureFormat.RGB24, false) { name = "CRT display " + variant, filterMode = FilterMode.Bilinear };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                float grid = x % 32 == 0 || y % 32 == 0 ? .065f : .012f;
                pixels[y * width + x] = new Color(grid * .5f, grid, grid * .9f);
            }
            var bright = new Color(.4f, .8f, .73f);
            var dim = new Color(.15f, .31f, .29f);
            if (variant == 0)
            {
                int[] xs = { 70, 164, 276, 415, 365, 208 };
                int[] ys = { 78, 182, 299, 245, 92, 66 };
                for (int i = 0; i < xs.Length; i++)
                {
                    int next = (i + 1) % xs.Length;
                    Line(pixels, width, height, xs[i], ys[i], xs[next], ys[next], dim, 1);
                    Circle(pixels, width, height, xs[i], ys[i], 8, bright);
                    Circle(pixels, width, height, xs[i], ys[i], 3, bright);
                }
                Line(pixels,width,height,164,182,365,92,dim,1);
                for(int i=0;i<7;i++) Line(pixels,width,height,35,330-i*6,110+i*10,330-i*6,dim,1);
            }
            else if (variant == 1)
            {
                var random = new System.Random(33);
                for (int i = 0; i < 12500; i++)
                {
                    int index = random.Next(pixels.Length); pixels[index] += new Color(.015f,.03f,.03f);
                }
                Line(pixels,width,height,0,90,170,175,dim,1);Line(pixels,width,height,170,175,315,125,dim,1);Line(pixels,width,height,315,125,511,208,dim,1);
                Line(pixels,width,height,92,68,92,195,bright,2);Line(pixels,width,height,420,68,420,195,bright,2);
                Line(pixels,width,height,92,190,420,190,bright,2);Line(pixels,width,height,92,80,420,80,dim,1);
                for(int x=110;x<420;x+=20)Line(pixels,width,height,x,80,x,190,dim,1);
                Rect(pixels,width,height,148,190,213,60,new Color(.05f,.09f,.09f));
                Line(pixels,width,height,140,250,250,310,dim,2);Line(pixels,width,height,250,310,370,250,dim,2);
                Rect(pixels,width,height,233,201,31,43,dim);
            }
            else
            {
                for(int i=0;i<4;i++)
                {
                    int y=82+i*63;
                    Line(pixels,width,height,40,y,470,y,dim,1);
                    Circle(pixels,width,height,55,y+24,4,dim);
                    for(int k=0;k<10;k++)Line(pixels,width,height,95+k*12,y+18,95+k*12,y+26,dim,1);
                }
                Line(pixels,width,height,30,340,480,340,bright,1);
            }
            texture.SetPixels(pixels);texture.Apply(false,true);return texture;
        }

        private static void Put(Color[] p,int w,int h,int x,int y,Color c){if(x>=0&&x<w&&y>=0&&y<h)p[y*w+x]=c;}
        private static void Rect(Color[] p,int w,int h,int x,int y,int rw,int rh,Color c){for(int j=y;j<y+rh;j++)for(int i=x;i<x+rw;i++)Put(p,w,h,i,j,c);}
        private static void Circle(Color[] p,int w,int h,int cx,int cy,int radius,Color c)
        {
            for(int y=-radius;y<=radius;y++)for(int x=-radius;x<=radius;x++)if(Mathf.Abs(x*x+y*y-radius*radius)<radius*2)Put(p,w,h,cx+x,cy+y,c);
        }
        private static void Line(Color[] p,int w,int h,int x0,int y0,int x1,int y1,Color c,int thickness)
        {
            int steps=Mathf.Max(Mathf.Abs(x1-x0),Mathf.Abs(y1-y0));
            for(int i=0;i<=steps;i++)
            {
                float t=steps==0?0:i/(float)steps;int x=Mathf.RoundToInt(Mathf.Lerp(x0,x1,t)),y=Mathf.RoundToInt(Mathf.Lerp(y0,y1,t));
                Rect(p,w,h,x,y,thickness,thickness,c);
            }
        }
    }
}
