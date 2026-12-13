using UnityEngine;
using UnityEngine.UI;

// What the eye sees through the scope: a black surround with a round aperture, a few
// rings, and a duplex reticle with mil dots. The picture is drawn once into a texture
// the size of the screen and then faded in as the rifle comes up.
public class ScopeOverlay : MonoBehaviour
{
    // these are private and were built at edit time, so they have to be found again when
    // the scene starts: an unserialized reference comes back as null and the overlay then
    // never fades in, however far the rifle is brought up
    [SerializeField] CanvasGroup group;
    [SerializeField] Image image;
    Texture2D tex;
    int builtW, builtH;

    public float amount { get; private set; }

    void Awake()
    {
        if (group == null) group = GetComponent<CanvasGroup>();
        if (image == null)
        {
            var g = transform.Find("Glass");
            if (g != null) image = g.GetComponent<Image>();
        }
        if (group != null) group.alpha = amount;
        Rebuild();
    }

    public static ScopeOverlay Create(Transform parent, int sortingOrder)
    {
        var go = new GameObject("ScopeOverlay", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(parent, false);

        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        var sc = go.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);

        var imgGo = new GameObject("Glass", typeof(RectTransform));
        imgGo.transform.SetParent(go.transform, false);
        var r = imgGo.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        var img = imgGo.AddComponent<Image>();
        img.raycastTarget = false;

        var g = go.AddComponent<CanvasGroup>();
        g.alpha = 0f;
        g.blocksRaycasts = false;
        g.interactable = false;

        var ov = go.AddComponent<ScopeOverlay>();
        ov.group = g;
        ov.image = img;
        ov.Rebuild();
        return ov;
    }

    public void SetAmount(float a)
    {
        amount = Mathf.Clamp01(a);
        if (group == null) group = GetComponent<CanvasGroup>();
        if (group != null) group.alpha = amount;
    }

    void Update()
    {
        if (Screen.width != builtW || Screen.height != builtH) Rebuild();
    }

    void Rebuild()
    {
        if (image == null) return;
        builtW = Mathf.Max(2, Screen.width);
        builtH = Mathf.Max(2, Screen.height);
        if (tex != null) DestroyImmediate(tex);

        // keep the mask sharp but not absurd: about 1.4k on the long edge
        float k = 1400f / Mathf.Max(builtW, builtH);
        int w = Mathf.Max(64, Mathf.RoundToInt(builtW * k));
        int h = Mathf.Max(64, Mathf.RoundToInt(builtH * k));
        tex = BuildMask(w, h, h * 0.455f);
        tex.wrapMode = TextureWrapMode.Clamp;

        var sprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
    }

    // black everywhere outside the aperture; inside, only the reticle and a soft edge.
    static Texture2D BuildMask(int w, int h, float radius)
    {
        var px = new Color32[w * h];
        float cx = w * 0.5f, cy = h * 0.5f;
        float rimOuter = radius;
        float rimInner = radius - Mathf.Max(6f, radius * 0.035f);
        float post = Mathf.Max(9f, radius * 0.028f);     // the thick duplex posts
        float hair = Mathf.Max(1.4f, radius * 0.004f);   // the fine lines
        float milStep = radius * 0.105f;
        float milDot = Mathf.Max(1.8f, radius * 0.009f);

        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0f;
                var col = new Color32(0, 0, 0, 255);

                if (d > rimInner)
                {
                    // the tube: solid dark, feathering into the glass at the very edge
                    a = Mathf.Clamp01((d - rimInner) / Mathf.Max(1.5f, rimOuter - rimInner));
                    a = Mathf.Max(a, d > rimOuter ? 1f : a);
                    if (d > rimOuter) a = 1f;
                }
                else
                {
                    // soft vignette inside the glass
                    float t = Mathf.InverseLerp(rimInner * 0.72f, rimInner, d);
                    a = t * 0.45f;

                    // duplex posts: thick near the edge, then thin to the middle
                    bool horiz = Mathf.Abs(dy) < post * 0.5f;
                    bool vert = Mathf.Abs(dx) < post * 0.5f;
                    float edgeZone = rimInner * 0.62f;
                    if ((horiz || vert) && d > edgeZone) a = Mathf.Max(a, 0.92f);

                    // fine crosshair
                    if (Mathf.Abs(dy) < hair || Mathf.Abs(dx) < hair) a = Mathf.Max(a, 0.78f);

                    // the small gap in the middle, so the point of aim stays clear
                    if (Mathf.Abs(dx) < hair * 1.2f && Mathf.Abs(dy) < hair * 1.2f) a = t * 0.45f;

                    // mil dots down and across
                    for (int i = 1; i <= 3; i++)
                    {
                        float off = i * milStep;
                        if (Mathf.Abs(dy - off) < milDot && Mathf.Abs(dx) < milDot) a = Mathf.Max(a, 0.85f);
                        if (Mathf.Abs(dx - off) < milDot && Mathf.Abs(dy) < milDot) a = Mathf.Max(a, 0.70f);
                        if (Mathf.Abs(dx + off) < milDot && Mathf.Abs(dy) < milDot) a = Mathf.Max(a, 0.70f);
                    }
                }

                px[y * w + x] = new Color32(col.r, col.g, col.b, (byte)(Mathf.Clamp01(a) * 255));
            }

        var t2 = new Texture2D(w, h, TextureFormat.RGBA32, false);
        t2.SetPixels32(px);
        t2.Apply();
        return t2;
    }
}
