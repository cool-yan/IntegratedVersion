using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Rebuild Rifle Viewmodel
//
// Rebuilds the .22 in front of the camera: a properly proportioned rifle held by two
// real hands, with forearms that leave the frame at the bottom corners instead of two
// noodles meeting in the middle. Also removes the first-person body (you see the hands
// and the rifle, nothing else) and hangs a bullet tracer on the rifle so each shot
// throws a streak to whatever it hit.
public static class BuildRifleViewmodel
{
    static Transform rifle, vis, camT;
    static Material steel, wood, skin, sleeve, cuff, particle;
    static float scaleComp = 1f;            // camera metres -> rifle local units

    [MenuItem("Tools/Rebuild Rifle Viewmodel")]
    static void Rebuild()
    {
        var cam = Camera.main;
        if (cam == null) { Debug.LogError("Rebuild Rifle Viewmodel: no Main Camera in this scene."); return; }
        camT = cam.transform;
        rifle = camT.Find("Rifle_22LR");
        if (rifle == null) { Debug.LogError("Rebuild Rifle Viewmodel: no Rifle_22LR under the Main Camera."); return; }

        var oldVis = rifle.Find("Visual");
        if (oldVis != null) Object.DestroyImmediate(oldVis.gameObject);
        var oldMuzzle = rifle.Find("MuzzlePoint");
        if (oldMuzzle != null) Object.DestroyImmediate(oldMuzzle.gameObject);

        // the player's visible body goes: this game is framed like a shooter, hands and
        // rifle only
        var player = camT.GetComponentInParent<FirstPersonPlayer>();
        if (player != null)
        {
            var body = player.transform.Find("Body");
            if (body != null) Object.DestroyImmediate(body.gameObject);
            var fpb = player.GetComponent<FirstPersonBody>();
            if (fpb != null) Object.DestroyImmediate(fpb);
        }

        rifle.localPosition = new Vector3(0.180f, -0.175f, 0.500f);
        rifle.localRotation = Quaternion.Euler(3f, -5f, 0f);
        rifle.localScale = Vector3.one * 0.62f;
        scaleComp = 1f / rifle.lossyScale.x;

        steel  = Mat("RifleSteel", new Color(0.13f, 0.13f, 0.15f), 0.65f);
        wood   = Mat("RifleWood",  new Color(0.36f, 0.20f, 0.10f), 0.35f);
        skin   = Mat("Skin",       new Color(0.70f, 0.53f, 0.42f), 0.20f);
        sleeve = Mat("Sleeve",     new Color(0.30f, 0.34f, 0.24f), 0.08f);
        cuff   = Mat("GloveCuff",  new Color(0.20f, 0.23f, 0.16f), 0.08f);
        particle = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Rabbit_Particle.mat");

        vis = new GameObject("Visual").transform;
        vis.SetParent(rifle, false);

        BuildGun();
        BuildHands();

        var muzzle = new GameObject("MuzzlePoint").transform;
        muzzle.SetParent(vis, false);
        muzzle.localPosition = new Vector3(0f, 0.012f, 0.665f);

        var flash = FlashFx(muzzle);
        var lightGo = new GameObject("MuzzleLight");
        lightGo.transform.SetParent(muzzle, false);
        var ml = lightGo.AddComponent<Light>();
        ml.type = LightType.Point; ml.range = 7f; ml.intensity = 3.4f;
        ml.color = new Color(1f, 0.82f, 0.52f); ml.enabled = false;

        var rf = rifle.GetComponent<Rifle22>();
        if (rf != null)
        {
            rf.muzzleFx = flash;
            rf.muzzleLight = ml;
            rf.weaponModel = vis.gameObject;
            rf.tracerFx = Tracer();
        }

        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("Rifle viewmodel rebuilt, bullet tracer added, first-person body removed. Ctrl+S to save.");
    }

    // ---------------------------------------------------------------- materials

    static Material Mat(string name, Color c, float smooth)
    {
        string path = "Assets/Materials/Rabbit_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- the rifle

    static void BuildGun()
    {
        Box("Receiver",   new Vector3(0f, 0f, 0f),           new Vector3(0.055f, 0.075f, 0.26f), steel);
        Box("EjectPort",  new Vector3(0.030f, 0.012f, 0.03f), new Vector3(0.004f, 0.024f, 0.075f), wood);
        CylZ("Barrel",    new Vector3(0f, 0.012f, 0.400f), 0.0105f, 0.53f, steel);
        CylZ("MuzzleRing", new Vector3(0f, 0.012f, 0.668f), 0.0155f, 0.028f, steel);
        Box("ForeEnd",    new Vector3(0f, -0.016f, 0.335f),  new Vector3(0.052f, 0.056f, 0.30f), wood);
        Box("ForeEndTip", new Vector3(0f, -0.014f, 0.487f),  new Vector3(0.048f, 0.050f, 0.012f), steel);
        Box("Wrist",      new Vector3(0f, -0.034f, -0.150f), new Vector3(0.048f, 0.062f, 0.120f), wood, new Vector3(6f, 0f, 0f));
        Box("Grip",       new Vector3(0f, -0.100f, -0.110f), new Vector3(0.045f, 0.125f, 0.055f), wood, new Vector3(-16f, 0f, 0f));
        Box("Guard",      new Vector3(0f, -0.062f, -0.030f), new Vector3(0.018f, 0.010f, 0.075f), steel);
        Box("Trigger",    new Vector3(0f, -0.050f, -0.020f), new Vector3(0.008f, 0.028f, 0.010f), steel);
        Box("Magazine",   new Vector3(0f, -0.078f, 0.030f),  new Vector3(0.032f, 0.070f, 0.052f), steel);

        CylZ("ScopeTube",  new Vector3(0f, 0.086f, 0.040f), 0.023f, 0.24f, steel);
        CylZ("ScopeFront", new Vector3(0f, 0.086f, 0.172f), 0.033f, 0.055f, steel);
        CylZ("ScopeRear",  new Vector3(0f, 0.086f, -0.092f), 0.029f, 0.055f, steel);
        CylZ("ScopeLensF", new Vector3(0f, 0.086f, 0.200f), 0.030f, 0.004f, Glass());
        CylZ("ScopeLensR", new Vector3(0f, 0.086f, -0.119f), 0.026f, 0.004f, Glass());
        Box("MountA", new Vector3(0f, 0.050f, 0.00f), new Vector3(0.020f, 0.030f, 0.022f), steel);
        Box("MountB", new Vector3(0f, 0.050f, 0.09f), new Vector3(0.020f, 0.030f, 0.022f), steel);
        Sphere3("Bolt", new Vector3(0.042f, 0.014f, -0.035f), 0.012f, steel);
        Box("BoltStem", new Vector3(0.024f, 0.014f, -0.035f), new Vector3(0.036f, 0.012f, 0.012f), steel);
    }

    static Material glass;
    static Material Glass()
    {
        if (glass == null)
        {
            glass = Mat("Glass", new Color(0.10f, 0.14f, 0.18f), 0.90f);
            if (glass.HasProperty("_BaseColor")) glass.SetColor("_BaseColor", new Color(0.10f, 0.14f, 0.18f));
        }
        return glass;
    }

    // ---------------------------------------------------------------- the hands

    // Everything here is written in metres around the camera. P is a point on the rifle
    // expressed in rifle-local units; the hands are placed relative to those anchors so
    // they stay on the woodwork whatever the rifle's scale and angle.
    static void BuildHands()
    {
        Vector3 Ax(Vector3 v) => camT.InverseTransformDirection(rifle.TransformDirection(v)).normalized;
        Vector3 Pt(Vector3 local) => camT.InverseTransformPoint(rifle.TransformPoint(local));
        Vector3 R = Ax(Vector3.right), U = Ax(Vector3.up), F = Ax(Vector3.forward);

        // ---- right hand wrapping the pistol grip ----
        Vector3 G = Pt(new Vector3(0f, -0.100f, -0.110f));
        var holderR = Node("Hand_R", G);

        Bone(holderR, "R_Palm", G + F * -0.030f + R * 0.018f, G + F * 0.020f + R * 0.033f, 0.024f, skin);
        Bone(holderR, "R_Heel", G + F * -0.042f + R * 0.022f, G + F * -0.008f + R * 0.035f, 0.026f, skin);

        for (int i = 0; i < 4; i++)
        {
            float y = 0.036f - i * 0.024f;
            Vector3 a = G + F * -0.010f + R * 0.036f + U * y;
            Vector3 b = G + F * 0.020f + R * 0.038f + U * (y - 0.003f);
            Vector3 c = G + F * 0.036f + R * 0.018f + U * (y - 0.008f);
            Vector3 d = G + F * 0.038f + R * -0.004f + U * (y - 0.011f);
            Finger(holderR, "R_Finger" + i, new[] { a, b, c, d }, 0.0086f - i * 0.0005f, skin);
        }
        Vector3 t0 = G + F * -0.040f + R * 0.024f + U * 0.030f;
        Vector3 t1 = G + F * 0.004f + R * 0.035f + U * 0.043f;
        Vector3 t2 = G + F * 0.036f + R * 0.022f + U * 0.039f;
        Finger(holderR, "R_Thumb", new[] { t0, t1, t2 }, 0.0102f, skin);

        // forearm: wrist out of the bottom-right corner of the screen
        Vector3 rWrist = G + F * -0.048f + R * 0.024f + U * -0.026f;
        Vector3 rElbow = rWrist + F * -0.045f + R * 0.090f + U * -0.145f;
        Vector3 rUpper = rElbow + F * -0.015f + R * 0.150f + U * -0.290f;
        Tube(vis, "R_Forearm", new[] { rWrist, (rWrist + rElbow) * 0.5f + F * 0.008f, rElbow }, new[] { 0.028f, 0.032f, 0.036f }, skin);
        Tube(vis, "R_Sleeve", new[] { rElbow + F * 0.010f + R * -0.008f, rUpper }, new[] { 0.040f, 0.052f }, sleeve);
        Tube(vis, "R_Cuff", new[] { rElbow + F * 0.018f, rElbow + F * 0.004f }, new[] { 0.039f, 0.038f }, cuff);

        // ---- left hand cupping the fore-end ----
        Vector3 E = Pt(new Vector3(0f, -0.016f, 0.270f));
        var holderL = Node("Hand_L", E);

        Bone(holderL, "L_Palm", E + U * -0.032f + F * -0.035f, E + U * -0.024f + F * 0.030f, 0.024f, skin);
        Bone(holderL, "L_Heel", E + U * -0.034f + F * -0.045f + R * -0.008f, E + U * -0.030f + F * 0.000f, 0.026f, skin);

        for (int i = 0; i < 4; i++)
        {
            float z = -0.040f + i * 0.026f;
            Vector3 a = E + R * -0.034f + U * -0.026f + F * z;
            Vector3 b = E + R * -0.040f + U * 0.002f + F * (z + 0.003f);
            Vector3 c = E + R * -0.026f + U * 0.022f + F * (z + 0.005f);
            Vector3 d = E + R * 0.004f + U * 0.026f + F * (z + 0.003f);
            Finger(holderL, "L_Finger" + i, new[] { a, b, c, d }, 0.0086f - i * 0.0005f, skin);
        }
        Vector3 l0 = E + R * 0.026f + U * -0.030f + F * 0.026f;
        Vector3 l1 = E + R * 0.040f + U * -0.002f + F * 0.018f;
        Vector3 l2 = E + R * 0.032f + U * 0.018f + F * 0.006f;
        Finger(holderL, "L_Thumb", new[] { l0, l1, l2 }, 0.0102f, skin);

        Vector3 lWrist = E + U * -0.036f + F * -0.045f + R * -0.014f;
        Vector3 lElbow = lWrist + F * -0.030f + R * -0.075f + U * -0.160f;
        Vector3 lUpper = lElbow + F * 0.025f + R * -0.120f + U * -0.270f;
        Tube(vis, "L_Forearm", new[] { lWrist, (lWrist + lElbow) * 0.5f + F * -0.006f, lElbow }, new[] { 0.028f, 0.032f, 0.036f }, skin);
        Tube(vis, "L_Sleeve", new[] { lElbow + F * -0.010f + R * 0.006f, lUpper }, new[] { 0.040f, 0.052f }, sleeve);
        Tube(vis, "L_Cuff", new[] { lElbow + F * -0.018f, lElbow + F * -0.004f }, new[] { 0.039f, 0.038f }, cuff);
    }

    static void Finger(Transform parent, string name, Vector3[] pts, float radius, Material m)
    {
        var r = new[] { radius, radius * 0.95f, radius * 0.85f, radius * 0.72f };
        Tube(parent, name, pts, r, m, 8);
    }

    // ---------------------------------------------------------------- geometry

    static Transform Node(string name, Vector3 camPoint)
    {
        var go = new GameObject(name);
        go.transform.SetParent(vis, false);
        go.transform.localPosition = ToLocal(camPoint);
        return go.transform;
    }

    static Vector3 ToLocal(Vector3 camPoint)
    {
        return rifle.InverseTransformPoint(camT.TransformPoint(camPoint));
    }

    static GameObject Box(string name, Vector3 localPos, Vector3 size, Material m, Vector3 euler = default)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(vis, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(euler);
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // a cylinder lying along the rifle's local Z, centred on localPos
    static GameObject CylZ(string name, Vector3 localPos, float radius, float length, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(vis, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(radius * 2f, length * 0.5f, radius * 2f);
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Sphere3(string name, Vector3 localPos, float radius, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(vis, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = Vector3.one * radius * 2f;
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // A rounded length of flesh between two points, in camera metres.
    static GameObject Bone(Transform parent, string name, Vector3 a, Vector3 b, float radius, Material m)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        // the parent may be a hand holder sitting at the grip, so the point is taken
        // relative to it rather than to the rifle
        var la = parent.InverseTransformPoint(camT.TransformPoint(a));
        var lb = parent.InverseTransformPoint(camT.TransformPoint(b));
        var dir = lb - la;
        go.transform.localPosition = (la + lb) * 0.5f;
        if (dir.sqrMagnitude > 1e-8f)
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, dir.normalized);
        float r = radius * scaleComp;
        go.transform.localScale = new Vector3(r * 2f, r * 2f, dir.magnitude + r * 1.4f);
        go.GetComponent<Renderer>().sharedMaterial = m;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // A tapered tube through any number of camera-space points: arms, fingers.
    static GameObject Tube(Transform parent, string name, Vector3[] camPts, float[] camRadii, Material m, int sides = 12)
    {
        var pts = new Vector3[camPts.Length];
        for (int i = 0; i < camPts.Length; i++)
            pts[i] = parent.InverseTransformPoint(camT.TransformPoint(camPts[i]));
        var radii = new float[camRadii.Length];
        for (int i = 0; i < radii.Length; i++) radii[i] = camRadii[i] * scaleComp;

        // sample a Catmull-Rom through the points so the limb curves instead of kinking
        var path = new List<Vector3>();
        var rad = new List<float>();
        int sub = 6;
        for (int i = 0; i < pts.Length - 1; i++)
        {
            var p0 = pts[Mathf.Max(0, i - 1)];
            var p1 = pts[i];
            var p2 = pts[i + 1];
            var p3 = pts[Mathf.Min(pts.Length - 1, i + 2)];
            for (int k = 0; k < sub; k++)
            {
                float t = k / (float)sub;
                path.Add(CatmullRom(p0, p1, p2, p3, t));
                rad.Add(Mathf.Lerp(radii[Mathf.Min(i, radii.Length - 1)], radii[Mathf.Min(i + 1, radii.Length - 1)], t));
            }
        }
        path.Add(pts[pts.Length - 1]);
        rad.Add(radii[radii.Length - 1]);

        var verts = new List<Vector3>();
        var norms = new List<Vector3>();
        var tris = new List<int>();
        for (int i = 0; i < path.Count; i++)
        {
            Vector3 dir = (i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1]);
            if (dir.sqrMagnitude < 1e-9f) dir = Vector3.forward;
            dir.Normalize();
            Vector3 right = Vector3.Cross(dir, Vector3.up);
            if (right.sqrMagnitude < 1e-4f) right = Vector3.Cross(dir, Vector3.forward);
            right.Normalize();
            Vector3 up = Vector3.Cross(right, dir).normalized;
            for (int s = 0; s <= sides; s++)
            {
                float ang = s / (float)sides * Mathf.PI * 2f;
                var n = right * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                verts.Add(path[i] + n * rad[i]);
                norms.Add(n);
            }
        }
        int ring = sides + 1;
        for (int i = 0; i < path.Count - 1; i++)
            for (int s = 0; s < sides; s++)
            {
                int a = i * ring + s, b = a + 1, c = a + ring, d = c + 1;
                tris.Add(a); tris.Add(c); tris.Add(b);
                tris.Add(b); tris.Add(c); tris.Add(d);
            }
        // round off both ends so no tube is a cut pipe
        int lastRing = (path.Count - 1) * ring;
        Vector3 dirEnd = (path[path.Count - 1] - path[path.Count - 2]).normalized;
        Vector3 dirStart = (path[0] - path[1]).normalized;

        int c0 = verts.Count;
        verts.Add(path[0] + dirStart * rad[0] * 0.5f); norms.Add(dirStart);
        for (int s = 0; s < sides; s++) { tris.Add(c0); tris.Add(1 + s); tris.Add(1 + s + 1); }

        int c1 = verts.Count;
        verts.Add(path[path.Count - 1] + dirEnd * rad[rad.Count - 1] * 0.5f); norms.Add(dirEnd);
        for (int s = 0; s < sides; s++) { tris.Add(c1); tris.Add(lastRing + s + 1); tris.Add(lastRing + s); }

        var mesh = new Mesh { name = name };
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = m;
        return go;
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    // ---------------------------------------------------------------- effects

    static ParticleSystem FlashFx(Transform muzzle)
    {
        var go = new GameObject("Fx_Muzzle");
        go.transform.SetParent(muzzle, false);
        go.transform.localPosition = Vector3.zero;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.playOnAwake = false; main.duration = 1f; main.prewarm = false;
        main.startLifetime = 0.075f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.10f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.92f, 0.62f, 1f), new Color(1f, 0.68f, 0.28f, 1f));
        main.maxParticles = 60;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.enabled = true; sh.shapeType = ParticleSystemShapeType.Cone;
        sh.angle = 16f; sh.radius = 0.008f; sh.rotation = new Vector3(-90f, 0f, 0f);
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.7f, 0.3f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        if (particle != null) rend.sharedMaterial = particle;
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        ps.Play();
        return ps;
    }

    // A streak that runs from the muzzle to whatever the shot hit. It is one particle
    // with the exact speed and life it needs to arrive on the impact frame, stretched
    // along its velocity and drawn additively so it glows over the sand.
    static ParticleSystem Tracer()
    {
        var old = GameObject.Find("Fx_Bullet");
        if (old != null) Object.DestroyImmediate(old);
        var root = GameObject.Find("RabbitLevel");
        var go = new GameObject("Fx_Bullet");
        go.transform.SetParent(root != null ? root.transform : null, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = false; main.playOnAwake = false; main.duration = 1f;
        main.startLifetime = 0.12f; main.startSpeed = 0f; main.startSize = 0.040f;
        main.startColor = Color.white;
        main.maxParticles = 64;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = 0f;
        var em = ps.emission; em.rateOverTime = 0f;
        var sh = ps.shape; sh.enabled = false;
        var col = ps.colorOverLifetime; col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.78f, 0.34f), 1f) },
                  new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.9f, 0.55f), new GradientAlphaKey(0f, 1f) });
        col.color = g;
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = TracerMaterial();
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.lengthScale = 7f;
        rend.velocityScale = 0.012f;
        ps.Play();
        return ps;
    }

    // A thin bright streak texture and an additive particle material to draw it with.
    static Material TracerMaterial()
    {
        const string texPath = "Assets/Materials/TracerStreak.png";
        if (!File.Exists(texPath))
        {
            const int W = 64, H = 16;
            var px = new Color[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = x / (W - 1f), v = (y - (H - 1) * 0.5f) / ((H - 1) * 0.5f);
                    float along = Mathf.Sin(u * Mathf.PI);
                    float across = Mathf.Clamp01(1f - Mathf.Abs(v)); across *= across;
                    float core = Mathf.Clamp01(1f - Mathf.Abs(v) * 2.2f);
                    px[y * W + x] = new Color(1f, 0.86f + 0.14f * core, 0.58f + 0.42f * core,
                                              Mathf.Clamp01(along * across + core * 0.65f));
                }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.SetPixels(px); t.Apply();
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp;
            imp.SaveAndReimport();
        }
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);

        const string matPath = "Assets/Materials/Rabbit_Tracer.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, matPath);
        }
        m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;
        m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);      // transparent
        if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 2f);          // additive
        if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", 1f);
        if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", 1f);
        if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetOverrideTag("RenderType", "Transparent");
        m.renderQueue = 3000;
        EditorUtility.SetDirty(m);
        return m;
    }
}
