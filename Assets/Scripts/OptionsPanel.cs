using UnityEngine;
using UnityEngine.UI;

// Sits on the Options overlay: keeps the slider and the fullscreen box in step with
// the stored settings. Listeners are added in code because a scene cannot serialise
// a listener that needs the slider's live value.
public class OptionsPanel : MonoBehaviour
{
    public Slider masterSlider;
    public Slider sfxSlider;
    public Slider musicSlider;

    public Text master_txt, sfx_txt, bgm_txt;
    void OnEnable()
    {
        var m = AudioSettingsManager.Instance;

        masterSlider.onValueChanged.AddListener(OnMasterChanged);
        sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        musicSlider.onValueChanged.AddListener(OnMusicChanged);
    }

    void OnDisable()
    {
        masterSlider.onValueChanged.RemoveListener(OnMasterChanged);
        sfxSlider.onValueChanged.RemoveListener(OnSfxChanged);
        musicSlider.onValueChanged.RemoveListener(OnMusicChanged);

        AudioSettingsManager.Instance?.Save();
    }

    void OnMasterChanged(float v) => ShowVolume(v, master_txt);
    void OnSfxChanged(float v) => ShowVolume(v, sfx_txt);
    void OnMusicChanged(float v) => ShowVolume(v, bgm_txt);

    void ShowVolume(float v, Text v_txt)
    {
        if (v_txt != null) v_txt.text = Mathf.RoundToInt(v * 100f) + "%";
    }
}
