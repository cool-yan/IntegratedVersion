using UnityEngine;

public class FishMovement : MonoBehaviour
{
    [Header("Movement Speed")]
    public float minSwimSpeed = 1.5f;
    public float maxSwimSpeed = 3.2f;
    public float verticalSwimSpeed = 1.2f;
    public float turnSpeed = 2.5f;

    [Header("Model Orientation")]
    [Tooltip("Adjust if your fish model swims sideways or backwards (e.g., 90, -90, or 180).")]
    public float modelYawOffset = 0f;
    [Tooltip("Adjust if your imported fish model lies flat on its side (e.g., -90 or 90).")]
    public float modelPitchOffset = 0f;

    [Header("Obstacle & Seabed Avoidance")]
    public float lookAheadDistance = 2.0f;
    public float minFloorClearance = 0.6f;
    public LayerMask obstacleMask = ~0;

    [Header("Waypoint Timing")]
    public float waypointReachDistance = 1.2f;
    public float maxWaypointTime = 8f;

    private Bounds swimBounds;
    private float WaterCeilingY = 17f;
    private bool hasCustomBounds = false;
    private Vector3 currentWaypoint;
    private float currentSpeed;
    private float targetSpeed;
    private float waypointTimer;
    private float repathCooldown;
    private int effectiveMask;

    private void Awake()
    {
        effectiveMask = obstacleMask & ~LayerMask.GetMask("Player", "Weapon");
    }

    private void Start()
    {
        if (!hasCustomBounds)
        {
            swimBounds = new Bounds(transform.position, new Vector3(16f, 6f, 16f));
            WaterCeilingY = swimBounds.max.y;
        }

        targetSpeed = Random.Range(minSwimSpeed, maxSwimSpeed);
        currentSpeed = targetSpeed;
        PickNewWaypoint();
    }

    public void SetSwimBounds(Bounds bounds)
    {
        SetSwimBounds(bounds, bounds.max.y);
    }

    public void SetSwimBounds(Bounds bounds, float ceilingY)
    {
        swimBounds = bounds;
        WaterCeilingY = Mathf.Min(bounds.max.y, ceilingY);
        hasCustomBounds = true;
    }

    private void Update()
    {
        waypointTimer += Time.deltaTime;
        if (repathCooldown > 0f)
            repathCooldown -= Time.deltaTime;

        Vector3 toTarget = currentWaypoint - transform.position;
        Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
        float horizontalDistance = flatToTarget.magnitude;

        Vector3 swimForward = Quaternion.Euler(0f, -modelYawOffset, 0f) * transform.forward;
        swimForward.y = 0f;
        if (swimForward.sqrMagnitude > 0.001f)
            swimForward.Normalize();
        else
            swimForward = Vector3.forward;


        bool blockedAhead = repathCooldown <= 0f && IsPathBlocked(swimForward);
        if (horizontalDistance <= waypointReachDistance || waypointTimer >= maxWaypointTime || blockedAhead)
        {
            PickNewWaypoint();
            toTarget = currentWaypoint - transform.position;
            flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
        }

        
        if (flatToTarget.sqrMagnitude > 0.05f)
        {
            Vector3 flatDir = flatToTarget.normalized;
            Quaternion targetRotation = Quaternion.LookRotation(flatDir) * Quaternion.Euler(modelPitchOffset, modelYawOffset, 0f);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, turnSpeed * Time.deltaTime);
        }

        currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * 1.5f);

        
        Vector3 nextPos = transform.position + swimForward * currentSpeed * Time.deltaTime;
        nextPos.y = Mathf.MoveTowards(transform.position.y, currentWaypoint.y, verticalSwimSpeed * Time.deltaTime);

        nextPos.y = ClampSafeHeight(nextPos);
        transform.position = nextPos;
    }

    private bool IsPathBlocked(Vector3 direction)
    {
        if (direction.sqrMagnitude < 0.001f) return false;
        return Physics.SphereCast(transform.position, 0.25f, direction, out _, lookAheadDistance, effectiveMask, QueryTriggerInteraction.Ignore);
    }

    private void PickNewWaypoint()
    {
        waypointTimer = 0f;
        repathCooldown = 0.4f;
        targetSpeed = Random.Range(minSwimSpeed, maxSwimSpeed);

        for (int i = 0; i < 12; i++)
        {
            float x = Random.Range(swimBounds.min.x, swimBounds.max.x);
            float z = Random.Range(swimBounds.min.z, swimBounds.max.z);

            if (!TryGetValidWaterRange(x, z, out float minY, out float maxY))
                continue;

            Vector3 candidate = new Vector3(x, Random.Range(minY, maxY), z);
            Vector3 dir = candidate - transform.position;

            if (!Physics.SphereCast(transform.position, 0.25f, dir.normalized, out _, Mathf.Min(dir.magnitude, lookAheadDistance), effectiveMask, QueryTriggerInteraction.Ignore))
            {
                currentWaypoint = candidate;
                return;
            }
        }

        
        float fallbackX = Mathf.Clamp(transform.position.x + Random.Range(-5f, 5f), swimBounds.min.x, swimBounds.max.x);
        float fallbackZ = Mathf.Clamp(transform.position.z + Random.Range(-5f, 5f), swimBounds.min.z, swimBounds.max.z);
        float fallbackY = transform.position.y;

        if (TryGetValidWaterRange(fallbackX, fallbackZ, out float safeMinY, out float safeMaxY))
            fallbackY = Mathf.Clamp(fallbackY, safeMinY, safeMaxY);

        currentWaypoint = new Vector3(fallbackX, fallbackY, fallbackZ);
    }

    private bool TryGetValidWaterRange(float x, float z, out float minY, out float maxY)
    {
        minY = swimBounds.min.y;
        maxY = WaterCeilingY;

        float rayTop = Mathf.Max(swimBounds.max.y, WaterCeilingY) + 50f;
        float rayDistance = (rayTop - swimBounds.min.y) + 10f;

        if (Physics.Raycast(new Vector3(x, rayTop, z), Vector3.down, out RaycastHit hit, rayDistance, effectiveMask, QueryTriggerInteraction.Ignore))
        {
            minY = Mathf.Max(minY, hit.point.y + minFloorClearance);
        }

        return minY <= maxY;
    }

    private float ClampSafeHeight(Vector3 pos)
    {
        if (TryGetValidWaterRange(pos.x, pos.z, out float minY, out float maxY))
        {
            return Mathf.Clamp(pos.y, minY, maxY);
        }

        return Mathf.Clamp(pos.y, swimBounds.min.y, Mathf.Max(minY, maxY));
    }
}