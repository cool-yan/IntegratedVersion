using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// The main menu's night window: the blurred city behind wet glass, the two sheets of
// rain that slide down it while the menu is open, and the dark, rim-lit silhouettes of
// the species the game asks you to catch.
public static class MenuNight
{
    // ---------- a small software canvas ----------

    class Pic
    {
        public readonly int W, H;
        public readonly Color[] px;

        public Pic(int w, int h) { W = w; H = h; px = new Color[w * h]; }

        public Color Get(int x, int y) { return px[y * W + x]; }
        public void Set(int x, int y, Color c) { px[y * W + x] = c; }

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
                (src.b * a + d.b * d.a * (1f - a)) * k, oa);
        }

        public void Fill(Func<Vector2, float> sd, Color c, float feather)
        {
            Fill(sd, c, feather, new Rect(0, 0, -1, -1));
        }

        // A shape scan costs W*H SDF calls, so anything small has to say where it is.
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
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = sd(p);
                    if (d > feather * 0.5f) continue;
                    float a = Mathf.Clamp01(0.5f - d / feather);
                    if (a <= 0f) continue;
                    Color src = c;
                    src.a *= a;
                    Over(y * W + x, src);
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

    static float El(Vector2 p, Vector2 c, Vector2 r)
    {
        float kx = (p.x - c.x) / r.x, ky = (p.y - c.y) / r.y;
        return (Mathf.Sqrt(kx * kx + ky * ky) - 1f) * Mathf.Min(r.x, r.y);
    }

    static float Cap(Vector2 p, Vector2 a, Vector2 b, float r)
    {
        Vector2 pa = p - a, ba = b - a;
        float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(1e-6f, Vector2.Dot(ba, ba)));
        return (pa - ba * h).magnitude - r;
    }

    static Vector2 V(float x, float y) { return new Vector2(x, y); }

    // ================= the glass =================

    public static Sprite Backdrop()
    {
        const int W = 1920, H = 1080;
        var pic = new Pic(W, H);
        var rnd = new System.Random(4021);

        // the sky behind the glass, warm where the city is
        var top = new Color(0.072f, 0.080f, 0.106f);
        var low = new Color(0.040f, 0.044f, 0.058f);
        for (int y = 0; y < H; y++)
        {
            float t = y / (float)H;
            Color c = Color.Lerp(low, top, t);
            float band = Mathf.Exp(-Mathf.Pow((t - 0.50f) / 0.23f, 2f));
            c = Color.Lerp(c, new Color(0.235f, 0.185f, 0.155f), band * 0.55f);
            for (int x = 0; x < W; x++) pic.Set(x, y, c);
        }

        // fog, so the lights hang in the air
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.0016f + 4f, y * 0.0026f + 9f);
                float n2 = Mathf.PerlinNoise(x * 0.0062f + 21f, y * 0.0041f + 3f);
                float k = 0.70f + 0.52f * (0.66f * n + 0.34f * n2);
                Color c = pic.Get(x, y);
                pic.Set(x, y, new Color(c.r * k, c.g * k, c.b * k * 1.02f, 1f));
            }

        // the city, far out of focus
        var warm = new Color(1.00f, 0.72f, 0.38f);
        var ivory = new Color(0.92f, 0.93f, 1.00f);
        var cool = new Color(0.55f, 0.70f, 1.00f);
        var green = new Color(0.62f, 0.95f, 0.70f);
        var red = new Color(1.00f, 0.38f, 0.34f);
        var palette = new[] { warm, ivory, cool, green, red, warm, ivory, warm };
        for (int i = 0; i < 90; i++)
        {
            var at = V((float)rnd.NextDouble() * W, H * (0.26f + (float)rnd.NextDouble() * 0.62f));
            Glow(pic, at, 14f + (float)rnd.NextDouble() * 74f,
                 palette[rnd.Next(palette.Length)], 0.035f + (float)rnd.NextDouble() * 0.14f);
        }
        for (int i = 0; i < 7; i++)
        {
            var at = V(W * (0.05f + (float)rnd.NextDouble() * 0.9f), H * (0.06f + (float)rnd.NextDouble() * 0.15f));
            Glow(pic, at, 26f + (float)rnd.NextDouble() * 30f, warm, 0.20f + (float)rnd.NextDouble() * 0.12f);
        }

        // the one bright lamp the rain falls through
        Glow(pic, V(W * 0.545f, H * 0.555f), 128f, new Color(0.92f, 0.94f, 1f), 0.30f);
        Glow(pic, V(W * 0.545f, H * 0.555f), 44f, new Color(1f, 1f, 1f), 0.42f);

        // traffic, smeared along the bottom of the glass
        for (int i = 0; i < 16; i++)
        {
            var at = V((float)rnd.NextDouble() * W, H * (0.08f + (float)rnd.NextDouble() * 0.24f));
            var rad = V(60f + (float)rnd.NextDouble() * 150f, 5f + (float)rnd.NextDouble() * 9f);
            GlowEllipse(pic, at, rad, rnd.NextDouble() > 0.45 ? warm : red, 0.10f);
        }

        // water already on the pane
        for (int i = 0; i < 210; i++) StaticStreak(pic, rnd);
        for (int i = 0; i < 380; i++) Droplet(pic, rnd);

        // night vignette, and a darker left column for the menu to sit in
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float nx = (x - W * 0.5f) / (W * 0.5f);
                float ny = (y - H * 0.5f) / (H * 0.5f);
                float d = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny) * 0.88f);
                float v = 1f - 0.78f * Mathf.Pow(d, 2.0f);
                float lx = Mathf.Clamp01(x / (W * 0.52f));
                v *= 1f - Mathf.Pow(1f - lx, 1.5f) * 0.34f;
                Color c = pic.Get(x, y);
                pic.Set(x, y, new Color(c.r * v, c.g * v, c.b * v, 1f));
            }

        return SaveSprite("Assets/UI/MenuBackdrop.png", pic, 2048);
    }

    // additive bloom: what makes a light out of focus look like a light out of focus
    static void Glow(Pic pic, Vector2 c, float r, Color col, float a)
    {
        int x0 = Mathf.Max(0, (int)(c.x - r * 2.6f)), x1 = Mathf.Min(pic.W, (int)(c.x + r * 2.6f) + 1);
        int y0 = Mathf.Max(0, (int)(c.y - r * 2.6f)), y1 = Mathf.Min(pic.H, (int)(c.y + r * 2.6f) + 1);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float dx = (x + 0.5f - c.x) / r, dy = (y + 0.5f - c.y) / r;
                float f = Mathf.Exp(-(dx * dx + dy * dy) * 1.9f);
                if (f < 0.004f) continue;
                int i = y * pic.W + x;
                Color p = pic.px[i];
                pic.px[i] = new Color(Mathf.Min(1f, p.r + col.r * a * f),
                                      Mathf.Min(1f, p.g + col.g * a * f),
                                      Mathf.Min(1f, p.b + col.b * a * f), 1f);
            }
    }

    static void GlowEllipse(Pic pic, Vector2 c, Vector2 r, Color col, float a)
    {
        int x0 = Mathf.Max(0, (int)(c.x - r.x * 2.2f)), x1 = Mathf.Min(pic.W, (int)(c.x + r.x * 2.2f) + 1);
        int y0 = Mathf.Max(0, (int)(c.y - r.y * 3.0f)), y1 = Mathf.Min(pic.H, (int)(c.y + r.y * 3.0f) + 1);
        for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                float dx = (x + 0.5f - c.x) / r.x, dy = (y + 0.5f - c.y) / r.y;
                float f = Mathf.Exp(-(dx * dx + dy * dy) * 1.6f);
                if (f < 0.004f) continue;
                int i = y * pic.W + x;
                Color p = pic.px[i];
                pic.px[i] = new Color(Mathf.Min(1f, p.r + col.r * a * f),
                                      Mathf.Min(1f, p.g + col.g * a * f),
                                      Mathf.Min(1f, p.b + col.b * a * f), 1f);
            }
    }

    // water running on the glass: a soft dark groove with a bright core
    static void StaticStreak(Pic pic, System.Random rnd)
    {
        float x = (float)rnd.NextDouble() * pic.W;
        float len = 30f + (float)rnd.NextDouble() * 210f;
        float y0 = (float)rnd.NextDouble() * (pic.H - len);
        float w = 1.2f + (float)rnd.NextDouble() * 2.6f;
        float a = 0.05f + (float)rnd.NextDouble() * 0.12f;
        var top = V(x, y0);
        var bot = V(x + ((float)rnd.NextDouble() - 0.5f) * 6f, y0 + len);
        var box = Box(x - w * 4f, y0 - w * 4f, x + w * 4f, y0 + len + w * 4f);
        pic.Fill(p => Cap(p, top, bot, w), new Color(0.02f, 0.03f, 0.05f, a * 0.9f), 1.6f, box);
        pic.Fill(p => Cap(p, top, bot, w * 0.35f), new Color(1f, 0.97f, 0.92f, a * 0.7f), 1.6f, box);
    }

    // a bead of water: dark lens, specular pin, shadow underneath
    static void Droplet(Pic pic, System.Random rnd)
    {
        float x = (float)rnd.NextDouble() * pic.W;
        float y = (float)rnd.NextDouble() * pic.H;
        float r = 1.5f + (float)rnd.NextDouble() * 5.5f;
        var box = Box(x - r * 3f, y - r * 3f, x + r * 3f, y + r * 3f);
        pic.Fill(p => El(p, V(x, y), V(r, r * 1.15f)), new Color(0.03f, 0.04f, 0.06f, 0.30f), 1.4f, box);
        pic.Fill(p => El(p, V(x - r * 0.3f, y + r * 0.35f), V(r * 0.4f, r * 0.42f)),
                 new Color(1f, 0.98f, 0.94f, 0.26f), 1.2f, box);
        pic.Fill(p => El(p, V(x, y - r * 0.55f), V(r * 0.9f, r * 0.3f)),
                 new Color(0.1f, 0.12f, 0.16f, 0.22f), 1.6f, box);
    }

    static Rect Box(float x0, float y0, float x1, float y1)
    {
        return new Rect(x0, y0, x1 - x0, y1 - y0);
    }

    // ================= the rain that moves =================

    // thin streaks, tiling vertically so the sheet can slide forever
    public static Texture2D RainStreaks()
    {
        const int W = 256, H = 1024;
        var pic = new Pic(W, H);
        var rnd = new System.Random(77);
        // few and faint: at seven tiles across the screen a full sheet reads as a curtain
        for (int i = 0; i < 30; i++)
        {
            float x = (float)rnd.NextDouble() * W;
            float len = 70f + (float)rnd.NextDouble() * 190f;
            float y = (float)rnd.NextDouble() * (H - len);
            float w = 0.5f + (float)rnd.NextDouble() * 1.1f;
            float a = 0.10f + (float)rnd.NextDouble() * 0.26f;
            var top = V(x, y);
            var bot = V(x, y + len);
            pic.Fill(p => Cap(p, top, bot, w), new Color(1f, 0.98f, 0.95f, a), 1.8f,
                     Box(x - w * 4f, y - w * 4f, x + w * 4f, y + len + w * 4f));
        }
        for (int i = 0; i < 10; i++)
        {
            float x = (float)rnd.NextDouble() * W;
            float len = 90f + (float)rnd.NextDouble() * 220f;
            float y = (float)rnd.NextDouble() * (H - len);
            float w = 1.6f + (float)rnd.NextDouble() * 1.6f;
            pic.Fill(p => Cap(p, V(x, y), V(x, y + len), w),
                     new Color(0.02f, 0.03f, 0.05f, 0.16f), 2f,
                     Box(x - w * 4f, y - w * 4f, x + w * 4f, y + len + w * 4f));
        }
        return SaveTexture("Assets/UI/RainStreaks.png", pic, 1024);
    }

    // fat slow drops on the glass nearest the viewer
    public static Texture2D RainDrops()
    {
        const int W = 512, H = 1024;
        var pic = new Pic(W, H);
        var rnd = new System.Random(913);
        for (int i = 0; i < 90; i++)
        {
            float x = (float)rnd.NextDouble() * W;
            float y = (float)rnd.NextDouble() * H;
            float r = 2.5f + (float)rnd.NextDouble() * 9f;
            float a = 0.20f + (float)rnd.NextDouble() * 0.35f;
            var box = Box(x - r * 2.4f, y - r * 3.2f, x + r * 2.4f, y + r * 3.2f);
            pic.Fill(p => El(p, V(x, y), V(r, r * 1.5f)), new Color(0.02f, 0.03f, 0.05f, a), 2.2f, box);
            pic.Fill(p => El(p, V(x - r * 0.3f, y + r * 0.5f), V(r * 0.35f, r * 0.5f)),
                     new Color(1f, 0.97f, 0.92f, a * 1.2f), 1.6f, box);
        }
        return SaveTexture("Assets/UI/RainDrops.png", pic, 1024);
    }

    // a soft round falloff, used to fake the lamp's bloom over the whole canvas.
    // It reaches exactly zero at the rim, so a stretched copy shows no square edge.
    public static Sprite GlowTex()
    {
        const int S = 256;
        var pic = new Pic(S, S);
        float c = S * 0.5f;
        const float edge = 0.0408f;   // exp(-3.2)
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f - c) / c, dy = (y + 0.5f - c) / c;
                float d2 = dx * dx + dy * dy;
                float a = Mathf.Clamp01((Mathf.Exp(-d2 * 3.2f) - edge) / (1f - edge));
                pic.Set(x, y, new Color(1f, 1f, 1f, a));
            }
        return SaveSprite("Assets/UI/Glow.png", pic, 256);
    }

    // ================= the species, as shadows on the glass =================

    // Takes the painted animal (Assets/UI/Species_<name>.png) and turns it into a dark
    // shape with the city's warm light along one edge.
    public static Sprite Silhouette(string species)
    {
        string src = "Assets/UI/Species_" + species + ".png";
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        tex.LoadImage(File.ReadAllBytes(src));
        int W = tex.width, H = tex.height;
        var srcPx = tex.GetPixels();
        UnityEngine.Object.DestroyImmediate(tex);

        var alpha = new float[W * H];
        for (int i = 0; i < alpha.Length; i++) alpha[i] = srcPx[i].a;

        // The painted animal has a soft shadow under it. That shadow must not be read as
        // part of the shape, or the rim light traces a halo around the ground instead of
        // around the animal, so the rim is worked out from a solid mask.
        var mask = new float[W * H];
        for (int i = 0; i < mask.Length; i++) mask[i] = alpha[i] > 0.6f ? 1f : 0f;

        // the lamp sits just left of the group, so the rim comes from the left
        var light = new Vector2(-0.96f, 0.28f).normalized;
        var bodyLow = new Color(0.030f, 0.038f, 0.048f);
        var bodyHigh = new Color(0.062f, 0.070f, 0.082f);
        var rim = new Color(1.00f, 0.80f, 0.50f);

        var outPx = new Color[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int i = y * W + x;
                float a = alpha[i];
                if (a <= 0.02f) { outPx[i] = new Color(0f, 0f, 0f, 0f); continue; }

                Color c = Color.Lerp(bodyLow, bodyHigh, y / (float)H);
                if (mask[i] > 0.5f)
                {
                    // outward normal, from the way the mask falls away
                    float gx = mask[y * W + Mathf.Min(W - 1, x + 1)] - mask[y * W + Mathf.Max(0, x - 1)];
                    float gy = mask[Mathf.Min(H - 1, y + 1) * W + x] - mask[Mathf.Max(0, y - 1) * W + x];
                    var n = new Vector2(-gx, -gy);
                    if (n.sqrMagnitude > 1e-6f) n.Normalize();

                    float edge = EdgeProximity(mask, W, H, x, y, 11);
                    float facing = Mathf.Clamp01(Vector2.Dot(n, light));
                    float r = Mathf.Pow(edge, 0.75f) * (0.07f + 0.93f * facing);
                    c = Color.Lerp(c, rim, Mathf.Clamp01(r * 1.25f));
                    c += new Color(0.008f, 0.011f, 0.016f) * (1f - facing);
                }
                outPx[i] = new Color(c.r, c.g, c.b, a);
            }

        var pic = new Pic(W, H);
        Array.Copy(outPx, pic.px, outPx.Length);
        return SaveSprite("Assets/UI/Species_" + species + "_Night.png", pic, 512);
    }

    // 1 on the outline, falling to 0 a few pixels inside it
    static float EdgeProximity(float[] a, int W, int H, int x, int y, int maxR)
    {
        for (int r = 1; r <= maxR; r++)
            for (int k = 0; k < 8; k++)
            {
                float ang = k * Mathf.PI * 0.25f;
                int sx = x + Mathf.RoundToInt(Mathf.Cos(ang) * r);
                int sy = y + Mathf.RoundToInt(Mathf.Sin(ang) * r);
                if (sx < 0 || sy < 0 || sx >= W || sy >= H) return 1f;
                if (a[sy * W + sx] < 0.5f) return 1f - (r - 1) / (float)maxR;
            }
        return 0f;
    }

    // ---------- saving ----------

    static Sprite SaveSprite(string path, Pic pic, int maxSize)
    {
        var tex = pic.ToTexture();
        WritePng(path, tex);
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
        var tex = pic.ToTexture();
        WritePng(path, tex);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.wrapMode = TextureWrapMode.Repeat;      // the sheets have to tile
        imp.filterMode = FilterMode.Bilinear;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.maxTextureSize = maxSize;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void WritePng(string path, Texture2D tex)
    {
        string full = Path.Combine(Directory.GetCurrentDirectory(), path);
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllBytes(full, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
    }
}
