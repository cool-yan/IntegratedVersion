using UnityEngine;
using UnityEngine.InputSystem;

public class PlaySoundsScript : MonoBehaviour
{
    public AudioClip sound1;
    public AudioClip sound2;
    public AudioClip sound3;
    AudioSource source;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        source = GetComponent<AudioSource>();
        source.clip = sound1;
    }

    // Update is called once per frame
    void Update()
    {
        if (Mouse.current != null)
        {
            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                source.Play();
            }
        }
    }
}
