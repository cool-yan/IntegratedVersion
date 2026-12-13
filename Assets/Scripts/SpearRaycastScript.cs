using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

public class SpearRaycastScript : MonoBehaviour
{
    [Header("Spear Controller")]
    public SpearController spearController;
    public Camera playerCamera;

    [Header("Dual Raycast Settings")]
    [Tooltip("Longer raycast: checks if a fish is within spear reach.")]
    public float longRange = 3.0f;
    [Tooltip("Shorter resting raycast: extends out to Long Range during an attack.")]
    public float shortRestRange = 0.8f;
    [Tooltip("How fast the short raycast extends to match Long Range (seconds).")]
    public float thrustDuration = 0.25f;
    [Tooltip("Tip thickness in meters (0 = thin raycast, 0.12 = forgiving tip width).")]
    public float rayThickness = 0.12f;

    [Header("Hit Effects & Target")]
    public GameObject bloodParticlePrefab;
    public string fishTag = "Lionfish";

    public AudioSource audioSource;
    public AudioClip hitSound;

    [Header("Lionfish Target Counter")]
    public static int lionfishCaught = 0;
    public int targetGoal = 10;
    public UnityEvent onAllTargetsCaught;

    private TextMeshProUGUI targetCounterText;
    private int castMask;
    private float currentShortRange;
    private bool isExtending = false;
    private Coroutine thrustRoutine;
    private SpearController subscribedSpear;

    public bool IsFishInRange { get; private set; }

    void Awake()
    {

        Debug.Log(fishTag);

    }

    void Start()
    {
        if (spearController == null)
            spearController = GetComponentInChildren<SpearController>(true);

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main;

        // Ignore Player and Weapon layers so raycasts never hit your own capsule
        castMask = ~LayerMask.GetMask("Player", "Weapon");
        currentShortRange = shortRestRange;
        targetGoal = MissionDataScript.requiredAmount;
        lionfishCaught = 0;

        GameObject textObj = GameObject.FindWithTag("TargetCounter");
        if (textObj == null)
            textObj = GameObject.FindWithTag("LionFishCounter");

        if (textObj != null)
            targetCounterText = textObj.GetComponent<TextMeshProUGUI>();

        UpdateCounterUI();
        BindSpearEvent();

    }

    private void OnEnable()
    {
        currentShortRange = shortRestRange;
        isExtending = false;
        BindSpearEvent();
    }

    private void OnDisable()
    {
        UnbindSpearEvent();

        if (thrustRoutine != null)
        {
            StopCoroutine(thrustRoutine);
            thrustRoutine = null;
        }
    }

    private void BindSpearEvent()
    {
        if (spearController == null)
            spearController = GetComponentInChildren<SpearController>(true);

        if (spearController != null && subscribedSpear != spearController)
        {
            UnbindSpearEvent();
            subscribedSpear = spearController;
            subscribedSpear.OnAttackStarted += HandleAttackStarted;
        }
    }

    private void UnbindSpearEvent()
    {
        if (subscribedSpear != null)
        {
            subscribedSpear.OnAttackStarted -= HandleAttackStarted;
            subscribedSpear = null;
        }
    }

    void Update()
    {
        if (spearController == null || !spearController.gameObject.activeInHierarchy)
        {
            IsFishInRange = false;
            return;
        }
        if (spearController == null || subscribedSpear != spearController)
            BindSpearEvent();

        IsFishInRange = CastForLionfish(longRange, out _, out _);
    }

    void HandleAttackStarted()
    {
        Debug.Log("[SpearRaycast] 收到挥叉事件");
        if (thrustRoutine != null)
            StopCoroutine(thrustRoutine);

        thrustRoutine = StartCoroutine(ExtendShortRaycast());
    }

    IEnumerator ExtendShortRaycast()
    {
        isExtending = true;
        bool hitRegistered = false;
        Collider lastColliderHit = null;

        float elapsed = 0f;
        while (elapsed < thrustDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / thrustDuration);
            currentShortRange = Mathf.Lerp(shortRestRange, longRange, t);

            if (CastForLionfish(currentShortRange, out RaycastHit hit, out Collider anyHit))
            {
                hitRegistered = true;
                HandleFishHit(hit);
            }
            else if (anyHit != null)
            {
                lastColliderHit = anyHit;
            }

            yield return null;
        }

        if (!hitRegistered)
        {
            if (lastColliderHit != null)
                Debug.LogWarning($"[SpearRaycast] Hit '{lastColliderHit.name}' (Tag: '{lastColliderHit.tag}'), expected Tag '{fishTag}'.");
            else
                Debug.LogWarning($"[SpearRaycast] Thrust missed—no collider detected within {longRange}m.");
        }

        currentShortRange = shortRestRange;
        isExtending = false;
        thrustRoutine = null;
    }

    bool CastForLionfish(float range, out RaycastHit hit, out Collider anyColliderHit)
    {
        hit = default;
        anyColliderHit = null;

        if (playerCamera == null && Camera.main != null)
            playerCamera = Camera.main;
        if (playerCamera == null) return false;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));



        bool didHit = rayThickness > 0f
            ? Physics.SphereCast(ray, rayThickness, out hit, range, castMask, QueryTriggerInteraction.Collide)
            : Physics.Raycast(ray, out hit, range, castMask, QueryTriggerInteraction.Collide);

        // Fallback thin raycast in case SphereCast started overlapping a point-blank fish
        if (!didHit && rayThickness > 0f)
            didHit = Physics.Raycast(ray, out hit, range, castMask, QueryTriggerInteraction.Collide);

        if (!didHit) return false;


        anyColliderHit = hit.collider;
        return FindLionfishRoot(hit.transform) != null;
    }

    void HandleFishHit(RaycastHit hit)
    {
        GameObject fishTarget = FindLionfishRoot(hit.transform);
        if (fishTarget == null) return;

        if (bloodParticlePrefab != null)
        {
            // SphereCast overlaps return (0,0,0) for hit.point — fall back to the fish's center
            Vector3 spawnPos = hit.point != Vector3.zero
                ? hit.point
                : hit.collider.bounds.center;

            Quaternion spawnRot = hit.normal != Vector3.zero
                ? Quaternion.LookRotation(hit.normal)
                : Quaternion.identity;

            GameObject fx = Instantiate(bloodParticlePrefab, spawnPos, spawnRot);

            // Force-play all ParticleSystems in case "Play On Awake" is unchecked on BloodCloud
            foreach (ParticleSystem ps in fx.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.Play(true);
            }

            Destroy(fx, 2.5f);
        }

        if (audioSource != null && hitSound != null)
            audioSource.PlayOneShot(hitSound);

        Destroy(fishTarget);

        lionfishCaught++;
        MissionDataScript.CollectedOne();
        UpdateCounterUI();

        if (lionfishCaught >= targetGoal)
            onAllTargetsCaught?.Invoke();
    }

    GameObject FindLionfishRoot(Transform current)
    {
        while (current != null)
        {
            if (current.tag.Equals(fishTag, StringComparison.OrdinalIgnoreCase))
                return current.gameObject;

            current = current.parent;
        }
        return null;
    }

    void UpdateCounterUI()
    {
        if (targetCounterText != null)
            targetCounterText.text = $"{lionfishCaught} / {targetGoal}";
    }

    public static void ResetCounter()
    {
        lionfishCaught = 0;
    }

    void OnDrawGizmos()
    {
        if (spearController != null && !spearController.gameObject.activeInHierarchy)
            return;

        Camera cam = playerCamera != null ? playerCamera : Camera.main;
        if (cam == null) return;

        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        // Long detection raycast (green when fish is in range, cyan otherwise)
        Gizmos.color = IsFishInRange ? Color.green : Color.cyan;
        Gizmos.DrawLine(ray.origin, ray.origin + ray.direction * longRange);

        // Short extending attack raycast (red during thrust, yellow at rest)
        float activeShort = Application.isPlaying ? currentShortRange : shortRestRange;
        Gizmos.color = isExtending ? Color.red : Color.yellow;
        Vector3 shortEnd = ray.origin + ray.direction * activeShort;
        Gizmos.DrawLine(ray.origin, shortEnd);
        if (rayThickness > 0f)
            Gizmos.DrawWireSphere(shortEnd, rayThickness);
    }
}