using UnityEngine;

// On every warren. Keeps up to maxAlive rabbits around the warren and spawns a new one
// after respawnDelay seconds when one is killed.
public class RabbitSpawner : MonoBehaviour
{
    public GameObject template;       // hidden rabbit that is copied
    public int maxAlive = 3;
    public float respawnDelay = 6f;
    float timer;

    void Start()
    {
        for (int i = 0; i < maxAlive; i++) Spawn();
        timer = respawnDelay;
    }

    void Update()
    {
        int alive = 0;
        foreach (var r in RabbitAI.All) if (r.owner == this && !r.IsDead) alive++;
        if (alive >= maxAlive) { timer = respawnDelay; return; }
        timer -= Time.deltaTime;
        if (timer <= 0f) { Spawn(); timer = respawnDelay; }
    }

    void Spawn()
    {
        if (template == null) return;
        Vector2 r = Random.insideUnitCircle.normalized * Random.Range(1.5f, 4f);
        Vector3 p = transform.position + new Vector3(r.x, 0, r.y);
        var t = Terrain.activeTerrain;
        if (t != null) p.y = t.SampleHeight(p) + t.transform.position.y;
        var g = Instantiate(template, p, Quaternion.Euler(0, Random.value * 360f, 0), transform.parent);
        g.name = "Rabbit";
        g.SetActive(true);
        var ai = g.GetComponent<RabbitAI>();
        ai.home = transform.position; ai.owner = this;
    }
}
