using UnityEngine;

public class LionfishHazard : MonoBehaviour
{
    [Header("Venom Sting Settings")]
    public float stingRadius = 1.8f;
    [Tooltip("Sting Damage")]
    public float stingDamage = 15f;
    [Tooltip("Stings Cooldown")]
    public float stingCooldown = 1.2f;

    [Header("Sting Audio")]
    public AudioClip stingSound;
    [Range(0f, 1f)]
    public float soundVolume = 0.9f;

    private PlayerVitalsScript playerVitals;
    private Transform playerBodyTarget;
    private AudioSource audioSource;
    private float cooldownTimer;

    private void Awake()
    {
        if (stingSound != null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0.5f;
        }
    }

    private void Start()
    {
        playerVitals = FindFirstObjectByType<PlayerVitalsScript>();
        if (playerVitals != null)
        {
            playerBodyTarget = playerVitals.transform;
        }
    }

    private void Update()
    {
        if (cooldownTimer > 0f)
        {
            cooldownTimer -= Time.deltaTime;
            return;
        }

        if (playerVitals == null || playerVitals.currentHealth <= 0f) return;

        // Check distance against both the player's body center and head/camera
        Vector3 bodyCenter = playerBodyTarget.position + Vector3.up * 0.9f;
        float distToBody = Vector3.Distance(transform.position, bodyCenter);
        float distToHead = playerVitals.playerHead != null
            ? Vector3.Distance(transform.position, playerVitals.playerHead.position)
            : distToBody;

        if (Mathf.Min(distToBody, distToHead) <= stingRadius)
        {
            StingPlayer();
        }
    }

    private void StingPlayer()
    {
        playerVitals.TakeDamage(stingDamage);
        cooldownTimer = stingCooldown;
        Debug.Log("Stung Player");

        if (audioSource != null && stingSound != null)
        {
            audioSource.PlayOneShot(stingSound, soundVolume);
        }
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.35f);
        Gizmos.DrawWireSphere(transform.position, stingRadius);
    }
}