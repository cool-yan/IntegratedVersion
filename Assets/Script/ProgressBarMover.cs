using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class ProgressBarMover : MonoBehaviour
{
    Slider slider;

    [Header("For Progressbar")]
    [SerializeField] TMP_Text percent;

    [SerializeField] Image background;
    [SerializeField] Sprite cityView;
    [SerializeField] Sprite underSea;
    [SerializeField] Sprite desert;
    [SerializeField] Sprite paddyfield;
    [SerializeField] Sprite forest;

    [Header("For Icon")]
    [SerializeField] RawImage startIcon;
    [SerializeField] RawImage  targetIcon;
    [SerializeField] Texture[] icons;

    float startValue;
    float targetValue;
    float duration;

    float timer;
    bool moving;

    public float Value => slider.value;
    public bool IsMoving => moving;

    void Awake()
    {
        slider = GetComponent<Slider>();
    }

    public void SetIcon(int from, int to)
    {
        startIcon.texture = icons[from];
        targetIcon.texture = icons[to];
        SetBackground(to);
    }



    public void SetBackground(int bg)
    {
        switch (bg)
        {
            case 0:
            case 1:
                background.sprite = cityView;
                break;
            case 2:
                background.sprite = paddyfield;
                break;
            case 3:
                background.sprite = desert;
                break;
            case 4:
                background.sprite = forest;
                break;
            default:
                background.sprite = underSea;
                break;
        }
    }
    public void MoveTo(float progressTo, float duration)
    {
        startValue = slider.value;
        targetValue = Mathf.Clamp01(progressTo);
        this.duration = duration;
        timer = 0f;
        moving = true;

        if (duration <= 0f) 
        {
            slider.value = targetValue;
            moving = false;
        }
    }

    public void SetImmediate(float value)
    {
        moving = false;
        slider.value = Mathf.Clamp01(value);
    }

    void Update()
    {
        if (!moving) return;

        timer += Mathf.Min(Time.unscaledDeltaTime, 0.033f);
        float t = Mathf.Clamp01(timer / duration);
        slider.value = Mathf.Lerp(startValue, targetValue, t);
        percent.text = (int)(slider.value * 100) + "%";
        if (t >= 1f) moving = false;
    }
}