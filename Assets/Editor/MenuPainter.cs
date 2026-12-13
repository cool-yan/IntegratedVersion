using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// The painted art the menus and the office window use. Everything here is drawn in
// software: a misty lagoon at night for the menu, and a sunlit reserve for the view
// out of the office door. Both are written out as PNGs and imported.
public static class MenuPainter
{
    // ================= a small software canvas =================

    class Pic
    {
        public readonly int W, H;
        public readonly Color[] px;

        public Pic(int w, int h) { W = w; H = h; px = new Color[w * h]; }

        public Color Get(int x, int y) { return px[y * W + x]; }
        public void Set(int x, int y, Color c) { px[y * W + x] = c; }

        public void Over(int x, int y, Color src)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            float a = src.a;
            if (a <= 0.0005f) return;
            int i = y * W + x;
            if (a >= 0.999f) { px[i] = new Color(src.r, src.g, src.b, 1f); return; }
            Color d = px[i];
            float oa = a + d.a * (1f - a);
            float k = 1f / Mathf.Max(1e-5f, oa);
            px[i] = new Color(
                (src.r * a + d.r * d.a * (1f - a)) * k,
                (src.g * a + d.g * d.a * (1f - a)) * k,
                (src.b * a + d.b * d.a * (1f - a)) * k, oa);
        }

        // additive light: what makes a lamp look like a lamp
        public void Add(int x, int y, Color c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            int i = y * W + x;
            Color p = px[i];
            px[i] = new Color(Mathf.Min(1f, p.r + c.r * a),
                              Mathf.Min(1f, p.g + c.g * a),
                              Mathf.Min(1f, p.b + c.b * a), 1f);
        }

        // multiply the whole picture, used for vignettes and the dark side of the menu
        public void Shade(int x, int y, float k)
        {
            int i = y * W + x;
            Color p = px[i];
            px[i] = new Color(p.r * k, p.g * k, p.b * k, p.a);
        }

        // Paint a shape described by a signed distance function: negative inside.
        // The box is only an optimisation for small shapes; leave it empty to fill all.
        public void Fill(Func<Vector2, float> sd, Color c, float feather, Rect box)
        {
            int x0 = 0, x1 = W, y0 = 0, y1 = H;
            if (box.width > 0f && box.height > 0f)
            {
                x0 = Mathf.Max(0, Mathf.FloorToInt(box.xMin - feather));
                x1 = Mathf.Min(W, Mathf.CeilToInt(box.xMax + feather));
                y0 = Mathf.Max(0, Mathf.FloorToInt(box.yMin - feather));
                y1 = Mathf.Min(H, Mathf.CeilToInt(box.yMax + feather));
            }
            for (int y = y0; y < y1; y++)
                for (int x = x0; x < x1; x++)
                {
                    float d = sd(new Vector2(x + 0.5f, y + 0.5f));
                    if (d > feather * 0.5f) continue;
                    float a = Mathf.Clamp01(0.5f - d / feather);
                    if (a <= 0f) continue;
                    Over(x, y, new Color(c.r, c.g, c.b, c.a * a));
                }
        }

        public Texture2D ToTexture()
        {
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.SetPixels(px);
            t.Apply();
            return t;
        }
    }

    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    // a smooth, repeatable ridge line in 0..1
    static float Ridge(float u, float seed)
    {
        return 0.5f
             + 0.24f * Mathf.Sin(u * 6.1f + seed * 1.7f)
             + 0.14f * Mathf.Sin(u * 13.7f + seed * 2.3f)
             + 0.08f * Mathf.Sin(u * 29.3f + seed * 5.1f)
             + 0.05f * Mathf.Sin(u * 61.7f + seed * 9.4f);
    }

    // soft round light. The falloff is Gaussian so overlapping lights add up smoothly.
    static void Glow(Pic pic, Vector2 c, float r, Color col, float a)
    {
        int x0 = Mathf.Max(0, (int)(c.x - r * 2.8f)), x1 = Mathf.Min(pic.W, (int)(c.x + r * 2.8f) + 1);
        int y0 = Mathf.Max(0, (int)(c.y - r * 2.8f)), y1 = Mathf.Min(pic.H, (int)(c.y + r * 2.8f) + 1);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float dx = (x + 0.5f - c.x) / r, dy = (y + 0.5f - c.y) / r;
                float f = Mathf.Exp(-(dx * dx + dy * dy) * 2.0f);
                if (f < 0.003f) continue;
                pic.Add(x, y, col, a * f);
            }
    }

    // ================= the menu: a misty lagoon at night =================

    static readonly Color LampWarm = new Color(1.00f, 0.76f, 0.42f);

    public static Sprite MenuBackdrop()
    {
        const int W = 1920, H = 1080;
        var pic = new Pic(W, H);
        var rnd = new System.Random(7717);

        const float Horizon = 0.415f;
        float hy = H * Horizon;

        // ---- sky ----
        var skyTop = new Color(0.016f, 0.026f, 0.051f);
        var skyMid = new Color(0.043f, 0.086f, 0.114f);
        var skyLow = new Color(0.118f, 0.176f, 0.180f);

        for (int y = 0; y < H; y++)
        {
            float t = y / (float)H;
            Color c;
            if (t >= Horizon)
            {
                float u = Mathf.InverseLerp(Horizon, 1f, t);
                c = Color.Lerp(skyLow, skyMid, Mathf.Pow(u, 0.55f));
                c = Color.Lerp(c, skyTop, Mathf.Pow(u, 1.9f));
            }
            else c = skyLow;
            for (int x = 0; x < W; x++) pic.Set(x, y, c);
        }

        // ---- stars, thinning out as they come down to the haze ----
        for (int i = 0; i < 340; i++)
        {
            float sx = (float)rnd.NextDouble() * W;
            float sy = hy + (float)rnd.NextDouble() * (H - hy) * 0.95f;
            float k = Mathf.InverseLerp(hy, H, sy);
            float a = (0.05f + (float)rnd.NextDouble() * 0.30f) * (0.25f + 0.75f * k * k);
            var col = Color.Lerp(new Color(0.72f, 0.82f, 1f), new Color(1f, 0.94f, 0.84f), (float)rnd.NextDouble());
            pic.Over((int)sx, (int)sy, new Color(col.r, col.g, col.b, a));
            if (rnd.NextDouble() > 0.93) Glow(pic, V(sx, sy), 3.5f, col, a * 0.55f);
        }

        // ---- the moon, high on the right where the menu text never reaches ----
        var moonAt = V(W * 0.735f, H * 0.815f);
        Glow(pic, moonAt, 250f, new Color(0.62f, 0.74f, 0.92f), 0.20f);
        Glow(pic, moonAt, 96f, new Color(0.82f, 0.90f, 1.00f), 0.34f);
        Glow(pic, moonAt, 34f, new Color(1f, 1f, 1f), 0.55f);
        // a couple of soft craters so it is not a flat disc
        Glow(pic, moonAt + V(-12f, 9f), 11f, new Color(0.55f, 0.64f, 0.78f), 0.10f);
        Glow(pic, moonAt + V(9f, -11f), 8f, new Color(0.55f, 0.64f, 0.78f), 0.09f);

        // ---- long thin clouds lit from below ----
        for (int i = 0; i < 9; i++)
        {
            float cy = hy + H * (0.02f + (float)rnd.NextDouble() * 0.30f);
            float cx = (float)rnd.NextDouble() * W;
            float cw = 220f + (float)rnd.NextDouble() * 620f;
            float ch = 12f + (float)rnd.NextDouble() * 34f;
            float a = 0.035f + (float)rnd.NextDouble() * 0.070f;
            var lit = new Color(0.62f, 0.72f, 0.82f);
            var box = new Rect(cx - cw, cy - ch * 3f, cw * 2f, ch * 6f);
            pic.Fill(p =>
            {
                float dx = (p.x - cx) / cw, dy = (p.y - cy) / ch;
                float wob = Mathf.Sin(p.x * 0.011f + i) * ch * 0.5f;
                float d2 = dx * dx + Mathf.Pow((p.y - cy - wob) / ch, 2f);
                return (d2 - 1f) * ch;
            }, new Color(lit.r, lit.g, lit.b, a), 26f, box);
        }

        // ---- hills, far to near ----
        HillRow(pic, hy, 0.135f, 1.7f, new Color(0.086f, 0.137f, 0.157f), new Color(0.098f, 0.149f, 0.169f));
        HillRow(pic, hy, 0.082f, 4.3f, new Color(0.055f, 0.098f, 0.114f), new Color(0.075f, 0.125f, 0.137f));

        // ---- the far shore: a broken line of pines ----
        var treeCol = new Color(0.031f, 0.063f, 0.075f);
        for (int i = 0; i < 190; i++)
        {
            float x = (float)rnd.NextDouble() * W;
            float h = 16f + (float)rnd.NextDouble() * 46f;
            float w = h * (0.24f + (float)rnd.NextDouble() * 0.16f);
            Pine(pic, x, hy + 1f, h, w, treeCol, (float)rnd.NextDouble());
        }
        // a few taller ones standing clear of the mass
        for (int i = 0; i < 14; i++)
        {
            float x = (float)rnd.NextDouble() * W;
            float h = 62f + (float)rnd.NextDouble() * 46f;
            Pine(pic, x, hy + 1f, h, h * 0.26f, treeCol, (float)rnd.NextDouble());
        }

        // ---- the water: mirrors what is above it, then ripples ----
        for (int y = 0; y < (int)hy; y++)
        {
            float depth = (hy - y) / hy;                       // 0 at the far shore, 1 at our feet
            float mirror = hy + (hy - y);
            for (int x = 0; x < W; x++)
            {
                float wob = (Mathf.PerlinNoise(x * 0.010f, y * 0.055f) - 0.5f) * (14f + 60f * depth);
                int sx = Mathf.Clamp(x + Mathf.RoundToInt(wob), 0, W - 1);
                int sy = Mathf.Clamp((int)mirror, 0, H - 1);

                // Reflections are smeared sideways by the ripple, so read a few neighbours
                // and average them. It softens the mirror and stops a single dark column in
                // the source from being traced back down through the water as a hairline.
                Color above = Color.Lerp(pic.Get(sx, sy),
                                         (pic.Get(Mathf.Max(0, sx - 2), sy) + pic.Get(Mathf.Min(W - 1, sx + 2), sy)
                                          + pic.Get(sx, sy)) / 3f, 0.65f);

                // the further away a ripple is, the more it smears
                Color mirrorCol = Color.Lerp(above, Color.Lerp(skyLow, treeCol, 0.35f), 0.35f + 0.35f * depth);
                Color deep = Color.Lerp(new Color(0.043f, 0.078f, 0.090f),
                                        new Color(0.016f, 0.031f, 0.043f), depth);
                Color c = Color.Lerp(mirrorCol, deep, 0.28f + 0.52f * depth * depth);
                pic.Set(x, y, c);
            }
        }

        // ripples: thin horizontal catches of light
        for (int i = 0; i < 900; i++)
        {
            float y = (float)rnd.NextDouble() * hy;
            float depth = (hy - y) / hy;
            float x = (float)rnd.NextDouble() * W;
            float len = 20f + (float)rnd.NextDouble() * (60f + 260f * depth);
            float a = (0.02f + (float)rnd.NextDouble() * 0.07f) * (0.4f + 0.6f * (1f - depth));
            int yy = (int)y;
            for (int k = 0; k < (int)len; k++)
            {
                int xx = (int)x + k;
                if (xx < 0 || xx >= W) break;
                float edge = Mathf.Sin(k / len * Mathf.PI);
                pic.Add(xx, yy, new Color(0.60f, 0.78f, 0.85f), a * edge);
            }
        }

        // ---- the moon's road on the water ----
        for (int y = 0; y < (int)hy; y++)
        {
            float depth = (hy - y) / hy;
            float wob = Mathf.Sin(y * 0.05f) * 22f * depth + Mathf.Sin(y * 0.013f) * 40f * depth;
            float halfWidth = 26f + 190f * depth;
            for (int x = (int)(moonAt.x + wob - halfWidth); x <= (int)(moonAt.x + wob + halfWidth); x++)
            {
                if (x < 0 || x >= W) continue;
                float d = Mathf.Abs(x - (moonAt.x + wob)) / halfWidth;
                float a = Mathf.Pow(1f - d, 1.6f) * 0.16f * (0.35f + 0.65f * (1f - depth));
                if (a <= 0.001f) continue;
                float flick = 0.55f + 0.45f * Mathf.PerlinNoise(x * 0.05f, y * 0.35f);
                pic.Add(x, y, new Color(0.72f, 0.84f, 0.98f), a * flick);
            }
        }

        // ---- mist lying on the water ----
        for (int i = 0; i < 7; i++)
        {
            float my = hy - hy * (0.03f + (float)rnd.NextDouble() * 0.55f);
            float mh = 12f + (float)rnd.NextDouble() * 40f;
            float ma = 0.030f + (float)rnd.NextDouble() * 0.045f;
            for (int y = (int)(my - mh * 3f); y < (int)(my + mh * 3f); y++)
            {
                if (y < 0 || y >= H) continue;
                float dy = (y - my) / mh;
                float row = Mathf.Exp(-dy * dy * 0.9f);
                if (row < 0.004f) continue;
                for (int x = 0; x < W; x++)
                {
                    float n = 0.55f + 0.45f * Mathf.PerlinNoise(x * 0.0035f + i * 13f, y * 0.02f);
                    pic.Over(x, y, new Color(0.62f, 0.72f, 0.78f, ma * row * n));
                }
            }
        }

        // ---- the station lamp on the far bank, and its warmth on the water ----
        var lampAt = V(W * 0.845f, hy + 26f);
        Glow(pic, lampAt, 190f, LampWarm, 0.16f);
        Glow(pic, lampAt, 46f, new Color(1f, 0.90f, 0.66f), 0.62f);
        Glow(pic, lampAt, 13f, new Color(1f, 1f, 0.95f), 0.85f);
        for (int y = 0; y < (int)hy; y++)
        {
            float depth = (hy - y) / hy;
            float halfWidth = 10f + 40f * depth;
            for (int x = (int)(lampAt.x - halfWidth); x <= (int)(lampAt.x + halfWidth); x++)
            {
                if (x < 0 || x >= W) continue;
                float d = Mathf.Abs(x - lampAt.x) / halfWidth;
                float a = Mathf.Pow(1f - d, 2f) * 0.14f * (1f - depth);
                if (a <= 0.001f) continue;
                float flick = 0.5f + 0.5f * Mathf.PerlinNoise(x * 0.07f, y * 0.4f);
                pic.Add(x, y, LampWarm, a * flick);
            }
        }

        // ---- fireflies drifting over the near water ----
        for (int i = 0; i < 34; i++)
        {
            float fx = (float)rnd.NextDouble() * W;
            float fy = (float)rnd.NextDouble() * hy * 0.55f;
            float a = 0.10f + (float)rnd.NextDouble() * 0.22f;
            Glow(pic, V(fx, fy), 3.5f + (float)rnd.NextDouble() * 2.5f, new Color(1f, 0.84f, 0.42f), a);
            pic.Over((int)fx, (int)fy, new Color(1f, 0.94f, 0.74f, Mathf.Min(1f, a * 2.2f)));
        }

        // ---- reeds at our feet: clumps of blades along the very bottom ----
        for (int clump = 0; clump < 34; clump++)
        {
            float cx = (float)rnd.NextDouble() * W;
            // keep the menu column clear, but let a few edge in for depth
            if (cx < W * 0.34f && rnd.NextDouble() < 0.80) continue;
            int blades = 5 + rnd.Next(6);
            for (int b = 0; b < blades; b++)
            {
                float rx = cx + ((float)rnd.NextDouble() - 0.5f) * 90f;
                float rh = 26f + (float)rnd.NextDouble() * 78f;
                float bend = ((float)rnd.NextDouble() - 0.5f) * 34f;
                float a = 0.45f + (float)rnd.NextDouble() * 0.45f;
                var col = new Color(0.014f, 0.024f, 0.028f);
                int n = Mathf.Max(4, (int)(rh / 3f));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n;
                    float x = rx + bend * t * t;
                    float y = rh * t;
                    float fade = a * (1f - 0.55f * t);
                    pic.Over((int)x, (int)y, new Color(col.r, col.g, col.b, fade));
                    pic.Over((int)x + 1, (int)y, new Color(col.r, col.g, col.b, fade * 0.55f));
                }
            }
        }

        // ---- night settles in: vignette, and shade behind the menu ----
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float nx = (x - W * 0.5f) / (W * 0.5f);
                float ny = (y - H * 0.5f) / (H * 0.5f);
                float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.82f);
                float v = 1f - 0.58f * Mathf.Pow(d, 2.2f);
                float lx = Mathf.Clamp01(x / (W * 0.52f));
                v *= 1f - Mathf.Pow(1f - lx, 1.9f) * 0.40f;
                pic.Shade(x, y, v);
            }

        return SaveSprite("Assets/UI/MenuBackdrop.png", pic, 2048);
    }

    // one band of hills standing on the horizon
    static void HillRow(Pic pic, float hy, float amount, float seed, Color near, Color far)
    {
        for (int x = 0; x < pic.W; x++)
        {
            float u = x / (float)pic.W;
            float top = hy + pic.H * amount * Ridge(u, seed);
            for (int y = (int)hy; y < top; y++)
            {
                // the higher up the slope, the closer to the sky colour: aerial perspective
                float k = Mathf.InverseLerp(hy, top, y);
                Color c = Color.Lerp(near, far, Mathf.Pow(k, 0.6f) * 0.55f);
                pic.Set(x, y, Color.Lerp(pic.Get(x, y), c, 0.92f));
            }
        }
    }

    // a conifer: a stack of narrowing triangles
    static void Pine(Pic pic, float cx, float baseY, float h, float w, Color col, float jitter)
    {
        for (int y = 0; y < (int)h; y++)
        {
            float t = y / h;
            // three tiers, each flaring out and then cutting back in
            float tier = (t * 3f) % 1f;
            float half = w * (1f - t) * (0.55f + 0.45f * (1f - tier)) * (0.85f + 0.3f * jitter);
            float slant = Mathf.Sin(y * 0.4f + jitter * 9f) * 0.6f;
            for (int x = (int)(cx - half); x <= (int)(cx + half); x++)
                pic.Over(x, (int)(baseY + y), col);
            pic.Over((int)(cx + slant), (int)(baseY + y), col);
        }
    }

    // ================= the view out of the office door =================

    public static Texture2D DoorView()
    {
        // 4:1. It is only ever the sky and the far hills: the ground in front of it is
        // the real thing, so this has to stay low and wide to sit behind it.
        const int W = 3072, H = 768;
        var pic = new Pic(W, H);
        var rnd = new System.Random(3311);

        const float GroundLine = 0.13f;       // where the far edge of the real ground meets it
        float gy = H * GroundLine;

        // ---- afternoon sky ----
        var top = new Color(0.396f, 0.608f, 0.752f);
        var mid = new Color(0.643f, 0.780f, 0.855f);
        var low = new Color(0.909f, 0.925f, 0.847f);

        for (int y = 0; y < H; y++)
        {
            float t = y / (float)H;
            Color c = Color.Lerp(low, mid, Mathf.Pow(t, 0.75f));
            c = Color.Lerp(c, top, Mathf.Pow(t, 1.6f));
            for (int x = 0; x < W; x++) pic.Set(x, y, c);
        }

        // ---- sun haze, low on the left ----
        var sun = V(W * 0.19f, H * 0.30f);
        Glow(pic, sun, 620f, new Color(1.00f, 0.93f, 0.78f), 0.26f);
        Glow(pic, sun, 190f, new Color(1.00f, 0.97f, 0.90f), 0.30f);

        // ---- soft cloud banks ----
        for (int i = 0; i < 16; i++)
        {
            float cx = (float)rnd.NextDouble() * W;
            float cy = H * (0.42f + (float)rnd.NextDouble() * 0.42f);
            float cw = 160f + (float)rnd.NextDouble() * 420f;
            float ch = 26f + (float)rnd.NextDouble() * 60f;
            float a = 0.06f + (float)rnd.NextDouble() * 0.13f;
            var box = new Rect(cx - cw, cy - ch * 3f, cw * 2f, ch * 6f);
            pic.Fill(p =>
            {
                float dx = (p.x - cx) / cw;
                float wob = Mathf.Sin(p.x * 0.006f + i * 2.1f) * ch * 0.6f;
                float dy = (p.y - cy - wob) / ch;
                return (dx * dx + dy * dy - 1f) * ch;
            }, new Color(1f, 0.99f, 0.97f, a), 34f, box);
        }

        // ---- three ranges of hills, each hazier than the one in front of it ----
        RangeRow(pic, gy, 0.30f, 9.1f, new Color(0.51f, 0.63f, 0.66f), new Color(0.70f, 0.79f, 0.80f));
        RangeRow(pic, gy, 0.185f, 3.4f, new Color(0.36f, 0.49f, 0.42f), new Color(0.62f, 0.73f, 0.70f));
        RangeRow(pic, gy, 0.095f, 6.8f, new Color(0.22f, 0.35f, 0.26f), new Color(0.47f, 0.61f, 0.50f));

        // ---- a far treeline standing on the ground line, in two depths so it is not
        //      one long row of the same blob ----
        var treeFar = new Color(0.263f, 0.361f, 0.259f);
        var treeNear = new Color(0.129f, 0.222f, 0.145f);

        for (int band = 0; band < 2; band++)
        {
            var col = band == 0 ? treeFar : treeNear;
            float baseY = gy + (band == 0 ? H * 0.028f : 2f);
            float scale = band == 0 ? 0.75f : 1.25f;
            float alpha = band == 0 ? 0.9f : 1f;

            for (int i = 0; i < 620; i++)
            {
                float x = (float)rnd.NextDouble() * W;
                // thin the far band out, so the near one shows through in places
                if (band == 0 && Mathf.PerlinNoise(x * 0.0016f, 0.5f) < 0.42f) continue;
                // clearings, and clumps that are taller than their neighbours
                if (Mathf.PerlinNoise(x * 0.0007f, 11f + band * 5f) < 0.30f) continue;
                float clump = 0.35f + 1.7f * Mathf.PerlinNoise(x * 0.0026f, 3f + band * 9f);
                float h = (9f + (float)rnd.NextDouble() * 34f) * scale * clump;
                RoundTree(pic, x, baseY, h, h * (0.9f + (float)rnd.NextDouble() * 0.6f), col, alpha);
            }
            for (int i = 0; i < 46; i++)
            {
                float x = (float)rnd.NextDouble() * W;
                if (Mathf.PerlinNoise(x * 0.0007f, 11f + band * 5f) < 0.30f) continue;
                float clump = 0.5f + 1.3f * Mathf.PerlinNoise(x * 0.0026f, 3f + band * 9f);
                float h = (30f + (float)rnd.NextDouble() * 50f) * scale * clump;
                Pine(pic, x, baseY, h, h * 0.26f, col, (float)rnd.NextDouble());
            }
        }

        // ---- the strip below the treeline. The real ground plane covers all but a
        //      sliver of it, so it only has to avoid drawing attention ----
        var fieldFar = new Color(0.482f, 0.596f, 0.384f);
        var fieldNear = new Color(0.427f, 0.541f, 0.310f);
        for (int y = 0; y < (int)gy; y++)
        {
            float t = Mathf.InverseLerp(0f, gy, y);          // 1 at the treeline
            for (int x = 0; x < W; x++)
            {
                float n = 0.94f + 0.10f * Mathf.PerlinNoise(x * 0.0025f, y * 0.05f);
                Color c = Color.Lerp(fieldNear, fieldFar, t);
                c = Color.Lerp(c, new Color(0.72f, 0.78f, 0.70f), Mathf.Pow(t, 3f) * 0.65f);
                pic.Set(x, y, new Color(c.r * n, c.g * n, c.b * n));
            }
        }

        // ---- haze along the horizon: soft, and with no hard edge ----
        for (int y = 0; y < H; y++)
        {
            float t = Mathf.InverseLerp(gy, gy + H * 0.30f, y);
            if (t <= 0f || t >= 1f) continue;
            float a = Mathf.Pow(1f - t, 2.4f) * 0.34f;
            for (int x = 0; x < W; x++)
                pic.Over(x, y, new Color(0.88f, 0.92f, 0.88f, a));
        }

        return SaveTexture("Assets/UI/DoorViewBackdrop.png", pic, 4096);
    }

    static void RangeRow(Pic pic, float gy, float amount, float seed, Color near, Color far)
    {
        for (int x = 0; x < pic.W; x++)
        {
            float u = x / (float)pic.W;
            float top = gy + pic.H * amount * Ridge(u, seed);
            for (int y = (int)gy; y < top; y++)
            {
                float k = Mathf.InverseLerp(gy, top, y);
                Color c = Color.Lerp(near, far, Mathf.Pow(k, 0.5f));
                pic.Set(x, y, c);
            }
        }
    }

    // a broadleaf: a clump of overlapping blobs
    static void RoundTree(Pic pic, float cx, float baseY, float h, float w, Color col, float alpha)
    {
        int n = 4 + (int)(h * 0.10f);
        var rnd = new System.Random((int)(cx * 7f) + (int)(h * 13f));
        for (int i = 0; i < n; i++)
        {
            float bx = cx + ((float)rnd.NextDouble() - 0.5f) * w * 0.9f;
            float by = baseY + h * (0.35f + (float)rnd.NextDouble() * 0.65f);
            float r = w * (0.30f + (float)rnd.NextDouble() * 0.34f);
            pic.Fill(p => (new Vector2(p.x - bx, p.y - by)).magnitude - r,
                     new Color(col.r, col.g, col.b, alpha), 3f,
                     new Rect(bx - r * 2f, by - r * 2f, r * 4f, r * 4f));
        }
    }

    // ---- import helpers ----

    static Sprite SaveSprite(string path, Pic pic, int maxSize)
    {
        WritePng(path, pic);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        var st = new TextureImporterSettings();
        imp.ReadTextureSettings(st);
        st.spriteMode = (int)SpriteImportMode.Single;
        st.spriteBorder = Vector4.zero;
        st.spriteMeshType = SpriteMeshType.FullRect;
        st.spriteGenerateFallbackPhysicsShape = false;
        imp.SetTextureSettings(st);
        imp.spriteBorder = Vector4.zero;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = maxSize;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Texture2D SaveTexture(string path, Pic pic, int maxSize)
    {
        WritePng(path, pic);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.filterMode = FilterMode.Bilinear;
        imp.mipmapEnabled = true;
        imp.alphaIsTransparency = false;
        imp.textureCompression = TextureImporterCompression.CompressedHQ;
        imp.maxTextureSize = maxSize;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void WritePng(string path, Pic pic)
    {
        var tex = pic.ToTexture();
        string full = Path.Combine(Directory.GetCurrentDirectory(), path);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
    }
}
