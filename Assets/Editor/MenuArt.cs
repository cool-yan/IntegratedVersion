using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Paints the main menu's pictures: the desert backdrop and the four species the game
// asks you to catch. Everything comes out of signed distance fields, so the edges stay
// smooth at any size and the files can be regenerated at any time.
public static class MenuArt
{
    // ---------- a tiny software canvas ----------

    class Pic
    {
        public readonly int W, H;
        public readonly Color[] px;
        public Vector2 origin = Vector2.zero;

        public Pic(int w, int h) { W = w; H = h; px = new Color[w * h]; }

        public Color Get(int x, int y) { return px[y * W + x]; }
        public void Set(int x, int y, Color c) { px[y * W + x] = c; }

        // straight-alpha "over"
        public void Over(int i, Color src)
        {
            float a = src.a;
            if (a <= 0.0005f) return;
            Color d = px[i];
            float oa = a + d.a * (1f - a);
            if (oa <= 0.0001f) { px[i] = new Color(0f, 0f, 0f, 0f); return; }
            float k = 1f / oa;
            px[i] = new Color(
                (src.r * a + d.r * d.a * (1f - a)) * k,
                (src.g * a + d.g * d.a * (1f - a)) * k,
                (src.b * a + d.b * d.a * (1f - a)) * k,
                oa);
        }

        public void Fill(Func<Vector2, float> sd, Color c, float feather = 1.2f)
        {
            FillShaded(sd, _ => c, feather, new Rect(0, 0, -1, -1));
        }

        public void Fill(Func<Vector2, float> sd, Color c, float feather, Rect box)
        {
            FillShaded(sd, _ => c, feather, box);
        }

        public void Fill(Func<Vector2, float> sd, Func<Vector2, Color> tone, float feather = 1.2f)
        {
            FillShaded(sd, tone, feather, new Rect(0, 0, -1, -1));
        }

        public void FillShaded(Func<Vector2, float> sd, Func<Vector2, Color> tone, float feather)
        {
            FillShaded(sd, tone, feather, new Rect(0, 0, -1, -1));
        }

        public void FillShaded(Func<Vector2, float> sd, Func<Vector2, Color> tone, float feather, Rect box)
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
                    var p = new Vector2(x + 0.5f, y + 0.5f) - origin;
                    float d = sd(p);
                    if (d > feather * 0.5f) continue;
                    float a = Mathf.Clamp01(0.5f - d / feather);
                    if (a <= 0f) continue;
                    Color src = tone(p);
                    src.a *= a;
                    Over(y * W + x, src);
                }
        }

        // darken the outer rim of whatever has been painted, so the shape reads
        // against a busy background
        public void Outline(Color line, int radius)
        {
            var a = new float[px.Length];
            for (int i = 0; i < px.Length; i++) a[i] = px[i].a;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (a[i] < 0.35f) continue;
                    bool edge = false;
                    for (int k = 0; k < 16 && !edge; k++)
                    {
                        float ang = k * Mathf.PI * 2f / 16f;
                        int sx = x + Mathf.RoundToInt(Mathf.Cos(ang) * radius);
                        int sy = y + Mathf.RoundToInt(Mathf.Sin(ang) * radius);
                        float n = (sx < 0 || sy < 0 || sx >= W || sy >= H) ? 0f : a[sy * W + sx];
                        if (n < 0.5f) edge = true;
                    }
                    if (!edge) continue;
                    Color c = px[i];
                    px[i] = new Color(
                        Mathf.Lerp(c.r, line.r, line.a),
                        Mathf.Lerp(c.g, line.g, line.a),
                        Mathf.Lerp(c.b, line.b, line.a), c.a);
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

    // ---------- shapes ----------

    static float El(Vector2 p, Vector2 c, Vector2 r, float deg = 0f)
    {
        Vector2 d = p - c;
        if (deg != 0f)
        {
            float s = Mathf.Sin(-deg * Mathf.Deg2Rad), co = Mathf.Cos(-deg * Mathf.Deg2Rad);
            d = new Vector2(d.x * co - d.y * s, d.x * s + d.y * co);
        }
        float kx = d.x / r.x, ky = d.y / r.y;
        return (Mathf.Sqrt(kx * kx + ky * ky) - 1f) * Mathf.Min(r.x, r.y);
    }

    static float Cap(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float den = Mathf.Max(1e-6f, Vector2.Dot(ba, ba));
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / den);
        return (pa - ba * h).magnitude - r;
    }

    static float Cross(Vector2 a, Vector2 b) { return a.x * b.y - a.y * b.x; }

    static bool Side(Vector2 p, Vector2 a, Vector2 b, Vector2 inside)
    {
        return Mathf.Sign(Cross(b - a, p - a)) == Mathf.Sign(Cross(b - a, inside - a));
    }

    static float Tri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d = Mathf.Min(Cap(p, a, b, 0f), Mathf.Min(Cap(p, b, c, 0f), Cap(p, c, a, 0f)));
        bool inside = Side(p, a, b, c) && Side(p, b, c, a) && Side(p, c, a, b);
        return inside ? -d : d;
    }

    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    static Func<Vector2, Color> VGrad(Color bottom, Color top, float yBottom, float yTop)
    {
        float span = Mathf.Max(1f, yTop - yBottom);
        return p => Color.Lerp(bottom, top, Mathf.Clamp01((p.y - yBottom) / span));
    }

    static Rect Box(float x0, float y0, float x1, float y1)
    {
        return new Rect(x0, y0, x1 - x0, y1 - y0);
    }

    // ---------- palette ----------

    static readonly Color Line = new Color(0.20f, 0.13f, 0.10f, 0.75f);
    static readonly Color Eye  = new Color(0.09f, 0.07f, 0.08f, 1f);

    static readonly Color Fur      = new Color(0.70f, 0.59f, 0.46f);
    static readonly Color FurDark  = new Color(0.53f, 0.43f, 0.33f);
    static readonly Color FurLight = new Color(0.90f, 0.85f, 0.74f);
    static readonly Color FurTip   = new Color(0.28f, 0.23f, 0.20f);

    static readonly Color FinBody  = new Color(0.78f, 0.28f, 0.22f);
    static readonly Color FinEdge  = new Color(0.66f, 0.36f, 0.30f);
    static readonly Color FinCream = new Color(0.95f, 0.88f, 0.74f);

    static readonly Color ShellA   = new Color(0.66f, 0.44f, 0.22f);
    static readonly Color ShellB   = new Color(0.82f, 0.62f, 0.34f);
    static readonly Color SnailBet = new Color(0.80f, 0.72f, 0.58f);

    static readonly Color SnakeA   = new Color(0.60f, 0.47f, 0.26f);
    static readonly Color SnakeB   = new Color(0.78f, 0.64f, 0.40f);
    static readonly Color SnakePat = new Color(0.34f, 0.25f, 0.14f);

    // ================= the four species =================

    public static Sprite Rabbit()
    {
        var pic = new Pic(512, 512);
        pic.origin = new Vector2(256f, 256f);

        // contact shadow on the sand
        pic.Fill(p => El(p, V(0, -238), V(150, 20)), new Color(0.28f, 0.18f, 0.10f, 0.30f), 26f);

        // tail
        pic.Fill(p => El(p, V(-150, -66), V(40, 40)), VGrad(FurLight * 0.82f, Color.white, -106, -26));
        pic.Fill(p => El(p, V(-150, -44), V(26, 22), 20f), VGrad(FurTip, FurDark, -66, -22));

        // back, haunch, chest
        pic.Fill(p => El(p, V(-15, -105), V(142, 106)), VGrad(FurDark, Fur * 1.06f, -211, 1));
        pic.Fill(p => El(p, V(-62, -128), V(100, 88)), VGrad(FurDark * 0.94f, Fur, -216, -40));
        pic.Fill(p => El(p, V(56, -118), V(82, 92)), VGrad(FurDark, Fur * 1.08f, -210, -26));
        pic.Fill(p => El(p, V(6, -176), V(112, 46)), VGrad(FurLight * 0.88f, FurLight, -222, -130));

        // feet
        pic.Fill(p => El(p, V(-32, -212), V(78, 26)), VGrad(FurLight * 0.80f, FurLight, -238, -186));
        pic.Fill(p => Cap(p, V(80, -168), V(92, -212), 23f), VGrad(FurDark, Fur, -212, -145));
        pic.Fill(p => El(p, V(106, -220), V(34, 19)), VGrad(FurLight * 0.80f, FurLight, -239, -201));

        // ears first, so the head sits in front of their roots
        Ears(pic, V(46, 6), V(4, 158), true);
        Ears(pic, V(88, 10), V(124, 150), false);

        // head, snout, nose, eye
        pic.Fill(p => El(p, V(96, -14), V(62, 58)), VGrad(Fur, Fur * 1.12f, -72, 44));
        pic.Fill(p => El(p, V(143, -34), V(46, 36)), VGrad(FurLight * 0.88f, FurLight, -70, 2));
        pic.Fill(p => El(p, V(179, -26), V(10, 9)), new Color(0.36f, 0.20f, 0.20f));
        pic.Fill(p => El(p, V(148, -46), V(26, 5)), new Color(0.42f, 0.26f, 0.24f, 0.55f));
        pic.Fill(p => El(p, V(112, 12), V(14, 15)), Eye);
        pic.Fill(p => El(p, V(117, 18), V(5, 5)), new Color(1f, 1f, 1f, 0.85f));

        pic.Outline(Line, 3);
        return Save("Assets/UI/Species_Rabbit.png", pic, 512);
    }

    // one long rabbit ear: a dark outer husk, fur inside, a pale canal
    static void Ears(Pic pic, Vector2 root, Vector2 tip, bool left)
    {
        pic.Fill(p => Cap(p, root, tip, 27f), VGrad(FurDark * 0.94f, Fur * 1.04f, root.y, tip.y));
        pic.Fill(p => Cap(p, root + V(left ? 3f : -3f, 6f), tip + V(left ? 6f : -6f, -26f), 19f),
                 VGrad(Fur * 0.98f, FurLight * 0.96f, root.y, tip.y));
        pic.Fill(p => Cap(p, root + V(left ? 4f : -4f, 14f), tip + V(left ? 7f : -7f, -46f), 9f),
                 new Color(0.84f, 0.70f, 0.64f, 0.38f));
    }

    public static Sprite Lionfish()
    {
        var pic = new Pic(512, 512);
        pic.origin = new Vector2(256f, 256f);

        // the fan of spines, behind the body
        int n = 13;
        var tips = new Vector2[n];
        var roots = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float ang = Mathf.Lerp(-208f, 28f, i / (n - 1f)) * Mathf.Deg2Rad;
            float len = 96f + 54f * Mathf.Sin(i * 1.1f);
            roots[i] = V(Mathf.Cos(ang) * 78f, Mathf.Sin(ang) * 58f);
            tips[i] = V(Mathf.Cos(ang) * (78f + len), Mathf.Sin(ang) * (58f + len));
        }
        for (int i = 0; i < n; i++)
        {
            var r = roots[i]; var t = tips[i];
            var mid = (r + t) * 0.5f + V(0, 0);
            var bend = mid + V((t - r).y * 0.10f, -(t - r).x * 0.10f);
            pic.Fill(p => Mathf.Min(Cap(p, r, bend, 5.6f), Cap(p, bend, t, 3.4f)), FinCream * 0.95f, 1.2f);
        }

        // tail
        pic.Fill(p => Tri(p, V(-92, 6), V(-186, 66), V(-186, -58)),
                 VGrad(FinBody * 0.92f, FinEdge, -58, 66));

        // body
        pic.Fill(p => El(p, V(0, 0), V(112, 84), -12f), VGrad(FinBody * 0.90f, FinBody * 1.12f, -84, 84));

        // cream bars, kept inside the body
        for (int i = 0; i < 4; i++)
        {
            float bx = -66f + i * 44f;
            float h = 84f * Mathf.Sqrt(Mathf.Max(0.05f, 1f - (bx / 112f) * (bx / 112f))) * 0.80f;
            float x = bx, y = 0f;
            pic.Fill(p => El(p, V(x, y), V(13, h), -12f), new Color(FinCream.r, FinCream.g, FinCream.b, 0.88f));
        }

        // head end: eye, mouth, cheek spines
        pic.Fill(p => El(p, V(62, 22), V(19, 19)), FinCream * 0.95f);
        pic.Fill(p => El(p, V(62, 22), V(11, 11)), Eye);
        pic.Fill(p => El(p, V(66, 27), V(4, 4)), new Color(1f, 1f, 1f, 0.8f));
        pic.Fill(p => El(p, V(96, -6), V(26, 6)), new Color(0.30f, 0.10f, 0.10f, 0.85f));
        // a pair of long pectoral rays sweeping back under the head
        pic.Fill(p => Cap(p, V(64, -58), V(-24, -150), 5f), FinCream * 0.92f);
        pic.Fill(p => Cap(p, V(44, -68), V(-58, -132), 4.5f), FinCream * 0.85f);

        pic.Outline(Line, 3);
        return Save("Assets/UI/Species_Lionfish.png", pic, 512);
    }

    public static Sprite Snail()
    {
        var pic = new Pic(512, 512);
        pic.origin = new Vector2(256f, 256f);

        pic.Fill(p => El(p, V(10, -232), V(140, 18)), new Color(0.28f, 0.18f, 0.10f, 0.30f), 24f);

        // foot and body
        pic.Fill(p => Cap(p, V(-120, -188), V(150, -188), 28f), VGrad(SnailBet * 0.80f, SnailBet, -216, -160));
        pic.Fill(p => El(p, V(34, -150), V(152, 56)), VGrad(SnailBet * 0.82f, SnailBet * 1.06f, -206, -94));

        // head and eye stalks
        pic.Fill(p => El(p, V(140, -116), V(50, 44)), VGrad(SnailBet * 0.84f, SnailBet * 1.08f, -160, -72));
        pic.Fill(p => Cap(p, V(134, -96), V(148, -36), 9f), VGrad(SnailBet * 0.82f, SnailBet, -96, -36));
        pic.Fill(p => Cap(p, V(158, -92), V(192, -46), 9f), VGrad(SnailBet * 0.82f, SnailBet, -92, -46));
        pic.Fill(p => El(p, V(148, -32), V(15, 15)), VGrad(SnailBet * 0.9f, SnailBet, -47, -17));
        pic.Fill(p => El(p, V(193, -42), V(15, 15)), VGrad(SnailBet * 0.9f, SnailBet, -57, -27));
        pic.Fill(p => El(p, V(149, -32), V(8, 8)), Eye);
        pic.Fill(p => El(p, V(194, -42), V(8, 8)), Eye);
        pic.Fill(p => El(p, V(151, -29), V(3, 3)), new Color(1f, 1f, 1f, 0.85f));
        pic.Fill(p => El(p, V(196, -39), V(3, 3)), new Color(1f, 1f, 1f, 0.85f));

        // shell
        var sc = V(-26, -64);
        pic.Fill(p => El(p, sc, V(118, 118)), VGrad(ShellA * 0.80f, ShellB, -182, 54));
        pic.Fill(p => El(p, V(sc.x - 8, sc.y + 6), V(96, 96)), VGrad(ShellA * 0.92f, ShellB * 1.10f, -170, 46));

        // the spiral, dotted along a decaying curve
        for (float t = 0f; t < 8.2f; t += 0.055f)
        {
            float rad = 96f * Mathf.Exp(-0.135f * t);
            var c = V(sc.x + Mathf.Cos(t) * rad, sc.y + Mathf.Sin(t) * rad);
            float w = 3.4f + 5.2f * (t / 8.2f);
            Color ink = new Color(0.42f, 0.26f, 0.12f, 0.85f);
            pic.Fill(p => El(p, c, V(w, w)), ink, 1.2f);
        }

        // warm highlight on the upper left of the shell
        pic.Fill(p => El(p, V(sc.x - 44, sc.y + 48), V(52, 34), 26f),
                 new Color(1f, 0.92f, 0.74f, 0.22f), 14f);

        pic.Outline(Line, 3);
        return Save("Assets/UI/Species_Snail.png", pic, 512);
    }

    public static Sprite Snake()
    {
        var pic = new Pic(512, 512);
        pic.origin = new Vector2(256f, 256f);

        pic.Fill(p => El(p, V(6, -206), V(150, 20)), new Color(0.28f, 0.18f, 0.10f, 0.30f), 26f);

        // the pile of coils: three thick bands, lowest first
        var coils = new[]
        {
            new { c = V(4, -158), r = V(130, 44) },
            new { c = V(-12, -104), r = V(116, 40) },
            new { c = V(8, -56),  r = V(94, 34) },
        };
        for (int i = 0; i < coils.Length; i++)
        {
            var c = coils[i].c; var r = coils[i].r;
            pic.Fill(p => El(p, c, r), VGrad(SnakeA * 0.86f, SnakeB, c.y - r.y, c.y + r.y));
            pic.Fill(p => El(p, V(c.x, c.y - r.y * 0.55f), V(r.x * 0.9f, r.y * 0.5f)),
                     new Color(SnakePat.r, SnakePat.g, SnakePat.b, 0.28f), 3f);
            for (float x = -96; x <= 96; x += 42f)
            {
                float bx = c.x + x;
                float h = r.y * Mathf.Sqrt(Mathf.Max(0.06f, 1f - Mathf.Pow(x / r.x, 2f))) * 0.72f;
                float fy = c.y;
                pic.Fill(p => El(p, V(bx, fy), V(11, h), 18f),
                         new Color(SnakePat.r, SnakePat.g, SnakePat.b, 0.55f), 1.4f);
            }
        }

        // neck rising out of the pile, then the head
        var neck = new[] { V(-72, -64), V(-52, 4), V(-20, 54), V(18, 80) };
        for (int i = 0; i < neck.Length - 1; i++)
        {
            var a = neck[i]; var b = neck[i + 1];
            float ra = 30f - i * 4f, rb = 26f - i * 4f;
            pic.Fill(p => Mathf.Min(Cap(p, a, b, ra), Cap(p, b, a, rb)), VGrad(SnakeA * 0.9f, SnakeB, a.y - 30, b.y + 30));
            var mid = (a + b) * 0.5f;
            pic.Fill(p => El(p, mid, V(9, 15), 40f), new Color(SnakePat.r, SnakePat.g, SnakePat.b, 0.45f), 1.4f);
        }

        pic.Fill(p => El(p, V(44, 96), V(44, 30), 18f), VGrad(SnakeA * 0.9f, SnakeB * 1.06f, 66, 126));
        pic.Fill(p => El(p, V(84, 104), V(18, 14), 18f), VGrad(SnakeA * 0.9f, SnakeB, 90, 118));
        pic.Fill(p => El(p, V(62, 110), V(9, 9)), new Color(0.85f, 0.72f, 0.30f));
        pic.Fill(p => El(p, V(62, 110), V(4, 4)), Eye);
        // forked tongue
        pic.Fill(p => Cap(p, V(98, 100), V(128, 96), 2.6f), new Color(0.72f, 0.20f, 0.22f));
        pic.Fill(p => Cap(p, V(128, 96), V(146, 108), 2.2f), new Color(0.72f, 0.20f, 0.22f));
        pic.Fill(p => Cap(p, V(128, 96), V(146, 84), 2.2f), new Color(0.72f, 0.20f, 0.22f));

        pic.Outline(Line, 3);
        return Save("Assets/UI/Species_Snake.png", pic, 512);
    }

    // ================= the desert behind them =================

    public static Sprite Backdrop()
    {
        const int W = 1920, H = 1080;
        var pic = new Pic(W, H);
        float horizon = H * 0.455f;
        var sun = V(W * 0.565f, horizon + H * 0.175f);

        // sky: warm at the horizon, cool at the top
        var skyLow = new Color(1.00f, 0.84f, 0.64f);
        var skyHigh = new Color(0.26f, 0.38f, 0.60f);
        for (int y = 0; y < H; y++)
        {
            float t = Mathf.Clamp01((y - horizon) / (H - horizon));
            Color sky = Color.Lerp(skyLow, skyHigh, Mathf.Pow(t, 0.80f));
            for (int x = 0; x < W; x++)
            {
                var p = V(x + 0.5f, y + 0.5f);
                Color c = sky;

                // haze: long soft clouds, thicker near the horizon
                float n = Mathf.PerlinNoise(x * 0.0018f + 11f, y * 0.0075f + 3f);
                float band = Mathf.SmoothStep(0f, 1f, (n - 0.52f) / 0.30f)
                             * Mathf.Clamp01(1f - Mathf.Abs(y - (horizon + H * 0.17f)) / (H * 0.20f));
                c = Color.Lerp(c, new Color(0.99f, 0.74f, 0.62f), band * 0.55f);

                // sun glow
                float d = Vector2.Distance(p, sun);
                float glow = Mathf.Exp(-d / 300f) * 0.55f + Mathf.Exp(-d / 95f) * 0.9f;
                c += new Color(1.00f, 0.80f, 0.55f) * glow;
                float core = Mathf.Exp(-(d * d) / (2f * 34f * 34f));
                c = Color.Lerp(c, new Color(1f, 0.98f, 0.93f), core * 0.92f);

                pic.Set(x, y, c);
            }
        }

        // distant mesas on the skyline
        for (int x = 0; x < W; x++)
        {
            float plateau = Mathf.SmoothStep(0.44f, 0.60f, Mathf.PerlinNoise(x * 0.0011f + 3f, 1.7f));
            float ridge = Mathf.PerlinNoise(x * 0.0042f, 7.3f);
            float mesaH = plateau * H * 0.045f + ridge * H * 0.012f;
            int top = Mathf.RoundToInt(horizon + mesaH);
            for (int y = Mathf.RoundToInt(horizon - 2); y < top && y < H; y++)
            {
                float t = Mathf.Clamp01((y - horizon) / Mathf.Max(1f, mesaH));
                Color rock = Color.Lerp(new Color(0.74f, 0.58f, 0.54f), new Color(0.55f, 0.40f, 0.42f), t);
                rock = Color.Lerp(new Color(0.93f, 0.82f, 0.68f), rock, 0.55f);
                pic.Set(x, y, rock);
            }
        }

        // three dune layers, far to near
        for (int y = 0; y < Mathf.RoundToInt(horizon) + 4; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = Color.Lerp(new Color(0.86f, 0.71f, 0.50f), new Color(0.94f, 0.83f, 0.64f),
                                     Mathf.Clamp01(y / Mathf.Max(1f, horizon)));
                pic.Set(x, y, c);
            }

        var layers = new[]
        {
            new { baseY = horizon - H * 0.030f, amp = H * 0.028f, freq = 0.0016f, ph = 1.7f, col = new Color(0.895f, 0.760f, 0.560f) },
            new { baseY = horizon - H * 0.115f, amp = H * 0.060f, freq = 0.0011f, ph = 4.3f, col = new Color(0.865f, 0.712f, 0.500f) },
            new { baseY = horizon - H * 0.280f, amp = H * 0.090f, freq = 0.0008f, ph = 9.1f, col = new Color(0.828f, 0.648f, 0.428f) },
        };
        foreach (var L in layers)
        {
            for (int x = 0; x < W; x++)
            {
                float edge = L.baseY + Mathf.Sin(x * L.freq + L.ph) * L.amp
                             + Mathf.PerlinNoise(x * 0.0016f + L.ph, 2f) * L.amp * 0.8f;
                int top = Mathf.RoundToInt(edge);
                for (int y = 0; y < Mathf.Min(top, H); y++)
                {
                    float t = Mathf.Clamp01((edge - y) / (H * 0.30f));
                    Color c = Color.Lerp(L.col, L.col * 0.93f, t);
                    // wind ripples
                    float ripple = Mathf.Sin(x * 0.055f + y * 0.19f + L.ph) * 0.5f + 0.5f;
                    c *= 1f - 0.045f * ripple * t;
                    pic.Set(x, y, c);
                }
            }
        }

        // grain
        var rnd = new System.Random(7);
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = pic.Get(x, y);
                float g = ((float)rnd.NextDouble() - 0.5f) * 0.022f;
                pic.Set(x, y, new Color(c.r + g, c.g + g, c.b + g, 1f));
            }

        // two saguaros framing the frame, and one hazy one far off
        Cactus(pic, V(W * 0.015f, H * 0.055f), 0.92f, new Color(0.30f, 0.31f, 0.23f), 0.94f);
        Cactus(pic, V(W * 0.985f, H * 0.045f), 1.00f, new Color(0.28f, 0.29f, 0.21f), 0.94f);

        // low scrub in the near corners, kept away from the middle of the frame
        for (int i = 0; i < 12; i++)
        {
            float side = i % 2 == 0 ? 0f : 1f;
            float bx = W * (side < 0.5f ? 0.01f + (float)rnd.NextDouble() * 0.26f
                                        : 0.76f + (float)rnd.NextDouble() * 0.23f);
            float by = H * (0.01f + (float)rnd.NextDouble() * 0.05f);
            float s = 0.5f + (float)rnd.NextDouble() * 0.7f;
            var c = new Color(0.38f, 0.33f, 0.20f, 0.42f);
            for (int b = 0; b < 4; b++)
            {
                float ang = Mathf.Lerp(1.15f, 1.99f, b / 3f);
                var tip = V(bx + Mathf.Cos(ang) * 20f * s, by + Mathf.Sin(ang) * 26f * s);
                pic.Fill(p => Cap(p, V(bx, by), tip, 1.9f * s), c, 1.2f);
            }
        }

        // a warm rim where the sun sits, then the darkening that lets the menu read
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = pic.Get(x, y);

                float nx = (x - W * 0.5f) / (W * 0.60f);
                float ny = (y - H * 0.5f) / (H * 0.62f);
                float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                c *= 1f - 0.42f * d * d;

                // left third sinks into shadow, so the title and the menu stay legible
                float lx = Mathf.Clamp01(x / (W * 0.56f));
                float k = Mathf.Pow(1f - lx, 1.5f);
                c = Color.Lerp(c, new Color(0.055f, 0.085f, 0.105f), k * 0.62f);

                c.a = 1f;
                pic.Set(x, y, c);
            }

        return Save("Assets/UI/MenuBackdrop.png", pic, 2048);
    }

    static void Cactus(Pic pic, Vector2 at, float s, Color col, float alpha)
    {
        float h = 300f * s;
        Color top = col;
        Color low = col * 0.72f;
        low.a = col.a = alpha;
        float baseY = at.y;
        Func<Vector2, Color> shade = p => Color.Lerp(low, top, Mathf.Clamp01((p.y - baseY) / h));

        pic.Fill(p => Cap(p, at, at + V(0, h), 17f * s), shade, 1.4f);
        Arm(pic, at + V(0, h * 0.40f), -1, h * 0.36f, 44f * s, 11f * s, shade);
        Arm(pic, at + V(0, h * 0.56f), 1, h * 0.26f, 40f * s, 10f * s, shade);
    }

    static void Arm(Pic pic, Vector2 from, int dir, float rise, float reach, float r, Func<Vector2, Color> shade)
    {
        var elbow = from + V(dir * reach, 0);
        var tip = elbow + V(0, rise);
        pic.Fill(p => Mathf.Min(Cap(p, from, elbow, r), Cap(p, elbow, tip, r * 0.94f)), shade, 1.4f);
    }

    // ---------- saving ----------

    static Sprite Save(string path, Pic pic, int maxSize)
    {
        var tex = pic.ToTexture();
        string full = Path.Combine(Directory.GetCurrentDirectory(), path);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path);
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
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = maxSize;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
