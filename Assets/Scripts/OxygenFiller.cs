using UnityEngine;

public class OxygenFiller : MonoBehaviour
{
    [Header("Oxygen Refill")]
    public float refillRatePerSecond = 25f;

    [Tooltip("Used if no Collider is already attached to this Particle System.")]
    public float defaultTriggerRadius = 2.5f;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col == null)
        {
            SphereCollider sphere = gameObject.AddComponent<SphereCollider>();
            sphere.radius = defaultTriggerRadius;
            col = sphere;
        }

        col.isTrigger = true;
    }

    private void OnTriggerStay(Collider other)
    {
        PlayerVitalsScript vitals = other.GetComponentInParent<PlayerVitalsScript>();
        if (vitals == null) return;

        bool isSubmerged = vitals.playerHead != null
            && vitals.waterSurface != null
            && vitals.playerHead.position.y < vitals.waterSurface.position.y;

        
        float effectiveRate = isSubmerged
            ? refillRatePerSecond + vitals.oxygenDrainRate
            : refillRatePerSecond;

        vitals.currentOxygen = Mathf.Min(
            vitals.maxOxygen,
            vitals.currentOxygen + effectiveRate * Time.deltaTime
        );
    }
}