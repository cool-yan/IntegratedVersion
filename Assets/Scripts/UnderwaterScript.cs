using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

public class UnderwaterScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public Transform playerHead;
    public Transform waterSurface; // Water plane
    public Volume waterVolume;

    public Color underwaterFogColor; 
    public float underwaterFogDensity = 0.05f;

    public bool defaultFogEnabled = true;
    public Color defaultFogColor;



    [Header("Water Particles & Ambient Sound")]
    public ParticleSystem waterParticle;
    public AudioSource ambientSound;
    public AudioClip underwaterSound;

    [Header("Submerge & Emerge sounds")]
    public AudioClip Emerge;
    public AudioClip Submerge;
    public static bool IsUnderwater { get; private set; }


    private float defaultFogDensity;

    private FogMode defaultFogMode;

    private bool isUnderwater = false;


    void Start()
    {
        defaultFogEnabled = RenderSettings.fog;
        defaultFogColor = RenderSettings.fogColor;
        defaultFogDensity = RenderSettings.fogDensity;
        defaultFogMode = RenderSettings.fogMode;

        if (waterVolume != null)
        {
            waterVolume.weight = 0f;
        }

        if(waterParticle != null)
        {
           waterParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        if (ambientSound == null)
        {
            ambientSound = gameObject.AddComponent<AudioSource>();
        }
        ambientSound.playOnAwake = false;
        ambientSound.spatialBlend = 0f;
        ambientSound.loop = true;
        if (underwaterSound != null)
        {
            ambientSound.clip = underwaterSound;
        }

            
    }

    // Update is called once per frame
    void Update()
    {
        bool isCurrentlyUnderwater = playerHead.position.y < waterSurface.position.y;
       
        

        if(isCurrentlyUnderwater != isUnderwater)
        {
            UpdateFogSettings(isCurrentlyUnderwater);
            isUnderwater = isCurrentlyUnderwater;
            UpdateWaterParticle(isCurrentlyUnderwater);

            if (ambientSound != null)
            {
                AudioClip transitionClip = isCurrentlyUnderwater ? Submerge : Emerge;
                if (transitionClip != null)
                    ambientSound.PlayOneShot(transitionClip);
            }
        }

        
    }

    void UpdateFogSettings(bool underWater)
    {
        if (underWater)
        {
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = underwaterFogColor;
            RenderSettings.fogDensity = underwaterFogDensity;

            if(waterVolume != null)
                waterVolume.weight = 1f;
        }
        else
        {
            RenderSettings.fog = defaultFogEnabled;
            RenderSettings.fogMode = defaultFogMode;
            RenderSettings.fogColor = defaultFogColor;
            RenderSettings.fogDensity = defaultFogDensity;

            if(waterVolume != null)
                waterVolume.weight = 0f;
        }
    }

    void UpdateWaterParticle(bool underwater)
    {
        if (underwater)
        {
            waterParticle.Play(true);
            ambientSound.Play();
        }
        else
        {
            waterParticle.Stop(true , ParticleSystemStopBehavior.StopEmittingAndClear);
            ambientSound.Stop();
        }
    }

}
