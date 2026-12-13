using System.Collections.Generic;
using UnityEngine;

public class FishSpawner : MonoBehaviour
{
    [Header("Fish Prefabs (Lionfish + Ambient Reef Fish)")]
    [Tooltip("Drag all your fish prefabs here. Add Lionfish multiple times if you want a higher Lionfish ratio.")]
    public GameObject[] fishPrefabs;

    [Header("Population & Respawn")]
    [Tooltip("How many fish spawn immediately when the game starts.")]
    public int initialSpawnCount = 20;
    [Tooltip("Maximum fish alive in this zone at one time.")]
    public int maxActiveFish = 25;
    [Tooltip("Seconds between spawning replacement fish when below Max Active Fish.")]
    public float respawnInterval = 3f;

    [Header("3D Swim & Spawn Zone")]
    [Tooltip("Size of the underwater box where fish spawn and swim.")]
    public Vector3 swimZoneSize = new Vector3(40f, 10f, 40f);
    public Transform waterSurface;      
    public float waterSurfaceY = 10f;   
    public float surfaceMargin = 0.6f;
    public float minHeightAboveGround = 0.8f;
    public LayerMask groundMask = ~0;

    [Header("Debug Visuals")]
    public Color gizmoColor = new Color(0f, 0.85f, 1f, 0.25f);

    private readonly List<GameObject> activeFish = new List<GameObject>();
    private float spawnTimer;
    private int effectiveGroundMask;

    private void Awake()
    {
        effectiveGroundMask = groundMask & ~LayerMask.GetMask("Player", "Weapon");
    }

    private void Start()
    {
        if (fishPrefabs == null || fishPrefabs.Length == 0)
        {
            Debug.LogWarning("[FishSpawner] No fish prefabs assigned!");
            return;
        }

        int count = Mathf.Min(initialSpawnCount, maxActiveFish);
        for (int i = 0; i < count; i++)
        {
            SpawnSingleFish(i % fishPrefabs.Length);
        }
    }

    private void Update()
    {
        if (fishPrefabs == null || fishPrefabs.Length == 0) return;

        // Clean up references to Lionfish destroyed when caught
        activeFish.RemoveAll(fish => fish == null);

        if (activeFish.Count < maxActiveFish)
        {
            spawnTimer += Time.deltaTime;
            if (spawnTimer >= respawnInterval)
            {
                spawnTimer = 0f;
                int randomIndex = Random.Range(0, fishPrefabs.Length);
                SpawnSingleFish(randomIndex);
            }
        }
    }

    private void SpawnSingleFish(int prefabIndex)
    {
        GameObject prefab = fishPrefabs[prefabIndex];
        if (prefab == null) return;

        Bounds zoneBounds = GetZoneBounds();
        float ceilingY = GetWaterCeilingY(zoneBounds);

        if (!TryFindSafeSpawnPosition(zoneBounds, ceilingY, out Vector3 spawnPos))
            return;

        Quaternion randomYaw = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        GameObject spawnedFish = Instantiate(prefab, spawnPos, randomYaw, transform);

        FishMovement movement = spawnedFish.GetComponent<FishMovement>();
        if (movement == null)
        {
            movement = spawnedFish.AddComponent<FishMovement>();
        }

        //movement.SetSwimBounds(zoneBounds, ceilingY); 
        activeFish.Add(spawnedFish);
    }

    private bool TryFindSafeSpawnPosition(Bounds bounds, float ceilingY, out Vector3 spawnPos)
    {
        spawnPos = Vector3.zero;

        for (int attempt = 0; attempt < 25; attempt++)
        {
            float x = Random.Range(bounds.min.x, bounds.max.x);
            float z = Random.Range(bounds.min.z, bounds.max.z);
            float minY = bounds.min.y;
            float maxY = ceilingY;

            float rayTop = Mathf.Max(bounds.max.y, ceilingY) + 50f;
            float rayDistance = (rayTop - bounds.min.y) + 10f;

            if (Physics.Raycast(new Vector3(x, rayTop, z), Vector3.down, out RaycastHit hit, rayDistance, effectiveGroundMask, QueryTriggerInteraction.Ignore))
            {
                minY = Mathf.Max(minY, hit.point.y + minHeightAboveGround);
            }

            if (minY <= maxY)
            {
                float y = Random.Range(minY, maxY);
                spawnPos = new Vector3(x, y, z);
                return true;
            }
        }

        return false;
    }

    public float GetWaterCeilingY(Bounds bounds)
    {
        float rawWaterY = waterSurface != null ? waterSurface.position.y : waterSurfaceY;
        return Mathf.Min(bounds.max.y, rawWaterY - surfaceMargin);
    }

    private Vector3 FindSafeSpawnPosition(Bounds bounds)
    {
        for (int attempt = 0; attempt < 10; attempt++)
        {
            float x = Random.Range(bounds.min.x, bounds.max.x);
            float z = Random.Range(bounds.min.z, bounds.max.z);
            float minY = bounds.min.y;
            float maxY = bounds.max.y;

            Vector3 rayOrigin = new Vector3(x, maxY + 2f, z);
            float rayDistance = (maxY - minY) + 10f;

            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, rayDistance, effectiveGroundMask, QueryTriggerInteraction.Ignore))
            {
                minY = Mathf.Max(minY, hit.point.y + minHeightAboveGround);
            }

            if (minY <= maxY)
            {
                float y = Random.Range(minY, maxY);
                return new Vector3(x, y, z);
            }
        }

        return bounds.center;
    }

    public Bounds GetZoneBounds()
    {
        return new Bounds(transform.position, swimZoneSize);
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = gizmoColor;
        Gizmos.DrawCube(transform.position, swimZoneSize);

        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.9f);
        Gizmos.DrawWireCube(transform.position, swimZoneSize);


        Bounds b = GetZoneBounds();
        float ceilingY = GetWaterCeilingY(b);
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(b.center.x, ceilingY, b.center.z), new Vector3(b.size.x, 0.05f, b.size.z));
    }
}