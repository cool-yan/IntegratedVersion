using UnityEngine;
using UnityEngine.InputSystem;

public class MouseParticleFollowScript : MonoBehaviour
{
    private RectTransform rect;
    private RectTransform parentRect;
    private Canvas canvas;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        parentRect = rect.parent as RectTransform;
        canvas = GetComponentInParent<Canvas>();
    }

    void Update()
    {
        if (Mouse.current == null) return;

        Vector2 mousePos = Mouse.current.position.ReadValue();

        Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : canvas.worldCamera;

        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            parentRect, mousePos, cam, out Vector2 localPos))
        {
            rect.position = parentRect.TransformPoint(localPos);
        }
    }
}



