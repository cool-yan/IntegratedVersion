using UnityEngine;
using UnityEngine.UI;

// Slides the rain sheets down the menu's glass. Each sheet is one RawImage whose uvRect
// is scrolled every frame, so nothing is created while the menu is up.
public class RainWindow : MonoBehaviour
{
    [System.Serializable]
    public class Layer
    {
        public RawImage image;
        public float speed = 0.4f;   // sheets per second, falling
        public float drift = 0.02f;  // sideways creep, against the wind
    }

    public Layer[] layers;
    public Graphic lampGlow;

    float t;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        t += dt;

        if (layers != null)
            for (int i = 0; i < layers.Length; i++)
            {
                var l = layers[i];
                if (l == null || l.image == null) continue;
                var uv = l.image.uvRect;
                uv.y -= l.speed * dt;
                uv.x += l.drift * dt;
                uv.y -= Mathf.Floor(uv.y);
                uv.x -= Mathf.Floor(uv.x);
                l.image.uvRect = uv;
            }

        if (lampGlow != null)
        {
            var c = lampGlow.color;
            c.a = 0.07f + 0.06f * Mathf.PerlinNoise(t * 0.35f, 0.5f);
            lampGlow.color = c;
        }
    }
}
