using System.Collections.Generic;
using UnityEngine;

// European rabbit: wanders near its warren, hops away when the player gets close.
// After being shot (Die) it lies on the ground until the player picks it up.
public class RabbitAI : MonoBehaviour
{
    public static readonly List<RabbitAI> All = new List<RabbitAI>();

    public Vector3 home;
    public Transform visual;
    public RabbitSpawner owner;
    public float wanderRadius = 6f, fleeDistance = 14f, walkSpeed = 1.5f, fleeSpeed = 7f;
    public float mapHalfX = 37f, mapHalfZ = 29f;

    public bool IsDead { get; private set; }

    Transform player;
    Vector3 target;
    float wait, deadTimer;
    RabbitGait gait;

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        target = transform.position;
        gait = GetComponent<RabbitGait>();
    }

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;
        var c = GetComponent<Collider>();
        if (c != null) c.enabled = false;               // shots pass through the body now
        if (gait != null) gait.Freeze();
        if (visual != null)
        {
            visual.localRotation = Quaternion.Euler(0, 0, 90);
            visual.localPosition = new Vector3(0.2f, 0.17f, 0);
            visual.localScale = Vector3.one * 1.25f;
        }
    }

    void Update()
    {
        if (IsDead)
        {
            deadTimer += Time.deltaTime;
            if (deadTimer > 90f) Destroy(gameObject);   // old rabbits disappear
            return;
        }

        Vector3 pos = transform.position;
        Vector3 dir = Vector3.zero;
        float speed = 0f;
        bool flee = false;

        if (player != null)
        {
            Vector3 toP = player.position - pos; toP.y = 0;
            if (toP.magnitude < fleeDistance) { flee = true; dir = -toP.normalized; speed = fleeSpeed; }
        }
        if (!flee)
        {
            wait -= Time.deltaTime;
            Vector3 toT = target - pos; toT.y = 0;
            if (wait <= 0f || toT.sqrMagnitude < 1f)
            {
                Vector2 r = Random.insideUnitCircle * wanderRadius;
                target = home + new Vector3(r.x, 0, r.y);
                wait = Random.Range(1.5f, 4f);
            }
            dir = target - pos; dir.y = 0;
            if (dir.sqrMagnitude > 0.25f) { dir.Normalize(); speed = walkSpeed; } else { dir = Vector3.zero; }
        }

        pos += dir * speed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, -mapHalfX, mapHalfX);
        pos.z = Mathf.Clamp(pos.z, -mapHalfZ, mapHalfZ);
        var t = Terrain.activeTerrain;
        if (t != null) pos.y = t.SampleHeight(pos) + t.transform.position.y;
        transform.position = pos;

        // the legs, the hop and the pitch of the body all come from the gait
        if (gait != null) gait.Tick(speed, fleeSpeed, Time.deltaTime);

        if (dir.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), Time.deltaTime * 8f);
    }
}
