using UnityEngine;
using System.Collections;

public class SnailScript : MonoBehaviour
{
    public bool isHeld;     // 是否被武器拿着
    public bool isScored;   // 是否已经计分
    public bool aboveBasket; // 是否在篮子上方
    public float fallLimit = -10f; // 掉落死亡高度
    Vector3 spawnPos;

    Coroutine snapRoutine;
    Rigidbody rb;
    Collider[] cols;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        cols = GetComponentsInChildren<Collider>();
    }
    void Start()
    {
        spawnPos = transform.position;
    }

    void Update()
    {
        if (transform.position.y < spawnPos.y + fallLimit)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position = spawnPos;
        }
    }
    public void PickUp()
    {
        isHeld = true;
        aboveBasket = false;
        transform.SetParent(null, true);   // 脱离稻田，避免被稻田缩放影响
        rb.useGravity = false;          // 拿着时不受重力影响
    }

    public void Drop(Vector3 velocity)
    {
        isHeld = false;
        rb.useGravity = true;          // 放下时受重力影响
        if (isScored)
        {
            StartCoroutine(DestroySelf());
        }
    }

    IEnumerator DestroySelf()
    {
        yield return new WaitForSeconds(0.5f);
        Destroy(gameObject);
    }
    public void SnapTo(Transform target, float duration = 0.25f)
    {
        if (snapRoutine != null) StopCoroutine(snapRoutine);
        snapRoutine = StartCoroutine(SnapRoutine(target, duration));
    }

    IEnumerator SnapRoutine(Transform target, float duration)
    {
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        float t = 0f;

        while (t < 1f)
        {
            t += Time.deltaTime / duration;
            float k = Mathf.SmoothStep(0f, 1f, t);
            transform.position = Vector3.Lerp(startPos, target.position, k);
            transform.rotation = Quaternion.Slerp(startRot, target.rotation, k);
            yield return null;
        }

        transform.SetParent(target, true);
        transform.position = target.position;
        snapRoutine = null;
    }
}
