using UnityEngine;

// The part of the character you can see when you look down: legs that walk under the
// player and a body that lifts and settles with the stride, so the player is a person
// standing in the desert rather than a floating camera.
public class FirstPersonBody : MonoBehaviour
{
    public Transform torso, legL, legR, kneeL, kneeR;
    public float stride = 30f;          // degrees the legs swing
    public float kneeBend = 34f;
    public float bobHeight = 0.035f;

    CharacterController cc;
    float phase, bob, torsoY;
    bool haveY;

    void Awake()
    {
        cc = GetComponent<CharacterController>();
        if (torso != null) { torsoY = torso.localPosition.y; haveY = true; }
    }

    void LateUpdate()
    {
        Vector3 v = cc != null ? cc.velocity : Vector3.zero;
        float speed = new Vector2(v.x, v.z).magnitude;
        bool moving = cc != null && cc.isGrounded && speed > 0.2f;
        float k = moving ? Mathf.Clamp(speed / 4f, 0.3f, 1.1f) : 0f;

        if (moving)
        {
            phase += Time.deltaTime * (4.2f + speed * 0.85f);
        }
        else
        {
            // settle to a neutral stance instead of freezing mid-stride
            float target = Mathf.Round(phase / Mathf.PI) * Mathf.PI;
            phase = Mathf.MoveTowards(phase, target, Time.deltaTime * 7f);
        }

        float sw = Mathf.Sin(phase) * stride * k;
        if (legL != null) legL.localRotation = Quaternion.Euler(sw, 0, 0);
        if (legR != null) legR.localRotation = Quaternion.Euler(-sw, 0, 0);
        // a knee only folds backwards, and only on the leg swinging through
        if (kneeL != null) kneeL.localRotation = Quaternion.Euler(Mathf.Max(0f, -Mathf.Sin(phase)) * kneeBend * k, 0, 0);
        if (kneeR != null) kneeR.localRotation = Quaternion.Euler(Mathf.Max(0f, Mathf.Sin(phase)) * kneeBend * k, 0, 0);

        float target2 = moving ? Mathf.Abs(Mathf.Sin(phase)) * bobHeight * k : 0f;
        bob = Mathf.Lerp(bob, target2, Time.deltaTime * 10f);
        if (torso != null)
        {
            if (!haveY) { torsoY = torso.localPosition.y; haveY = true; }
            var p = torso.localPosition;
            p.y = torsoY + bob;
            torso.localPosition = p;
        }
    }
}
