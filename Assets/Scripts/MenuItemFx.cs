using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// A main-menu entry: bare text that warms up, plus a small marker that lights up,
// when the pointer or the keyboard selection is on it.
public class MenuItemFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
                          ISelectHandler, IDeselectHandler
{
    public Text label;
    public Graphic marker;

    public Color restColor = new Color(0.95f, 0.93f, 0.87f);
    public Color hotColor = new Color(1f, 0.86f, 0.44f);
    public float restMarker = 0f, hotMarker = 1f;

    void Start() { SetHot(false); }

    public void OnPointerEnter(PointerEventData e) { SetHot(true); }
    public void OnPointerExit(PointerEventData e) { SetHot(false); }
    public void OnSelect(BaseEventData e) { SetHot(true); }
    public void OnDeselect(BaseEventData e) { SetHot(false); }

    void SetHot(bool hot)
    {
        if (label != null) label.color = hot ? hotColor : restColor;
        if (marker != null)
        {
            var c = marker.color;
            c.a = hot ? hotMarker : restMarker;
            marker.color = c;
        }
    }
}
