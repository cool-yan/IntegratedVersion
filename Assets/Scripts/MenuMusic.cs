using UnityEngine;

// Runs the menu's background track. It fades itself in so the first thing you hear is
// not a note starting out of nowhere, and it keeps looping until the scene unloads.
// Replace the clip on this object to use your own music; nothing else needs to change.
[RequireComponent(typeof(AudioSource))]
public class MenuMusic : MonoBehaviour
{
    public AudioSource source;
    [Range(0f, 1f)] public float volume = 0.55f;
    public float fadeInSeconds = 3f;

    void Awake()
    {
        if (source == null) source = GetComponent<AudioSource>();
        if (source == null) return;

        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;      // 2D: it is the menu's music, not a sound in the world
        source.volume = 0f;
        if (source.clip != null) source.Play();
    }

    void Update()
    {
        if (source == null || source.clip == null) return;
        float step = fadeInSeconds > 0.01f ? volume * Time.unscaledDeltaTime / fadeInSeconds : volume;
        source.volume = Mathf.MoveTowards(source.volume, volume, step);
    }
}
