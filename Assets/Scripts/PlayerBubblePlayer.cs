using System;
using UnityEngine;

public class PlayerParticleEffects : MonoBehaviour
{
    [Header("Bubble Particle Reference")]
    public ParticleSystem bubbleParticleSystem;

    [Header("Bubble Audio")]
    public AudioSource audioSource; 
    
    public AudioClip[] gargleClips; 
    [Range(0f, 1f)]
    public float bubbleVolume = 0.85f; 
    public float minPitch = 0.95f; 
    public float maxPitch = 1.05f;

    [Header("Water Detection")]
    public Camera playerCamera;
    public bool useWaterSurfaceHeight = true;
    [Tooltip("Match the Water Surface Y used in FishSpawner (or set to 999 if always underwater).")]
    public float waterSurfaceY = 10f;
    public string waterTriggerTag = "Water";

    [Header("Bubble Timing")]
    public float minBubbleInterval = 5f;
    public float maxBubbleInterval = 8f;
    [Tooltip("If checked, emits a bubble burst immediately when submerging.")]
    public bool burstImmediatelyOnSubmerge = false;

    public bool IsUnderwater { get; private set; }
    public event Action OnBubbleBurst;

    private float bubbleTimer;
    private bool wasUnderwater;
    private int waterTriggerCount;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;
        }

        ResetBubbleTimer();
    }

    private void Start()
    {
        if (bubbleParticleSystem != null)
            bubbleParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    private void Update()
    {
        UpdateUnderwaterState();
        HandleBubbleBursts();
    }

    private void UpdateUnderwaterState()
    {
        bool inTrigger = waterTriggerCount > 0;
        bool belowSurface = false;

        if (useWaterSurfaceHeight)
        {
            float headY = playerCamera != null ? playerCamera.transform.position.y : transform.position.y + 1.5f;
            belowSurface = headY < waterSurfaceY;
        }

        IsUnderwater = inTrigger || belowSurface;
    }

    private void HandleBubbleBursts()
    {
        if (bubbleParticleSystem == null) return;

        if (!IsUnderwater)
        {
            wasUnderwater = false;
            return;
        }

        if (!wasUnderwater)
        {
            wasUnderwater = true;
            if (burstImmediatelyOnSubmerge)
            {
                TriggerBubbleBurst();
                ResetBubbleTimer();
                return;
            }

            ResetBubbleTimer();
        }

        bubbleTimer -= Time.deltaTime;
        if (bubbleTimer <= 0f)
        {
            TriggerBubbleBurst();
            ResetBubbleTimer();
        }
    }

    private void TriggerBubbleBurst()
    {
        bubbleParticleSystem.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        bubbleParticleSystem.Play(true);
        PlayGargleSound(); 
        OnBubbleBurst?.Invoke();
    }

    private void PlayGargleSound()
    {
        if (audioSource == null || gargleClips == null || gargleClips.Length == 0) return;

        AudioClip clip = gargleClips[UnityEngine.Random.Range(0, gargleClips.Length)];
        if (clip == null) return;

        audioSource.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
        audioSource.PlayOneShot(clip, bubbleVolume);
    }

    private void ResetBubbleTimer()
    {
        float min = Mathf.Max(0.5f, minBubbleInterval);
        float max = Mathf.Max(min, maxBubbleInterval);
        bubbleTimer = UnityEngine.Random.Range(min, max);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!string.IsNullOrEmpty(waterTriggerTag) && other.CompareTag(waterTriggerTag))
            waterTriggerCount++;
    }

    private void OnTriggerExit(Collider other)
    {
        if (!string.IsNullOrEmpty(waterTriggerTag) && other.CompareTag(waterTriggerTag))
            waterTriggerCount = Mathf.Max(0, waterTriggerCount - 1);
    }
}