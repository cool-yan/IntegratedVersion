using UnityEngine;

// Player preferences the options panel writes and every scene reads back.
public static class GameSettings
{
    const string VolumeKey = "masterVolume";

    public static float Volume
    {
        get { return PlayerPrefs.GetFloat(VolumeKey, 1f); }
        set
        {
            float v = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, v);
            PlayerPrefs.Save();
            AudioListener.volume = v;
        }
    }

    public static bool Fullscreen
    {
        get { return Screen.fullScreen; }
        set { Screen.fullScreen = value; }
    }

    // Call once per scene so the stored volume is in force in play, not just in the menu.
    public static void Apply()
    {
        AudioListener.volume = Mathf.Clamp01(Volume);
    }
}
