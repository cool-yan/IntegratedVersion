using UnityEngine;

// Fade-in for the whole menu and a gentle floating title.
public class MenuFx : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform title;
    public float fadeTime = 1f, bobAmount = 8f, bobSpeed = 1.2f;
    float t;
    Vector2 basePos;

    void Start()
    {
        if (title != null) basePos = title.anchoredPosition;
        if (group != null) group.alpha = 0f;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime;
        if (group != null) group.alpha = Mathf.Clamp01(t / fadeTime);
        if (title != null) title.anchoredPosition = basePos + Vector2.up * Mathf.Sin(t * bobSpeed) * bobAmount;
    }
}
