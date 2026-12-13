using System.Collections.Generic;
using UnityEngine;

// The rabbit's bound.
//
// The rabbit is built from spheres welded together, so its legs are part of the body
// and cannot move on their own - which is why it used to skate about with rigid legs
// and only the body bobbing, looking broken. This finds the leg parts by name, hangs
// each one under a pivot at its joint, and swings those pivots in a real bound: hind
// legs together, front legs reaching, the spine pitching up on take-off and down on
// landing. At a walk the pairs alternate instead.
[DisallowMultipleComponent]
public class RabbitGait : MonoBehaviour
{
    public Transform visual;

    Transform hipL, hipR, shL, shR;
    Vector3 restPos = Vector3.zero;
    Vector3 restScale = Vector3.one;
    bool built;
    float phase, blend;

    void Awake() { Build(); }

    void Build()
    {
        if (built) return;
        var v = visual != null ? visual : transform.Find("Visual");
        if (v == null) return;
        visual = v;
        restPos = visual.localPosition;
        restScale = visual.localScale;

        var thigh = Find(v, "Thigh");
        var shin = Find(v, "Shin");
        var foot = Find(v, "Foot");
        var toe = Find(v, "Toe");
        var arm = Find(v, "Arm");
        var paw = Find(v, "Paw");
        var pawToe = Find(v, "PawToe");
        if (thigh.Count < 2 || arm.Count < 2) return;

        hipL = MakePivot(v, "Hip_L", new Vector3(thigh[0].localPosition.x, 0.168f, -0.098f),
                         new[] { thigh[0], At(shin, 0), At(foot, 0), At(toe, 0), At(toe, 1), At(toe, 2) });
        hipR = MakePivot(v, "Hip_R", new Vector3(thigh[1].localPosition.x, 0.168f, -0.098f),
                         new[] { thigh[1], At(shin, 1), At(foot, 1), At(toe, 3), At(toe, 4), At(toe, 5) });
        shL = MakePivot(v, "Shoulder_L", new Vector3(arm[0].localPosition.x, 0.148f, 0.188f),
                        new[] { arm[0], At(paw, 0), At(pawToe, 0) });
        shR = MakePivot(v, "Shoulder_R", new Vector3(arm[1].localPosition.x, 0.148f, 0.188f),
                        new[] { arm[1], At(paw, 1), At(pawToe, 1) });
        built = true;
    }

    static Transform At(List<Transform> list, int i) { return i < list.Count ? list[i] : null; }

    static List<Transform> Find(Transform parent, string name)
    {
        var list = new List<Transform>();
        for (int i = 0; i < parent.childCount; i++)
            if (parent.GetChild(i).name == name) list.Add(parent.GetChild(i));
        return list;
    }

    static Transform MakePivot(Transform parent, string name, Vector3 at, Transform[] parts)
    {
        var p = new GameObject(name).transform;
        p.SetParent(parent, false);
        p.localPosition = at;
        foreach (var t in parts) if (t != null) t.SetParent(p, true);   // keep the pose
        return p;
    }

    // speed: metres per second now. maxSpeed: what counts as flat out (the flee speed).
    public void Tick(float speed, float maxSpeed, float dt)
    {
        if (!built) Build();
        if (!built) return;

        float t01 = Mathf.Clamp01(speed / Mathf.Max(0.01f, maxSpeed));
        float target = speed > 0.15f ? Mathf.Lerp(0.35f, 1f, t01) : 0f;
        blend = Mathf.MoveTowards(blend, target, dt * 5f);

        if (blend > 0.002f)
        {
            // a running rabbit bounds about twice a second, a walking one steps slower
            float rate = Mathf.Lerp(2.2f, 2.9f, t01);
            phase = Mathf.Repeat(phase + dt * rate, 1f);
        }
        else
        {
            phase = Mathf.MoveTowards(phase, Mathf.Round(phase * 2f) * 0.5f, dt * 1.5f);
        }

        float a = phase * Mathf.PI * 2f;
        // slow: the legs alternate, one side half a cycle behind the other.
        // fast: both hind legs drive together, the way a rabbit actually bounds.
        float split = (1f - t01) * Mathf.PI;

        float hindA = 32f * Mathf.Cos(a) * blend;
        float hindB = 32f * Mathf.Cos(a + split) * blend;
        float frontA = 27f * Mathf.Cos(a + Mathf.PI * 0.62f) * blend;
        float frontB = 27f * Mathf.Cos(a + split + Mathf.PI * 0.62f) * blend;

        hipL.localRotation = Quaternion.Euler(hindA, 0f, 0f);
        hipR.localRotation = Quaternion.Euler(hindB, 0f, 0f);
        shL.localRotation = Quaternion.Euler(frontA, 0f, 0f);
        shR.localRotation = Quaternion.Euler(frontB, 0f, 0f);

        // the body leaves the ground on the push, and there is a moment with all four
        // feet under it before the next push
        float air = Mathf.Max(0f, Mathf.Sin(a));
        float lift = air * Mathf.Lerp(0.035f, 0.115f, t01) * blend;
        visual.localPosition = restPos + Vector3.up * lift;

        // nose up off the ground, flattening and dipping as it comes down
        float pitch = Mathf.Cos(a) * Mathf.Lerp(3f, 8f, t01) * blend;
        visual.localRotation = Quaternion.Euler(-pitch, 0f, 0f);

        // a little give in the body as the feet take the weight
        float squash = Mathf.Cos(a) * 0.06f * blend;
        visual.localScale = new Vector3(restScale.x * (1f + squash * 0.5f),
                                        restScale.y * (1f - squash),
                                        restScale.z * (1f + squash * 0.5f));
    }

    // Stop dead, flat on the ground, without fighting the death pose.
    public void Freeze()
    {
        blend = 0f;
        if (!built) return;
        if (visual != null)
        {
            visual.localPosition = restPos;
            visual.localRotation = Quaternion.identity;
            visual.localScale = restScale;
        }
        hipL.localRotation = Quaternion.identity;
        hipR.localRotation = Quaternion.identity;
        shL.localRotation = Quaternion.identity;
        shR.localRotation = Quaternion.identity;
    }
}
