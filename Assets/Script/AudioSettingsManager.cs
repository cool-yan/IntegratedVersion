using UnityEngine;
using UnityEngine.Audio;

public class AudioSettingsManager : MonoBehaviour
{
    public static AudioSettingsManager Instance { get; private set; }

    [SerializeField] private AudioMixer mixer;   
    public const string Master = "MasterVolume";
    public const string Sfx = "SFXVolume";
    public const string Music = "MusicVolume";

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }


    void Start()
    {
        Apply(Master);
        Apply(Sfx);
        Apply(Music);
    }

    public float GetVolume(string param) => PlayerPrefs.GetFloat(param, 1f);

    public void SetVolume(string param, float value)
    {
        value = Mathf.Clamp(value, 0.0001f, 1f);
        mixer.SetFloat(param, Mathf.Log10(value) * 20f);   // 线性值转分贝
        PlayerPrefs.SetFloat(param, value);
    }

    public void Save() => PlayerPrefs.Save();

    void OnApplicationQuit() => Save();

    private void Apply(string param) => SetVolume(param, GetVolume(param));
}