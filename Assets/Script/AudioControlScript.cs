using UnityEngine;
using UnityEngine.UI;

public class AudioControlScript : MonoBehaviour
{
    public Slider masterSlider;
    public Slider sfxSlider;
    public Slider musicSlider;

    void OnEnable()
    {
        var m = AudioSettingsManager.Instance;

        masterSlider.SetValueWithoutNotify(m.GetVolume(AudioSettingsManager.Master));
        sfxSlider.SetValueWithoutNotify(m.GetVolume(AudioSettingsManager.Sfx));
        musicSlider.SetValueWithoutNotify(m.GetVolume(AudioSettingsManager.Music));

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

    void OnMasterChanged(float v) => AudioSettingsManager.Instance.SetVolume(AudioSettingsManager.Master, v);
    void OnSfxChanged(float v) => AudioSettingsManager.Instance.SetVolume(AudioSettingsManager.Sfx, v);
    void OnMusicChanged(float v) => AudioSettingsManager.Instance.SetVolume(AudioSettingsManager.Music, v);
}