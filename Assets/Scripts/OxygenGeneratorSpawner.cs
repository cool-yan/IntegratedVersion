using System.Collections.Generic;
using UnityEngine;

public class OxygenBubbleSpawner : MonoBehaviour
{
    [Header("Prefab & Spawn Count")]
    public GameObject oxygenBubblePrefab;
    public int spawnCount = 10;
    [Tooltip("Minimum distance (meters) between any two bubble vents.")]
    public float minSpacing = 18f;

    [Header("Spawn Area & Seabed Detection")]
    public Vector3 spawnZoneSize = new Vector3(150f, 30f, 150f);
    
    public Transform waterSurface;
    public float waterSurfaceY = 10f;
    
    public float minDepthBelowSurface = 1.5f;
    
    public float groundHeightOffset = 0.05f;
    public LayerMask groundMask = ~0;

    [Header("Scene View Gizmo")]
    public Color gizmoColor = new Color(0.2f, 0.95f, 1f, 0.25f);

    private readonly List<Vector3> spawnedPositions = new List<Vector3>();
    private int effectiveGroundMask;

    private void Awake()
    {
        effectiveGroundMask = groundMask & ~LayerMask.GetMask("Player", "Weapon");
    }

    private void Start()
    {
        if (oxygenBubblePrefab == null)
        {
            Debug.LogWarning("[OxygenBubbleSpawner] Assign oxygenBubblePrefab in the Inspector.");
            return;
        }

        SpawnBubbleVents();
    }

    private void SpawnBubbleVents()
    {
        spawnedPositions.Clear();
        Bounds zone = new Bounds(transform.position, spawnZoneSize);
        float surfaceY = waterSurface != null ? waterSurface.position.y : waterSurfaceY;
        float maxAllowedGroundY = surfaceY - minDepthBelowSurface;

        int spawned = 0;
        int maxAttempts = spawnCount * 40;

        for (int attempt = 0; attempt < maxAttempts && spawned < spawnCount; attempt++)
        {
            float x = Random.Range(zone.min.x, zone.max.x);
            float z = Random.Range(zone.min.z, zone.max.z);
            float rayTop = Mathf.Max(zone.max.y, surfaceY) + 50f;
            float rayDistance = (rayTop - zone.min.y) + 20f;

            if (!Physics.Raycast(new Vector3(x, rayTop, z), Vector3.down, out RaycastHit hit, rayDistance, effectiveGroundMask, QueryTriggerInteraction.Ignore))
                continue;

            
            if (hit.point.y > maxAllowedGroundY)
                continue;

            Vector3 candidatePos = hit.point + Vector3.up * groundHeightOffset;

            if (IsTooClose(candidatePos))
                continue;

            Quaternion uprightRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Instantiate(oxygenBubblePrefab, candidatePos, uprightRotation, transform);

            spawnedPositions.Add(candidatePos);
            spawned++;
        }
    }

    private bool IsTooClose(Vector3 pos)
    {
        float minSqr = minSpacing * minSpacing;
        for (int i = 0; i < spawnedPositions.Count; i++)
        {
            if ((spawnedPositions[i] - pos).sqrMagnitude < minSqr)
                return true;
        }
        return false;
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, spawnZoneSize);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.9f);
        Gizmos.DrawWireCube(transform.position, spawnZoneSize);
    }
}