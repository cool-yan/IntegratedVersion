using UnityEngine;

public class WaterBuoyancyScript : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public float floatStrength = 1f;
    public float waterDrag = 0f;
    public float waterAngularDrag = 0f;

    private float waterSurfaceLevelY;

    void Start()
    {
        BoxCollider boxCollider = GetComponent<BoxCollider>(); // Get the BoxCollider component 
        waterSurfaceLevelY = boxCollider != null ? boxCollider.bounds.max.y : transform.position.y; // Use the top of the BoxCollider as the water surface level
    }

    void OnTriggerStay(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null) return;

        float depth = waterSurfaceLevelY - other.bounds.min.y;
        if (depth > 0f)
        {
            // Push upward stronger the deeper the object sinks
            float submersion = Mathf.Clamp01(depth / other.bounds.size.y);
            rb.AddForce(Vector3.up * floatStrength * submersion, ForceMode.Acceleration);

            // Slow down bobbing and spinning in water
            rb.linearDamping = waterDrag;
            rb.angularDamping = waterAngularDrag;
        }
    }

    void OnTriggerExit(Collider other)
    {
        Rigidbody rb = other.attachedRigidbody;
        if (rb == null) return;
        
        rb.linearDamping = 0.05f;
        rb.angularDamping = 0.05f;
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
