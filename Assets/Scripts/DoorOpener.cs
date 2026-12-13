using UnityEngine;

// Put on the door's hinge object. The door swings open when the player comes close.
public class DoorOpener : MonoBehaviour
{
    public float openAngle = -90f, openDistance = 2.5f, speed = 4f;
    Transform player;
    Quaternion closed, open;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p != null) player = p.transform;
        closed = transform.localRotation;
        open = closed * Quaternion.Euler(0, openAngle, 0);
    }

    void Update()
    {
        if (player == null) return;
        bool near = (player.position - transform.position).sqrMagnitude < openDistance * openDistance;
        transform.localRotation = Quaternion.Slerp(transform.localRotation, near ? open : closed, Time.deltaTime * speed);
    }
}
