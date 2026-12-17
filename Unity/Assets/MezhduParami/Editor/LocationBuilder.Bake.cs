using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MezhduParami.Editor
{
    // Keep authoring coordinates in the original 1254-unit drawing. Only the baked
    // colour layer changes resolution. Furniture and its shadows remain separate.
    public static partial class LocationBuilder
    {
        private const int Density = 2;
        private const int Resolution = (int)Side * Density;
        private const string HD = Root + "Art/Locations/HD/";
        private const string Furniture = Root + "Art/CampusParts/";

        [MenuItem("Между парами/Запечь карты в двойном разрешении")]
        public static void BakeMaps()
        {
            Directory.CreateDirectory(HD);
            var floors = ReadPixels(Root + "Editor/FloorAtlas.png");
            foreach (string name in new[] { "Dorm", "Academic", "City" })
            {
                var original = ReadPixels(Root + "Art/Locations/" + name + ".png");
                var pixels = Magnify(original);
                RestoreEdges(pixels);
                var sheet = new Surface(pixels, floors);
                if (name == "Dorm") sheet.Dorm();
                if (name == "Academic") sheet.Academic();
                if (name == "City") sheet.City();
                Store(HD + name + ".png", Resolution, Resolution, pixels);
            }

            var shadow = new Color32[128*64];
            for (int y = 0; y < 64; y++)
            for (int x = 0; x < 128; x++)
            {
                float dx = (x - 63.5f) / 64f, dy = (y - 31.5f) / 32f;
                float alpha = Mathf.SmoothStep(1, 0, dx*dx + dy*dy);
                shadow[y*128+x] = new Color32(38, 21, 29, (byte)(alpha*142));
            }
            Store(Furniture + "Contact.png", 128, 64, shadow);
            AssetDatabase.Refresh();
        }

        private static Color32[] ReadPixels(string path)
        {
            var image = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                if (!image.LoadImage(File.ReadAllBytes(path)) || image.width != Side || image.height != Side)
                    throw new InvalidDataException(path);
                return image.GetPixels32();
            }
            finally { Object.DestroyImmediate(image); }
        }

        private static void Store(string path, int width, int height, Color32[] pixels)
        {
            var image = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                image.SetPixels32(pixels);
                image.Apply();
                File.WriteAllBytes(path, image.EncodeToPNG());
            }
            finally { Object.DestroyImmediate(image); }
        }

        // Two separable cubic passes at +/- 1/4 texel. Limit overshoot at hard
        // outlines to retain the thin ink lines without bright ringing.
        private static Color32[] Magnify(Color32[] src)
        {
            int side = (int)Side;
            var rows = new Color32[Resolution * side];
            var result = new Color32[Resolution * Resolution];
            byte Channel(int a, int b, int c, int d)
            {
                int value = (-27*a + 225*b + 67*c - 9*d + 128) >> 8;
                return (byte)Math.Clamp(value, Math.Max(0, Math.Min(b,c)-5), Math.Min(255, Math.Max(b,c)+5));
            }
            Color32 Sample(Color32[] from, int pos, int step, int i)
            {
                var a = from[i > 0 ? pos-step : pos];
                var b = from[pos];
                var c = from[i < side-1 ? pos+step : pos];
                var d = i < side-2 ? from[pos+2*step] : c;
                return new Color32(Channel(a.r,b.r,c.r,d.r), Channel(a.g,b.g,c.g,d.g), Channel(a.b,b.b,c.b,d.b),255);
            }
            for (int y = 0; y < side; y++)
            for (int x = 0; x < side; x++)
            {
                int p = y*side+x;
                rows[2*p] = Sample(src,p,-1,side-1-x);
                rows[2*p+1] = Sample(src,p,1,x);
            }
            for (int y = 0; y < side; y++)
            for (int x = 0; x < Resolution; x++)
            {
                int p = y*Resolution+x;
                result[2*y*Resolution+x] = Sample(rows,p,-Resolution,side-1-y);
                result[(2*y+1)*Resolution+x] = Sample(rows,p,Resolution,y);
            }
            return result;
        }

        // Work in perceptual RGB before the new floors and props are composited.
        // Pull the stroke towards the local light/dark side, limiting overshoot
        // separately on each channel. Flat painted gradients remain untouched.
        private static void RestoreEdges(Color32[] map)
        {
            var input = (Color32[])map.Clone();
            int w = Resolution;
            byte Enhance(int center, int l, int r, int u, int d, int broad)
            {
                int min = Math.Min(Math.Min(l,r), Math.Min(u,d));
                int max = Math.Max(Math.Max(l,r), Math.Max(u,d));
                if (max - min < 9) return (byte)center;
                float high = center - (l+r+u+d)*.25f;
                float detail = high*.85f + (center - broad*.25f)*.38f;
                int low = Math.Max(0, Math.Min(center,min)-6);
                int top = Math.Min(255, Math.Max(center,max)+6);
                return (byte)Math.Clamp(center + (int)Math.Clamp(detail,-25f,25f), low, top);
            }
            for (int y = 4; y < w-4; y++)
            for (int x = 4; x < w-4; x++)
            {
                int i = y*w+x;
                Color32 c = input[i], a = input[i-2], b = input[i+2], n = input[i-2*w], s = input[i+2*w];
                Color32 p = input[i-4], q = input[i+4], h = input[i-4*w], k = input[i+4*w];
                map[i] = new Color32(
                    Enhance(c.r,a.r,b.r,n.r,s.r,p.r+q.r+h.r+k.r),
                    Enhance(c.g,a.g,b.g,n.g,s.g,p.g+q.g+h.g+k.g),
                    Enhance(c.b,a.b,b.b,n.b,s.b,p.b+q.b+h.b+k.b),255);
            }
        }

        private sealed class Surface
        {
            private readonly Color32[] pixels;
            private readonly Color32[] atlas;
            private float grassTint = 1;
            private enum Finish { Oak, Stone, Carpet, Grass }

            public Surface(Color32[] map, Color32[] textures)
            {
                pixels = map;
                atlas = textures;
            }

            private int Index(int x, int y) => (Resolution - 1 - y) * Resolution + x;

            // Cut a clean stretch of floor along the boards. Both ends are sampled
            // on the same scanline so existing light pools and joins continue across it.
            private void Extend(int left, int top, int right, int bottom)
            {
                for (int y = top*Density; y < bottom*Density; y++)
                for (int x = left*Density; x < right*Density; x++)
                {
                    float t = (x / (float)Density - left) / (right - left);
                    pixels[Index(x,y)] = Color32.Lerp(pixels[Index(left*Density-1,y)],pixels[Index(right*Density,y)],t);
                }
            }

            private void Panel(Finish finish, int l, int t, int r, int b, float exposure = 1)
            {
                int ox = ((int)finish % 2)*627, oy = ((int)finish / 2)*627;
                bool grass = finish == Finish.Grass;
                for (int y = t*Density; y < b*Density; y++)
                for (int x = l*Density; x < r*Density; x++)
                {
                    float u = ((x+.5f)/Density-l)/(r-l), v = ((y+.5f)/Density-t)/(b-t);
                    float dx = Mathf.Min(u,1-u)*(r-l), dy = Mathf.Min(v,1-v)*(b-t);
                    float edge = Mathf.Min(dx,dy);
                    var sample = atlas[(1253-oy-3-(int)(v*621))*1254+ox+3+(int)(u*621)];
                    Color color = sample;
                    float light = .81f + .3f * Mathf.Sin(u*Mathf.PI) * Mathf.Sin(v*2.35f);
                    if (finish == Finish.Stone) color = new Color(color.r, color.g*1.068f, color.b*1.14f);
                    if (finish == Finish.Oak) color = new Color(color.r, color.g*.93f, color.b*1.16f);
                    if (grass)
                    {
                        color = new Color(color.r*grassTint, color.g*.95f, color.b*1.32f);
                        light = 1;
                    }
                    else
                    {
                        light -= .24f * Mathf.Exp(-edge*.16f);
                        light -= .13f * Mathf.Exp(-v*7);
                    }
                    color *= exposure * light;
                    color.a = 1;
                    int index = Index(x,y);
                    pixels[index] = grass ? Color.Lerp(pixels[index], color, Mathf.SmoothStep(0,1,edge/10)) : color;
                }
            }

            // Copy an adjacent uninterrupted section of wall across a false doorway.
            private void CloseGap(int l, int t, int r, int b, int sourceX)
            {
                for (int y = t*Density; y < b*Density; y++)
                for (int x = l*Density; x < r*Density; x++)
                    pixels[Index(x,y)] = pixels[Index(x+(sourceX-l)*Density,y)];
            }

            private void BackWall(int left, int right)
            {
                for (int y = 105*Density; y < 146*Density; y++)
                for (int x = left*Density; x < right*Density; x++)
                {
                    float u = (x/(float)Density-left)/(right-left);
                    float v = (y/(float)Density-105)/41;
                    Color c = Color.Lerp(new Color(.54f,.45f,.42f), new Color(.93f,.81f,.68f),
                        .12f + .80f * Mathf.Sin(u*Mathf.PI) - .2f*v);
                    if (v > .89f) c = v < .92f ? new Color(.72f,.51f,.35f) : new Color(.31f,.20f,.15f);
                    pixels[Index(x,y)] = c;
                }
            }

            public void Dorm()
            {
                // The gym is contained in the north wing. Its old equipment in
                // the corridor is replaced by a run of the existing hall tiles.
                BackWall(166,359);
                Panel(Finish.Carpet,166,146,359,277,1.14f);
                for (int x = 181; x < 309; x += 32) CloseGap(x,290,x+32,391,309);
                CloseGap(169,290,181,391,329);

                // A short continuous wall fascia beneath the gym, above the vending bay.
                for (int y = 288*Density; y < 320*Density; y++)
                for (int x = 168*Density; x < 299*Density; x++)
                    pixels[Index(x,y)] = (y < 580 || y >= 637 || x > 594)
                        ? new Color(.30f,.23f,.23f)
                        : Color.Lerp(new Color(.49f,.41f,.39f),new Color(.73f,.62f,.56f), (y-580)/60f);
                BackWall(766,1121);
                Panel(Finish.Oak,766,146,1121,329,.82f);
                // Twin rooms and a shared vestibule. The only beds are in the north wing.
                Panel(Finish.Oak,384,146,550,276);
                Panel(Finish.Oak,575,146,739,276);
                BackWall(384,550);
                BackWall(575,739);
                for (int x = 730; x < 842; x += 8) CloseGap(x,404,x+8,415,548);
                CloseGap(959,407,989,415,1060);
                CloseGap(934,492,940,600,940);
                Panel(Finish.Stone,669,415,935,648,1.05f);
                Panel(Finish.Carpet,955,415,1152,648,1.08f);
                Panel(Finish.Grass,217,455,315,532);
                Panel(Finish.Grass,618,790,701,837);
                Panel(Finish.Grass,971,748,1061,802);
                Panel(Finish.Grass,962,950,1052,1004);
                Panel(Finish.Grass,1066,903,1185,1036);
                Panel(Finish.Grass,1133,985,1214,1039);
            }

            public void Academic()
            {
                grassTint = 1.11f;
                Extend(268,154,383,197);
                Panel(Finish.Oak,141,196,493,356);
                Panel(Finish.Oak,820,184,1115,356);
                Panel(Finish.Stone,518,179,793,356);
                Panel(Finish.Oak,822,581,1160,700);
                // Continue the upper wall, including the horizontal light rail.
                Extend(949,477,1011,511);
                foreach (int x in new[] { 386, 829 })
                foreach (int y in new[] { 902, 970 })
                    Panel(Finish.Grass,x-47,y-27,x+47,y+27);
                Panel(Finish.Grass,890,811,1028,968);
                Panel(Finish.Grass,395,825,469,888);
                Panel(Finish.Grass,746,825,821,888);
                Panel(Finish.Grass,207,814,307,943);
            }

            public void City()
            {
                grassTint = 1.06f;
                Extend(172,232,256,347);
                Extend(284,232,367,347);
                Extend(839,238,924,359);
                Extend(555,228,697,365);
                Extend(232,754,345,827);
                Extend(232,827,268,831);
                Panel(Finish.Grass,732,673,821,725);
                Panel(Finish.Grass,925,673,1011,725);
                Panel(Finish.Grass,656,836,744,890);
                Panel(Finish.Grass,998,836,1086,890);
            }
        }
    }
}
