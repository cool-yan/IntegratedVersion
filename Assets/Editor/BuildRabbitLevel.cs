using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

// Tools -> Build Rabbit Level : desert terrain, realistic cactus and rabbits,
// .22 LR rifle, sky and particle effects.
public static class BuildRabbitLevel
{
    const float HX = 40f, HZ = 32f;                 // terrain is 80 x 64 m
    const float WALL_INSET = 3f;                    // invisible walls 3 m inside the edge
    static readonly Vector2 LakeR = new Vector2(12.4f, 7.2f);
    static readonly Vector2 Start2 = new Vector2(-31f, -23f);
    static Material particleMat;

    [MenuItem("Tools/Build Rabbit Level")]
    static void Build()
    {
        if (Camera.main != null)
        {
            Camera.main.transform.SetParent(null);
            // the camera carries the rifle, so a rebuild would otherwise stack a new
            // one on top of the old every time
            for (int i = Camera.main.transform.childCount - 1; i >= 0; i--)
            {
                var c = Camera.main.transform.GetChild(i);
                if (c.name == "Rifle_22LR" || c.name == "ScopeOverlay")
                    Object.DestroyImmediate(c.gameObject);
            }
        }
        foreach (var n in new[] { "RabbitLevel", "RabbitTerrain", "RabbitLevelManager" })
        { var o = GameObject.Find(n); if (o != null) Object.DestroyImmediate(o); }
        if (!AssetDatabase.IsValidFolder("Assets/Terrain")) AssetDatabase.CreateFolder("Assets", "Terrain");
        if (!AssetDatabase.IsValidFolder("Assets/Materials")) AssetDatabase.CreateFolder("Assets", "Materials");

        // ---- sun, sky and haze (the sky also fills the area outside the map) ----
        var sunGo = GameObject.Find("Directional Light");
        if (sunGo == null) { sunGo = new GameObject("Directional Light"); sunGo.AddComponent<Light>().type = LightType.Directional; }
        sunGo.transform.rotation = Quaternion.Euler(34, -40, 0);
        var sun = sunGo.GetComponent<Light>();
        sun.color = new Color(1f, 0.88f, 0.71f); sun.intensity = 1.65f; sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.92f; sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.35f;
        SetupSky(sun);

        particleMat = MakeParticleMaterial();
        var terrain = MakeTerrain();
        var root = new GameObject("RabbitLevel");
        Undo.RegisterCreatedObjectUndo(root, "Build Rabbit Level");

        MakeGroundAndFarDunes(root);

        Material rockA = Mat("RockA", new Color(0.55f, 0.49f, 0.43f)), rockB = Mat("RockB", new Color(0.42f, 0.37f, 0.33f));
        Material bushA = Mat("BushA", new Color(0.44f, 0.47f, 0.30f)), bushB = Mat("BushB", new Color(0.36f, 0.40f, 0.25f));
        Material woodM = Mat("DeadWood", new Color(0.40f, 0.34f, 0.28f));
        Material moundM = Mat("Mound", new Color(0.50f, 0.36f, 0.22f)), holeM = Mat("Hole", new Color(0.04f, 0.03f, 0.02f));
        Material cactusA = Mat("CactusA", new Color(0.27f, 0.45f, 0.27f)), flowerM = Mat("Flower", new Color(0.95f, 0.75f, 0.15f));
        RabbitMats rm = new RabbitMats
        {
            fur = Mat("Fur", new Color(0.50f, 0.42f, 0.33f)), dark = Mat("FurDark", new Color(0.30f, 0.25f, 0.20f)),
            belly = Mat("FurBelly", new Color(0.82f, 0.77f, 0.68f)), nape = Mat("FurNape", new Color(0.62f, 0.45f, 0.30f)),
            eye = Mat("Eye", new Color(0.03f, 0.02f, 0.02f)), nose = Mat("Nose", new Color(0.80f, 0.55f, 0.55f)), white = Mat("White", new Color(0.95f, 0.93f, 0.88f))
        };

        // ---- warrens: rabbit spawner + dust puffs ----
        Vector2[] warrens = { new Vector2(-4, 18), new Vector2(28, 9.6f), new Vector2(-23.5f, -8), new Vector2(11, -20) };
        var wr = new System.Random(11);
        for (int i = 0; i < warrens.Length; i++)
        {
            Vector3 w = OnGround(terrain, warrens[i].x, warrens[i].y);
            var wg = new GameObject("Warren_" + (i + 1)); wg.transform.SetParent(root.transform); wg.transform.position = w;
            Q(PrimitiveType.Sphere, wg.transform, "Mound", w + Vector3.down * 0.1f, new Vector3(2.8f, 0.9f, 2.6f), moundM, new Vector3(0, i * 40, 0), false);
            for (int k = 0; k < 2; k++)
            {
                float ang = (k == 0 ? 20f : -35f) + i * 25f;
                Vector3 off = Quaternion.Euler(0, ang, 0) * new Vector3(0, 0.34f, 1.0f);
                Q(PrimitiveType.Cylinder, wg.transform, "Hole", w + off, new Vector3(0.7f, 0.02f, 0.7f), holeM, new Vector3(20, ang, 0), false);
            }
            for (int k = 0; k < 5; k++)    // pebbles around the warren
            {
                float a = (float)(wr.NextDouble() * 360), d = 1.6f + (float)wr.NextDouble() * 1.2f, s = 0.08f + (float)wr.NextDouble() * 0.12f;
                Vector3 p = w + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, d);
                Q(PrimitiveType.Sphere, wg.transform, "Pebble", OnGround(terrain, p.x, p.z) + Vector3.up * s * 0.3f, new Vector3(s * 1.4f, s, s * 1.2f), rockA, Vector3.zero, false);
            }
            var template = Rabbit(wg, w, rm);
            template.SetActive(false);
            var sp = wg.AddComponent<RabbitSpawner>();
            sp.template = template; sp.maxAlive = 3; sp.respawnDelay = 6f;

            // particle effect: dust puffs rising from the warren
            MakePS(wg, "Fx_WarrenDust", w + new Vector3(0, 0.6f, 0.9f), true, 2f, 2.5f, 0.3f, 0.8f, 0.6f, 1.2f,
                new Color(0.85f, 0.70f, 0.50f, 0.5f), new Color(0.75f, 0.60f, 0.40f, 0.4f), -0.02f, 60, ParticleSystemShapeType.Cone, Vector3.one, 0.3f, 25f, null);
        }

        // particle effect: sand drifting over the whole desert
        MakePS(root, "Fx_SandDust", new Vector3(0, 3.5f, 0), false, 30f, 10f, 0f, 0f, 2f, 4f,
            new Color(0.90f, 0.78f, 0.55f, 0.18f), new Color(0.85f, 0.70f, 0.50f, 0.12f), 0f, 350, ParticleSystemShapeType.Box, new Vector3(76, 7, 60), 1f, 25f, new Vector3(2f, 0.2f, 0.5f));
        // effects used by the game
        var hitFx = MakePS(root, "Fx_Hit", new Vector3(0, 1, 0), false, 0f, 0.5f, 2f, 5f, 0.12f, 0.25f,
            new Color(0.85f, 0.70f, 0.50f, 1f), new Color(0.65f, 0.50f, 0.35f, 1f), 1f, 200, ParticleSystemShapeType.Sphere, Vector3.one, 0.15f, 25f, null);
        var catchFx = MakePS(root, "Fx_Catch", new Vector3(0, 1, 0), true, 0f, 1.2f, 1.5f, 3f, 0.12f, 0.2f,
            new Color(1f, 0.85f, 0.30f, 1f), new Color(1f, 1f, 0.60f, 1f), -0.1f, 200, ParticleSystemShapeType.Cone, Vector3.one, 0.3f, 20f, null);
        var impactFx = MakePS(root, "Fx_Impact", new Vector3(0, 1, 0), false, 0f, 0.7f, 1f, 2.5f, 0.2f, 0.45f,
            new Color(0.88f, 0.74f, 0.52f, 0.8f), new Color(0.78f, 0.64f, 0.44f, 0.7f), 0.1f, 200, ParticleSystemShapeType.Cone, Vector3.one, 0.05f, 35f, null);

        // ---- realistic plants, trees and rocks ----
        var cactusMesh = MakeColumnMesh();
        var pr = new System.Random(5);
        for (int i = 0, made = 0; made < 4 && i < 500; i++)      // tall saguaro-style cacti
        {
            float x = (float)(pr.NextDouble() * 64 - 32), z = (float)(pr.NextDouble() * 48 - 24);
            if (Free(x, z)) { Saguaro(root, OnGround(terrain, x, z), cactusMesh, cactusA, pr); made++; }
        }
        for (int i = 0, made = 0; made < 8 && i < 500; i++)      // small barrel cacti
        {
            float x = (float)(pr.NextDouble() * 64 - 32), z = (float)(pr.NextDouble() * 48 - 24);
            if (Free(x, z)) { Barrel(root, OnGround(terrain, x, z), cactusMesh, cactusA, flowerM, pr); made++; }
        }
        for (int i = 0, made = 0; made < 26 && i < 600; i++)
        {
            float x = (float)(pr.NextDouble() * 64 - 32), z = (float)(pr.NextDouble() * 48 - 24);
            if (Free(x, z)) { Shrub(root, OnGround(terrain, x, z), bushA, bushB, pr); made++; }
        }
        for (int i = 0, made = 0; made < 4 && i < 500; i++)
        {
            float x = (float)(pr.NextDouble() * 56 - 28), z = (float)(pr.NextDouble() * 44 - 22);
            if (Free(x, z)) { DeadTree(root, OnGround(terrain, x, z), woodM); made++; }
        }
        var rockMeshes = new[] { MakeRockMesh(1), MakeRockMesh(2), MakeRockMesh(3), MakeRockMesh(4) };
        for (int i = 0, made = 0; made < 26 && i < 900; i++)
        {
            float x = (float)(pr.NextDouble() * 68 - 34), z = (float)(pr.NextDouble() * 52 - 26);
            if (Free(x, z)) { RockCluster(root, OnGround(terrain, x, z), rockA, rockB, pr, rockMeshes); made++; }
        }

        // invisible walls inside the high dune border
        float wx = HX - WALL_INSET, wz = HZ - WALL_INSET;
        Wall(root, "Wall_N", new Vector3(0, 8, wz + 0.5f), new Vector3(2 * HX + 2, 20, 1));
        Wall(root, "Wall_S", new Vector3(0, 8, -wz - 0.5f), new Vector3(2 * HX + 2, 20, 1));
        Wall(root, "Wall_E", new Vector3(wx + 0.5f, 8, 0), new Vector3(1, 20, 2 * HZ + 2));
        Wall(root, "Wall_W", new Vector3(-wx - 0.5f, 8, 0), new Vector3(1, 20, 2 * HZ + 2));

        // ---- player + camera ----
        Vector3 sp0 = OnGround(terrain, Start2.x, Start2.y);
        var player = new GameObject("Player");
        player.transform.SetParent(root.transform);
        player.transform.position = sp0 + Vector3.up * 0.3f;
        Vector2 toC = -Start2;
        player.transform.rotation = Quaternion.Euler(0, Mathf.Atan2(toC.x, toC.y) * Mathf.Rad2Deg, 0);
        player.tag = "Player";
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);
        var fp = player.AddComponent<FirstPersonPlayer>();
        Camera cam = Camera.main;
        if (cam == null)
        {
            var cg = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cg.tag = "MainCamera"; cam = cg.GetComponent<Camera>();
        }
        cam.transform.SetParent(player.transform);
        cam.transform.localPosition = new Vector3(0, 1.6f, 0);
        cam.transform.localRotation = Quaternion.identity;
        cam.farClipPlane = 800f; cam.nearClipPlane = 0.05f; cam.fieldOfView = 60f;
        fp.cam = cam.transform;
        BuildBody(player,
            Mat("Skin", new Color(0.68f, 0.51f, 0.40f), 0.16f),
            Mat("Shirt", new Color(0.34f, 0.37f, 0.28f), 0.06f),
            Mat("Trousers", new Color(0.29f, 0.27f, 0.22f), 0.05f),
            Mat("Boots", new Color(0.15f, 0.12f, 0.09f), 0.20f),
            Mat("Collar", new Color(0.42f, 0.45f, 0.33f), 0.05f),
            Mat("Belt", new Color(0.18f, 0.14f, 0.10f), 0.25f));

        // ---- game logic + rifle ----
        var mg = new GameObject("RabbitLevelManager");
        var mgr = mg.AddComponent<RabbitLevelManager>();
        mgr.player = player.transform; mgr.hitFx = hitFx; mgr.catchFx = catchFx;
        mgr.rifle = BuildRifle(cam, mgr, impactFx);

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;
        Debug.Log("Rabbit level built. Ctrl+S to save, then Play. Left click = fire, R = reload, right mouse = scope, E = pick up.");
    }

    static bool Free(float x, float z)
    {
        float d = (x / LakeR.x) * (x / LakeR.x) + (z / LakeR.y) * (z / LakeR.y);
        if (d < 1.3f) return false;
        if (Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z)) < 7f) return false;
        return Vector2.Distance(new Vector2(x, z), Start2) > 6f;
    }

    // ---------- sky, ground outside the map, far dunes ----------
    static void SetupSky(Light sun)
    {
        string p = "Assets/Materials/Rabbit_Sky.mat";
        var sky = AssetDatabase.LoadAssetAtPath<Material>(p);
        if (sky == null)
        {
            var sh = Shader.Find("Skybox/Procedural");
            if (sh != null) { sky = new Material(sh); AssetDatabase.CreateAsset(sky, p); }
        }
        if (sky != null)
        {
            sky.SetColor("_SkyTint", new Color(0.50f, 0.62f, 0.85f));
            sky.SetColor("_GroundColor", new Color(0.87f, 0.77f, 0.62f));
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetFloat("_Exposure", 1.15f);
            sky.SetFloat("_SunSize", 0.05f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }
        RenderSettings.sun = sun;
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.84f, 0.74f, 0.60f);
        RenderSettings.fogDensity = 0.0026f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.52f, 0.60f, 0.76f);
        RenderSettings.ambientEquatorColor = new Color(0.62f, 0.56f, 0.46f);
        RenderSettings.ambientGroundColor = new Color(0.34f, 0.28f, 0.22f);
        DynamicGI.UpdateEnvironment();
    }

    static void MakeGroundAndFarDunes(GameObject root)
    {
        // a huge sand plane under and around the terrain, so there is never an empty edge
        Material groundM = Mat("Ground", new Color(0.88f, 0.73f, 0.48f));
        groundM.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Terrain/Sand.png");
        groundM.mainTextureScale = new Vector2(200, 200);
        EditorUtility.SetDirty(groundM);
        var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Ground";
        plane.transform.SetParent(root.transform);
        plane.transform.position = new Vector3(0, -0.5f, 0);
        plane.transform.localScale = new Vector3(200, 1, 200);
        plane.GetComponent<Renderer>().sharedMaterial = groundM;
        Object.DestroyImmediate(plane.GetComponent<Collider>());

        // a ring of far-away dunes on the horizon
        Material a = Mat("FarDuneA", new Color(0.82f, 0.67f, 0.46f)), b = Mat("FarDuneB", new Color(0.70f, 0.55f, 0.38f));
        var r = new System.Random(21);
        for (int i = 0; i < 34; i++)
        {
            float ang = (i * 360f / 34f + (float)r.NextDouble() * 8f) * Mathf.Deg2Rad;
            float dist = 170f + (float)r.NextDouble() * 140f;
            float sx = 90f + (float)r.NextDouble() * 80f, sy = 12f + (float)r.NextDouble() * 24f, sz = 60f + (float)r.NextDouble() * 60f;
            var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            g.name = "FarDune";
            g.transform.SetParent(root.transform);
            g.transform.position = new Vector3(Mathf.Cos(ang) * dist, -0.5f + sy * 0.12f, Mathf.Sin(ang) * dist);
            g.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 180f, 0);
            g.transform.localScale = new Vector3(sx, sy, sz);
            g.GetComponent<Renderer>().sharedMaterial = (i % 3 == 0) ? b : a;
            Object.DestroyImmediate(g.GetComponent<Collider>());
        }
    }

    // ---------- terrain ----------
    static Terrain MakeTerrain()
    {
        const string tdPath = "Assets/Terrain/RabbitTerrain.asset";
        AssetDatabase.DeleteAsset(tdPath);
        var td = new TerrainData();
        AssetDatabase.CreateAsset(td, tdPath);
        var sand = MakeLayer("Sand", new Color(0.88f, 0.73f, 0.48f), new Color(0.80f, 0.63f, 0.38f), 1, true, false);
        var dark = MakeLayer("SandDark", new Color(0.74f, 0.52f, 0.30f), new Color(0.62f, 0.42f, 0.24f), 2, true, false);
        var clay = MakeLayer("DryLake", new Color(0.90f, 0.84f, 0.72f), new Color(0.78f, 0.70f, 0.58f), 3, false, true);
        td.terrainLayers = new[] { sand, dark, clay };
        // layers first: assigning terrainLayers on a fresh TerrainData resets the
        // heightmap back to its 33 x 33 default, so the resolution goes in afterwards

        const int res = 513;
        const float maxH = 8f;
        td.heightmapResolution = res;
        td.size = new Vector3(2 * HX, maxH, 2 * HZ);
        var h = new float[res, res];
        for (int i = 0; i < res; i++)
            for (int j = 0; j < res; j++)
            {
                float x = -HX + j * (2 * HX / (res - 1)), z = -HZ + i * (2 * HZ / (res - 1));
                float v = 0.05f + 0.06f * Mathf.PerlinNoise(x * 0.05f + 5f, z * 0.05f + 9f);
                float n = Mathf.PerlinNoise(x * 0.045f + z * 0.02f + 20f, z * 0.07f - x * 0.02f + 40f);
                float ridge = 1f - Mathf.Abs(2f * n - 1f); ridge *= ridge;
                v += 0.20f * ridge;                                   // wind-blown dune ridges
                v += 0.50f * Bump(x, z, -20.7f, 14.4f, 11.7f, 5.1f, -12f);
                v += 0.45f * Bump(x, z, 23.5f, -14.4f, 11.7f, 4.8f, 8f);
                v += 0.25f * Bump(x, z, -8f, -18f, 7f, 3.5f, 20f);
                v += 0.22f * Bump(x, z, 12f, 20f, 8f, 3.5f, -15f);
                v += 0.004f * Mathf.Sin(x * 3f + z);                  // small sand ripples
                float d = (x / LakeR.x) * (x / LakeR.x) + (z / LakeR.y) * (z / LakeR.y);
                v = Mathf.Lerp(v, 0.03f, 1f - Smooth(0.7f, 1.1f, d)); // flat dry lake
                // high dunes all around the border: nobody sees past the edge of the map
                float e = Mathf.Min(HX - Mathf.Abs(x), HZ - Mathf.Abs(z));
                float rise = 1f - Smooth(1f, 10f, e);
                v += 0.60f * rise * (0.75f + 0.5f * Mathf.PerlinNoise(x * 0.12f + 3f, z * 0.12f + 8f));
                h[i, j] = Mathf.Clamp01(v);
            }
        td.SetHeights(0, 0, h);

        const int ar = 256;
        td.alphamapResolution = ar;
        var a = new float[ar, ar, 3];
        float cell = 2 * HX / (res - 1);
        for (int i = 0; i < ar; i++)
            for (int j = 0; j < ar; j++)
            {
                float x = -HX + j * (2 * HX / (ar - 1)), z = -HZ + i * (2 * HZ / (ar - 1));
                float d = (x / LakeR.x) * (x / LakeR.x) + (z / LakeR.y) * (z / LakeR.y);
                float m = 1f - Smooth(0.8f, 1.05f, d);
                int hi = Mathf.Clamp(Mathf.RoundToInt(i * (res - 1f) / (ar - 1f)), 1, res - 2);
                int hj = Mathf.Clamp(Mathf.RoundToInt(j * (res - 1f) / (ar - 1f)), 1, res - 2);
                float dx = (h[hi, hj + 1] - h[hi, hj - 1]) * maxH, dz = (h[hi + 1, hj] - h[hi - 1, hj]) * maxH;
                float slope = Mathf.Sqrt(dx * dx + dz * dz) / (2f * cell);
                float s = Smooth(0.15f, 0.55f, slope);
                a[i, j, 0] = (1f - m) * (1f - s);
                a[i, j, 1] = (1f - m) * s;
                a[i, j, 2] = m;
            }
        td.SetAlphamaps(0, 0, a);

        // dry grass tufts
        var grassTex = MakeGrassTexture();
        td.detailPrototypes = new[] { new DetailPrototype
        {
            prototypeTexture = grassTex, renderMode = DetailRenderMode.GrassBillboard,
            minWidth = 0.6f, maxWidth = 1.2f, minHeight = 0.4f, maxHeight = 0.9f,
            healthyColor = new Color(0.78f, 0.68f, 0.40f), dryColor = new Color(0.62f, 0.50f, 0.30f), noiseSpread = 3f
        } };
        td.SetDetailResolution(256, 16);
        var det = new int[256, 256];
        var gr = new System.Random(9);
        for (int i = 0; i < 256; i++)
            for (int j = 0; j < 256; j++)
            {
                float x = -HX + j * (2 * HX / 255f), z = -HZ + i * (2 * HZ / 255f);
                float d = (x / LakeR.x) * (x / LakeR.x) + (z / LakeR.y) * (z / LakeR.y);
                float cl = Mathf.PerlinNoise(x * 0.15f + 7f, z * 0.15f + 3f);
                if (d > 1.2f && cl > 0.60f && gr.NextDouble() < 0.45) det[i, j] = gr.Next(1, 4);
            }
        td.SetDetailLayer(0, 0, 0, det);

        // TerrainData holds its heights in native memory: without marking it dirty the
        // new resolution and heights never reach the asset on disk, and the scene then
        // loads the flat 33 x 33 default instead of the real dunes.
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();

        var go = Terrain.CreateTerrainGameObject(td);
        go.name = "RabbitTerrain";
        go.transform.position = new Vector3(-HX, 0, -HZ);
        var t = go.GetComponent<Terrain>();
        t.heightmapPixelError = 5f; t.detailObjectDistance = 70f; t.detailObjectDensity = 0.9f;
        EditorUtility.SetDirty(td);
        AssetDatabase.SaveAssets();
        if (td.heightmapResolution != res)
            Debug.LogError("Terrain did not save its heightmap: resolution is " + td.heightmapResolution + " instead of " + res);
        return t;
    }

    static TerrainLayer MakeLayer(string name, Color a, Color b, int seed, bool ripples, bool cracks)
    {
        const int S = 128;
        var px = new Color32[S * S];
        var r = new System.Random(seed);
        // random points for the crack pattern (cells of the dry lake)
        const int C = 6; float cs = S / (float)C;
        var pts = new Vector2[C, C];
        for (int i = 0; i < C; i++) for (int j = 0; j < C; j++) pts[i, j] = new Vector2((j + 0.15f + 0.7f * (float)r.NextDouble()) * cs, (i + 0.15f + 0.7f * (float)r.NextDouble()) * cs);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float n = 0.45f * Mathf.PerlinNoise(x * 0.07f + seed * 10, y * 0.07f)
                        + 0.25f * Mathf.PerlinNoise(x * 0.25f, y * 0.25f + seed * 5) + 0.3f * (float)r.NextDouble();
                if (ripples) n += 0.2f * (0.5f + 0.5f * Mathf.Sin(x * 0.5f + y * 0.25f));
                Color c = Color.Lerp(a, b, Mathf.Clamp01(n));
                if (cracks)
                {
                    float d1 = 1e9f, d2 = 1e9f;
                    int cx = (int)(x / cs), cy = (int)(y / cs);
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int ix = cx + ox, iy = cy + oy;
                            int wx = ((ix % C) + C) % C, wy = ((iy % C) + C) % C;
                            Vector2 p = pts[wy, wx] + new Vector2((ix - wx) * cs, (iy - wy) * cs);
                            float d = Vector2.Distance(new Vector2(x, y), p);
                            if (d < d1) { d2 = d1; d1 = d; } else if (d < d2) d2 = d;
                        }
                    float edge = d2 - d1;
                    float wob = Mathf.PerlinNoise(x * 0.09f + 31f, y * 0.09f + 17f) * 1.6f;
                    if (edge < 2.0f + wob) c = Color.Lerp(new Color(0.46f, 0.38f, 0.28f), c, Mathf.Pow(Mathf.Clamp01(edge / (2.0f + wob)), 0.7f));
                }
                px[y * S + x] = c;
            }
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true);
        tex.SetPixels32(px); tex.Apply();
        string path = "Assets/Terrain/" + name + ".png";
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);

        // a matching normal map, so the sun picks out the ripples and the cracks
        string npath = "Assets/Terrain/" + name + "_N.png";
        var nrm = NormalFrom(px, S, ripples ? 2.6f : 1.7f);
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), npath), nrm.EncodeToPNG());
        Object.DestroyImmediate(nrm);
        AssetDatabase.ImportAsset(npath);
        var nimp = (TextureImporter)AssetImporter.GetAtPath(npath);
        nimp.textureType = TextureImporterType.NormalMap;
        nimp.maxTextureSize = 512;
        nimp.SaveAndReimport();

        string lp = "Assets/Terrain/" + name + ".terrainlayer";
        AssetDatabase.DeleteAsset(lp);
        float tile = name == "DryLake" ? 14f : (name == "SandDark" ? 7f : 10f);
        var layer = new TerrainLayer
        {
            diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path),
            normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(npath),
            normalScale = 0.8f,
            tileSize = new Vector2(tile, tile)
        };
        AssetDatabase.CreateAsset(layer, lp);
        return layer;
    }

    // plain height-to-normal conversion (wrapping at the edges so the tile stays seamless)
    static Texture2D NormalFrom(Color32[] px, int S, float strength)
    {
        float L(int x, int y)
        {
            var c = px[((y + S) % S) * S + ((x + S) % S)];
            return (0.299f * c.r + 0.587f * c.g + 0.114f * c.b) / 255f;
        }
        var n = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (L(x - 1, y) - L(x + 1, y)) * strength;
                float dy = (L(x, y - 1) - L(x, y + 1)) * strength;
                var v = new Vector3(dx, dy, 1f).normalized;
                n[y * S + x] = new Color32((byte)(v.x * 127f + 128f), (byte)(v.y * 127f + 128f), (byte)(v.z * 127f + 128f), 255);
            }
        var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
        t.SetPixels32(n); t.Apply();
        return t;
    }

    static Texture2D MakeGrassTexture()
    {
        const int S = 64;
        var px = new Color32[S * S];
        var r = new System.Random(4);
        for (int b = 0; b < 14; b++)
        {
            float bx = 10 + (float)r.NextDouble() * 44, h = 28 + (float)r.NextDouble() * 32, lean = ((float)r.NextDouble() - 0.5f) * 0.6f;
            float shade = 0.6f + (float)r.NextDouble() * 0.4f;
            for (int y = 0; y < h && y < S; y++)
            {
                float t = y / h;
                int x = (int)(bx + lean * y);
                int w = t < 0.8f ? 2 : 1;
                for (int dx = 0; dx < w; dx++)
                {
                    int xx = Mathf.Clamp(x + dx, 0, S - 1);
                    byte g = (byte)(255 * Mathf.Lerp(shade * 0.7f, shade, t));
                    px[y * S + xx] = new Color32(g, g, g, 255);
                }
            }
        }
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        string path = "Assets/Terrain/Grass.png";
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true; imp.wrapMode = TextureWrapMode.Clamp; imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

    static float Bump(float x, float z, float cx, float cz, float rx, float rz, float rotDeg)
    {
        float r = rotDeg * Mathf.Deg2Rad, dx = x - cx, dz = z - cz;
        float u = dx * Mathf.Cos(r) + dz * Mathf.Sin(r), v = -dx * Mathf.Sin(r) + dz * Mathf.Cos(r);
        return Mathf.Exp(-1.5f * ((u / rx) * (u / rx) + (v / rz) * (v / rz)));
    }

    static Vector3 OnGround(Terrain t, float x, float z)
    {
        var p = new Vector3(x, 0, z);
        p.y = t.SampleHeight(p) + t.transform.position.y;
        return p;
    }

    // ---------- particles ----------
    static Material MakeParticleMaterial()
    {
        const int S = 64;
        var px = new Color32[S * S];
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(S / 2f, S / 2f)) / (S / 2f);
                float al = Mathf.Clamp01(1f - d); al *= al;
                px[y * S + x] = new Color32(255, 255, 255, (byte)(al * 255));
            }
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, false);
        tex.SetPixels32(px); tex.Apply();
        string path = "Assets/Terrain/SoftCircle.png";
        File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.alphaIsTransparency = true; imp.mipmapEnabled = false;
        imp.SaveAndReimport();

        string mp = "Assets/Materials/Rabbit_Particle.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m == null)
        {
            Shader s = Shader.Find("Sprites/Default");
            if (s == null) s = Shader.Find("Particles/Standard Unlit");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, mp);
        }
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        EditorUtility.SetDirty(m);
        return m;
    }

    static ParticleSystem MakePS(GameObject parent, string name, Vector3 pos, bool pointUp, float rate, float life,
        float speedMin, float speedMax, float sizeMin, float sizeMax, Color c1, Color c2, float gravity, int max,
        ParticleSystemShapeType shape, Vector3 shapeScale, float radius, float angle, Vector3? wind)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position = pos;
        if (pointUp) go.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true; main.duration = 5f; main.playOnAwake = true; main.prewarm = rate > 0f;
        main.startLifetime = life;
        main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(c1, c2);
        main.gravityModifier = gravity;
        main.maxParticles = max;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var em = ps.emission; em.rateOverTime = rate;

        var sh = ps.shape;
        sh.enabled = true; sh.shapeType = shape; sh.radius = radius; sh.angle = angle;
        if (shape == ParticleSystemShapeType.Box) sh.scale = shapeScale;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        var sz = ps.sizeOverLifetime;
        sz.enabled = true;
        sz.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.2f));

        if (wind.HasValue)
        {
            var vel = ps.velocityOverLifetime;
            vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
            vel.x = wind.Value.x; vel.y = wind.Value.y; vel.z = wind.Value.z;
        }

        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = particleMat;
        rend.renderMode = ParticleSystemRenderMode.Billboard;
        ps.Play();
        return ps;
    }

    // ---------- shared helpers ----------
    static GameObject Q(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 scale, Material m, Vector3 euler, bool keepCollider)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        g.transform.rotation = Quaternion.Euler(euler);
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        if (!keepCollider) { var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c); }
        return g;
    }

    // part with LOCAL position/rotation (moves with its parent)
    static GameObject L(PrimitiveType type, Transform parent, string name, Vector3 lp, Vector3 scale, Material m, Vector3 euler)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp;
        g.transform.localRotation = Quaternion.Euler(euler);
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = m;
        var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
        return g;
    }

    // ---------- realistic cactus (ribbed mesh) ----------
    // A column with vertical ribs and a rounded top. Height 1, radius 0.5, origin at the bottom.
    static Mesh MakeColumnMesh()
    {
        const string path = "Assets/Terrain/CactusColumn.asset";
        AssetDatabase.DeleteAsset(path);
        int seg = 36, rings = 28, ribs = 9;
        var verts = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
        for (int r = 0; r <= rings; r++)
        {
            float t = r / (float)rings, rad, y;
            if (t < 0.88f) { rad = 1f; y = t; }
            else { float k = (t - 0.88f) / 0.12f * Mathf.PI * 0.5f; rad = Mathf.Cos(k); y = 0.88f + 0.12f * Mathf.Sin(k); }
            for (int c = 0; c <= seg; c++)
            {
                float th = c / (float)seg * Mathf.PI * 2f;
                float m = 1f + 0.10f * Mathf.Cos(ribs * th);
                verts.Add(new Vector3(rad * 0.5f * m * Mathf.Cos(th), y, rad * 0.5f * m * Mathf.Sin(th)));
                uvs.Add(new Vector2(c / (float)seg, t));
            }
        }
        for (int r = 0; r < rings; r++)
            for (int c = 0; c < seg; c++)
            {
                int a = r * (seg + 1) + c, b = a + 1, c2 = a + (seg + 1), d = c2 + 1;
                tris.Add(a); tris.Add(c2); tris.Add(b);
                tris.Add(b); tris.Add(c2); tris.Add(d);
            }
        var mesh = new Mesh { name = "CactusColumn" };
        mesh.SetVertices(verts); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, path);
        return mesh;
    }

    static GameObject Part(Transform parent, string name, Mesh mesh, Material m, Vector3 lp, Vector3 scale, Vector3 euler)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = lp; g.transform.localRotation = Quaternion.Euler(euler); g.transform.localScale = scale;
        g.AddComponent<MeshFilter>().sharedMesh = mesh;
        g.AddComponent<MeshRenderer>().sharedMaterial = m;
        return g;
    }

    static void Saguaro(GameObject root, Vector3 pos, Mesh mesh, Material m, System.Random r)
    {
        var c = new GameObject("Cactus_Saguaro");
        c.transform.SetParent(root.transform);
        c.transform.position = pos;
        c.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
        float h = 3.2f + (float)r.NextDouble() * 1.6f, w = 0.62f + (float)r.NextDouble() * 0.15f;
        Part(c.transform, "Trunk", mesh, m, Vector3.zero, new Vector3(w, h, w), Vector3.zero);
        for (int side = -1; side <= 1; side += 2)
        {
            if (r.NextDouble() < 0.2) continue;
            float ay = h * (0.35f + (float)r.NextDouble() * 0.25f), len = 0.7f + (float)r.NextDouble() * 0.4f, up = 1.0f + (float)r.NextDouble() * 1.2f, aw = w * 0.62f;
            // horizontal arm, an elbow ball, then the arm going up
            Part(c.transform, "Arm_Out", mesh, m, new Vector3(side * w * 0.3f, ay, 0), new Vector3(aw, len, aw), new Vector3(0, 0, -90 * side));
            Part(c.transform, "Elbow", MakeBall(), m, new Vector3(side * (w * 0.3f + len), ay, 0), new Vector3(aw, aw, aw), Vector3.zero);
            Part(c.transform, "Arm_Up", mesh, m, new Vector3(side * (w * 0.3f + len), ay, 0), new Vector3(aw, up, aw), Vector3.zero);
        }
        var cap = c.AddComponent<CapsuleCollider>();
        cap.height = h; cap.radius = w * 0.55f; cap.center = new Vector3(0, h * 0.5f, 0);
    }

    static Mesh ballMesh;
    static Mesh MakeBall()
    {
        if (ballMesh == null)
        {
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ballMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(tmp);
        }
        return ballMesh;
    }

    static void Barrel(GameObject root, Vector3 pos, Mesh mesh, Material m, Material flower, System.Random r)
    {
        var c = new GameObject("Cactus_Barrel");
        c.transform.SetParent(root.transform);
        c.transform.position = pos;
        c.transform.rotation = Quaternion.Euler(0, (float)r.NextDouble() * 360f, 0);
        float s = 0.7f + (float)r.NextDouble() * 0.5f;
        Part(c.transform, "Body", mesh, m, new Vector3(0, -0.05f, 0), new Vector3(s * 1.4f, s * 0.75f, s * 1.4f), Vector3.zero);
        if (r.NextDouble() < 0.6)
            Part(c.transform, "Flower", MakeBall(), flower, new Vector3(0, s * 0.68f, 0), new Vector3(0.16f, 0.1f, 0.16f), Vector3.zero);
        var cap = c.AddComponent<SphereCollider>();
        cap.radius = s * 0.6f; cap.center = new Vector3(0, s * 0.3f, 0);
    }

    // dry desert shrub = a cluster of lumpy blobs
    static void Shrub(GameObject root, Vector3 pos, Material a, Material b, System.Random r)
    {
        var s = new GameObject("Shrub");
        s.transform.SetParent(root.transform);
        s.transform.position = pos;
        int n = 4 + r.Next(3);
        float size = 0.7f + (float)r.NextDouble() * 0.7f;
        for (int i = 0; i < n; i++)
        {
            float ang = (float)(r.NextDouble() * Mathf.PI * 2), d = (float)r.NextDouble() * 0.4f * size, k = size * (0.45f + (float)r.NextDouble() * 0.35f);
            L(PrimitiveType.Sphere, s.transform, "Blob", new Vector3(Mathf.Cos(ang) * d, k * 0.45f, Mathf.Sin(ang) * d), new Vector3(k, k * 0.75f, k), (i % 2 == 0) ? a : b, new Vector3(0, (float)r.NextDouble() * 90f, 0));
        }
        var cap = s.AddComponent<SphereCollider>();
        cap.radius = size * 0.6f; cap.center = new Vector3(0, size * 0.3f, 0);
    }

    static void RockCluster(GameObject root, Vector3 pos, Material a, Material b, System.Random r, Mesh[] meshes)
    {
        var g = new GameObject("Rocks");
        g.transform.SetParent(root.transform);
        g.transform.position = pos;
        int n = 2 + r.Next(3);
        float big = 0.5f + (float)r.NextDouble() * 1.0f;
        for (int i = 0; i < n; i++)
        {
            float s = big * (i == 0 ? 1f : 0.3f + (float)r.NextDouble() * 0.4f);
            Vector3 off = i == 0 ? Vector3.zero : new Vector3(((float)r.NextDouble() - 0.5f) * big * 2, 0, ((float)r.NextDouble() - 0.5f) * big * 2);
            var rock = new GameObject("Rock");
            rock.transform.SetParent(g.transform, false);
            rock.transform.localPosition = off + Vector3.down * s * 0.18f;
            rock.transform.localRotation = Quaternion.Euler((float)r.NextDouble() * 30f - 15f, (float)r.NextDouble() * 360f, (float)r.NextDouble() * 20f - 10f);
            rock.transform.localScale = new Vector3(s * (1.1f + (float)r.NextDouble() * 0.5f), s * (0.62f + (float)r.NextDouble() * 0.3f), s);
            if (meshes != null && meshes.Length > 0)
            {
                rock.AddComponent<MeshFilter>().sharedMesh = meshes[r.Next(meshes.Length)];
                rock.AddComponent<MeshRenderer>().sharedMaterial = (i % 2 == 0) ? a : b;
            }
            else
            {
                var p = L(PrimitiveType.Sphere, g.transform, "Rock", off, new Vector3(s, s * 0.7f, s), (i % 2 == 0) ? a : b, Vector3.zero);
                rock = p;
            }
            if (i == 0) rock.AddComponent<SphereCollider>().radius = 0.5f;
        }
    }

    // A boulder: a sphere pushed around by noise, flattened underneath so it sits in the sand.
    static Mesh MakeRockMesh(int seed)
    {
        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var src = tmp.GetComponent<MeshFilter>().sharedMesh;
        var verts = src.vertices;
        for (int i = 0; i < verts.Length; i++)
        {
            var n = verts[i].normalized;
            float f = 0.74f + 0.52f * Mathf.PerlinNoise(n.x * 2.1f + seed * 7.3f, n.y * 2.1f + n.z * 1.9f + seed);
            f += 0.10f * Mathf.PerlinNoise(n.x * 5.5f + seed, n.y * 5.5f + seed * 2f);
            var p = n * f;
            p.y *= 0.62f;
            if (p.y < -0.28f) p.y = -0.28f;         // a flat base
            verts[i] = p;
        }
        var mesh = new Mesh { name = "Rock" + seed };
        mesh.vertices = verts;
        mesh.triangles = src.triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        Object.DestroyImmediate(tmp);

        string path = "Assets/Models/Rock_" + seed + ".asset";
        AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    static void DeadTree(GameObject root, Vector3 pos, Material m)
    {
        var t = new GameObject("DeadTree");
        t.transform.SetParent(root.transform);
        t.transform.position = pos;
        L(PrimitiveType.Cylinder, t.transform, "Trunk", new Vector3(0, 1.6f, 0), new Vector3(0.3f, 1.6f, 0.3f), m, Vector3.zero);
        L(PrimitiveType.Cylinder, t.transform, "Branch_1", new Vector3(0.5f, 2.6f, 0), new Vector3(0.12f, 0.8f, 0.12f), m, new Vector3(0, 0, -45));
        L(PrimitiveType.Cylinder, t.transform, "Branch_2", new Vector3(-0.45f, 2.2f, 0.1f), new Vector3(0.1f, 0.7f, 0.1f), m, new Vector3(10, 0, 50));
        L(PrimitiveType.Cylinder, t.transform, "Branch_3", new Vector3(0.2f, 3.0f, -0.2f), new Vector3(0.07f, 0.5f, 0.07f), m, new Vector3(-30, 0, -20));
        var cap = t.AddComponent<CapsuleCollider>();
        cap.height = 3.4f; cap.radius = 0.4f; cap.center = new Vector3(0, 1.7f, 0);
    }

    static void Wall(GameObject root, string name, Vector3 pos, Vector3 size)
    {
        var w = new GameObject(name);
        w.transform.SetParent(root.transform);
        w.transform.position = pos;
        w.AddComponent<BoxCollider>().size = size;
    }

    // ---------- realistic European rabbit ----------
    struct RabbitMats { public Material fur, dark, belly, nape, eye, nose, white; }

    static GameObject Rabbit(GameObject parent, Vector3 pos, RabbitMats m)
    {
        var r = new GameObject("RabbitTemplate");
        r.transform.SetParent(parent.transform);
        r.transform.position = pos;
        var v = new GameObject("Visual");
        v.transform.SetParent(r.transform, false);
        v.transform.localScale = Vector3.one * 1.25f;
        var t = v.transform;

        // ---- body: rump, haunch, chest, belly, neck ----
        L(PrimitiveType.Sphere, t, "Back",   new Vector3(0, 0.190f, -0.02f),  new Vector3(0.255f, 0.235f, 0.40f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Haunch", new Vector3(0, 0.205f, -0.135f), new Vector3(0.285f, 0.265f, 0.30f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Chest",  new Vector3(0, 0.165f, 0.135f),  new Vector3(0.205f, 0.205f, 0.23f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Belly",  new Vector3(0, 0.098f, 0.02f),   new Vector3(0.190f, 0.120f, 0.33f), m.belly, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Neck",   new Vector3(0, 0.228f, 0.205f),  new Vector3(0.165f, 0.150f, 0.160f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Nape",   new Vector3(0, 0.268f, 0.145f),  new Vector3(0.135f, 0.105f, 0.150f), m.nape, Vector3.zero);

        // ---- head ----
        L(PrimitiveType.Sphere, t, "Head",   new Vector3(0, 0.297f, 0.278f),  new Vector3(0.152f, 0.146f, 0.196f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "CheekL", new Vector3(-0.058f, 0.272f, 0.296f), new Vector3(0.078f, 0.076f, 0.092f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "CheekR", new Vector3(0.058f, 0.272f, 0.296f),  new Vector3(0.078f, 0.076f, 0.092f), m.fur, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Muzzle", new Vector3(0, 0.262f, 0.362f),  new Vector3(0.086f, 0.074f, 0.098f), m.belly, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Nose",   new Vector3(0, 0.272f, 0.412f),  new Vector3(0.030f, 0.024f, 0.024f), m.nose, Vector3.zero);
        L(PrimitiveType.Sphere, t, "Lip",    new Vector3(0, 0.246f, 0.392f),  new Vector3(0.042f, 0.012f, 0.026f), m.dark, Vector3.zero);

        // eyes, with the catch light that makes them read as eyes
        for (int s = -1; s <= 1; s += 2)
        {
            L(PrimitiveType.Sphere, t, "Eye",   new Vector3(s * 0.076f, 0.311f, 0.303f), new Vector3(0.034f, 0.038f, 0.032f), m.eye, Vector3.zero);
            L(PrimitiveType.Sphere, t, "Glint", new Vector3(s * 0.084f, 0.320f, 0.320f), new Vector3(0.011f, 0.011f, 0.009f), m.white, Vector3.zero);
        }

        // ---- ears: long, leaning back, dark edges and a pale canal ----
        for (int s = -1; s <= 1; s += 2)
        {
            L(PrimitiveType.Sphere, t, "Ear",      new Vector3(s * 0.052f, 0.440f, 0.210f), new Vector3(0.052f, 0.220f, 0.028f), m.fur, new Vector3(-16, 0, s * 11));
            L(PrimitiveType.Sphere, t, "EarInner", new Vector3(s * 0.046f, 0.443f, 0.222f), new Vector3(0.032f, 0.170f, 0.014f), m.nose, new Vector3(-16, 0, s * 11));
            L(PrimitiveType.Sphere, t, "EarBase",  new Vector3(s * 0.045f, 0.352f, 0.230f), new Vector3(0.052f, 0.055f, 0.045f), m.fur, Vector3.zero);
        }

        // whiskers
        for (int s = -1; s <= 1; s += 2)
            for (int i = 0; i < 3; i++)
                L(PrimitiveType.Cylinder, t, "Whisker", new Vector3(s * 0.085f, 0.268f - i * 0.012f, 0.380f),
                  new Vector3(0.0035f, 0.045f, 0.0035f), m.white, new Vector3(0, 0, s * (78 + i * 7)));

        // ---- legs ----
        // back: big thighs, long feet flat on the ground
        for (int s = -1; s <= 1; s += 2)
        {
            L(PrimitiveType.Sphere, t, "Thigh", new Vector3(s * 0.122f, 0.150f, -0.110f), new Vector3(0.095f, 0.150f, 0.210f), m.fur, Vector3.zero);
            L(PrimitiveType.Sphere, t, "Shin",  new Vector3(s * 0.128f, 0.070f, -0.055f), new Vector3(0.062f, 0.090f, 0.090f), m.fur, Vector3.zero);
            L(PrimitiveType.Sphere, t, "Foot",  new Vector3(s * 0.120f, 0.026f, 0.000f),  new Vector3(0.068f, 0.048f, 0.215f), m.belly, Vector3.zero);
            for (int k = -1; k <= 1; k++)       // toes
                L(PrimitiveType.Sphere, t, "Toe", new Vector3(s * 0.120f + k * 0.020f, 0.024f, 0.104f), new Vector3(0.020f, 0.020f, 0.030f), m.belly, Vector3.zero);
            // front: straight little arms with paws
            L(PrimitiveType.Sphere, t, "Arm",   new Vector3(s * 0.070f, 0.100f, 0.190f), new Vector3(0.052f, 0.120f, 0.060f), m.fur, Vector3.zero);
            L(PrimitiveType.Sphere, t, "Paw",   new Vector3(s * 0.067f, 0.030f, 0.198f), new Vector3(0.056f, 0.045f, 0.080f), m.belly, Vector3.zero);
            L(PrimitiveType.Sphere, t, "PawToe", new Vector3(s * 0.067f, 0.026f, 0.232f), new Vector3(0.050f, 0.028f, 0.030f), m.belly, Vector3.zero);
        }

        // ---- the white scut ----
        L(PrimitiveType.Sphere, t, "Tail",    new Vector3(0, 0.240f, -0.300f), new Vector3(0.090f, 0.090f, 0.075f), m.white, Vector3.zero);
        L(PrimitiveType.Sphere, t, "TailTop", new Vector3(0, 0.268f, -0.288f), new Vector3(0.070f, 0.042f, 0.055f), m.dark, Vector3.zero);

        var col = r.AddComponent<SphereCollider>();
        col.radius = 0.36f; col.center = new Vector3(0, 0.24f, 0.02f);
        var ai = r.AddComponent<RabbitAI>();
        ai.visual = v.transform;
        return r;
    }

    // ---------- .22 LR rifle (first person) ----------
    static Rifle22 BuildRifle(Camera cam, RabbitLevelManager mgr, ParticleSystem impactFx)
    {
        Material steel = Mat("RifleSteel", new Color(0.13f, 0.13f, 0.15f)), wood = Mat("RifleWood", new Color(0.38f, 0.22f, 0.11f));
        Material skin = Mat("Skin", new Color(0.68f, 0.51f, 0.40f), 0.16f);
        Material sleeve = Mat("Sleeve", new Color(0.28f, 0.32f, 0.22f), 0.05f);
        Material cuff = Mat("GloveCuff", new Color(0.19f, 0.22f, 0.15f), 0.05f);

        var rifle = new GameObject("Rifle_22LR");
        rifle.transform.SetParent(cam.transform, false);
        rifle.transform.localPosition = new Vector3(0.115f, -0.085f, 0.455f);
        rifle.transform.localRotation = Quaternion.Euler(0f, -8f, 0f);
        rifle.transform.localScale = Vector3.one * 0.50f;

        // everything you can see lives under Visual, so the whole thing can be put away
        // when the eye is at the scope without stopping the rifle itself
        var visual = new GameObject("Visual");
        visual.transform.SetParent(rifle.transform, false);
        var t = visual.transform;

        L(PrimitiveType.Cylinder, t, "Barrel",   new Vector3(0, 0.02f, 0.37f),  new Vector3(0.018f, 0.28f, 0.018f), steel, new Vector3(90, 0, 0));
        L(PrimitiveType.Cylinder, t, "Muzzle",   new Vector3(0, 0.02f, 0.655f), new Vector3(0.024f, 0.012f, 0.024f), steel, new Vector3(90, 0, 0));
        L(PrimitiveType.Cube,     t, "Receiver", new Vector3(0, 0.0f, 0.0f),    new Vector3(0.045f, 0.06f, 0.20f), steel, Vector3.zero);
        L(PrimitiveType.Cube,     t, "ForeEnd",  new Vector3(0, -0.02f, 0.20f), new Vector3(0.04f, 0.045f, 0.28f), wood, Vector3.zero);
        // no butt stock on the view model: it would sit between the eye and the trigger
        // hand and hide it. A short wooden wrist behind the action is all you can see.
        L(PrimitiveType.Cube,     t, "Wrist",    new Vector3(0, -0.030f, -0.135f), new Vector3(0.042f, 0.055f, 0.075f), wood, new Vector3(-4, 0, 0));
        L(PrimitiveType.Capsule,  t, "Grip",     new Vector3(0, -0.085f, -0.11f), new Vector3(0.035f, 0.075f, 0.035f), wood, new Vector3(-15, 0, 0));
        L(PrimitiveType.Cube,     t, "Magazine", new Vector3(0, -0.065f, 0.04f), new Vector3(0.03f, 0.08f, 0.05f), steel, Vector3.zero);
        L(PrimitiveType.Cylinder, t, "ScopeTube", new Vector3(0, 0.07f, 0.03f), new Vector3(0.022f, 0.11f, 0.022f), steel, new Vector3(90, 0, 0));
        L(PrimitiveType.Cylinder, t, "ScopeFront", new Vector3(0, 0.07f, 0.145f), new Vector3(0.03f, 0.02f, 0.03f), steel, new Vector3(90, 0, 0));
        L(PrimitiveType.Cylinder, t, "ScopeRear", new Vector3(0, 0.07f, -0.085f), new Vector3(0.028f, 0.02f, 0.028f), steel, new Vector3(90, 0, 0));
        L(PrimitiveType.Cube,     t, "MountA",   new Vector3(0, 0.04f, 0.0f),   new Vector3(0.015f, 0.025f, 0.015f), steel, Vector3.zero);
        L(PrimitiveType.Cube,     t, "MountB",   new Vector3(0, 0.04f, 0.07f),  new Vector3(0.015f, 0.025f, 0.015f), steel, Vector3.zero);
        L(PrimitiveType.Sphere,   t, "BoltKnob", new Vector3(0.04f, 0.015f, -0.05f), new Vector3(0.022f, 0.022f, 0.022f), steel, Vector3.zero);

        BuildHands(t, cam.transform, skin, sleeve, cuff);

        var muzzle = new GameObject("MuzzlePoint");
        muzzle.transform.SetParent(t, false);
        muzzle.transform.localPosition = new Vector3(0, 0.02f, 0.67f);
        var flash = MakePS(muzzle, "Fx_Muzzle", muzzle.transform.position, false, 0f, 0.08f, 0.5f, 2f, 0.12f, 0.22f,
            new Color(1f, 0.90f, 0.55f, 1f), new Color(1f, 0.70f, 0.30f, 1f), 0f, 60, ParticleSystemShapeType.Cone, Vector3.one, 0.01f, 15f, null);
        flash.transform.localRotation = Quaternion.identity;
        var lg = new GameObject("MuzzleLight");
        lg.transform.SetParent(muzzle.transform, false);
        var ml = lg.AddComponent<Light>();
        ml.type = LightType.Point; ml.range = 6f; ml.intensity = 3f; ml.color = new Color(1f, 0.8f, 0.5f); ml.enabled = false;

        var rf = rifle.AddComponent<Rifle22>();
        rf.cam = cam; rf.manager = mgr; rf.muzzleFx = flash; rf.impactFx = impactFx; rf.muzzleLight = ml;
        rf.weaponModel = visual;
        rf.player = cam.GetComponentInParent<FirstPersonPlayer>();
        rf.scope = ScopeOverlay.Create(cam.transform, 50);
        return rf;
    }

    // Two bare hands on the rifle, at something close to life size. Each one is built from
    // smooth stretched spheres instead of boxes so the fingers can curl around the wood,
    // and the forearms are placed in camera space: authored in the rifle's own space they
    // came out of the middle of the screen like a tree trunk instead of a pair of arms.
    static void BuildHands(Transform rifle, Transform cam, Material skin, Material sleeve, Material cuff)
    {
        var hands = new GameObject("Hands");
        hands.transform.SetParent(rifle, false);
        var h = hands.transform;
        System.Func<Vector3, Vector3> C = p => rifle.InverseTransformPoint(cam.TransformPoint(p));

        // ---- right hand: palm along the right side of the grip, fingers round its front ----
        Bone(h, "R_Palm", new Vector3(0.024f, -0.128f, -0.148f), new Vector3(0.056f, -0.050f, -0.070f), 0.040f, skin);
        Bone(h, "R_Heel", new Vector3(0.036f, -0.126f, -0.142f), new Vector3(0.050f, -0.092f, -0.110f), 0.043f, skin);
        float[] fy = { -0.044f, -0.074f, -0.102f, -0.128f };
        float[] fr = { 0.0195f, 0.0205f, 0.0195f, 0.0165f };
        for (int i = 0; i < 4; i++)
        {
            Vector3 knuckle = new Vector3(0.026f, fy[i], -0.096f);        // at the front-right corner
            Vector3 middle = new Vector3(0.000f, fy[i], -0.066f);         // round the front face
            Vector3 tip = new Vector3(-0.034f, fy[i] - 0.004f, -0.090f);  // curled onto the left side
            Bone(h, "R_Knuckle" + i, knuckle, knuckle + new Vector3(0.0015f, 0, 0), fr[i] * 1.08f, skin);
            Bone(h, "R_Finger" + i + "a", knuckle, middle, fr[i], skin);
            Bone(h, "R_Finger" + i + "b", middle, tip, fr[i] * 0.84f, skin);
        }
        Bone(h, "R_ThumbA", new Vector3(0.034f, -0.056f, -0.130f), new Vector3(0.004f, -0.036f, -0.082f), 0.021f, skin);
        Bone(h, "R_ThumbB", new Vector3(0.004f, -0.036f, -0.082f), new Vector3(-0.016f, -0.027f, -0.058f), 0.018f, skin);
        Bone(h, "R_Wrist", new Vector3(0.052f, -0.138f, -0.156f), C(new Vector3(0.162f, -0.188f, 0.358f)), 0.031f, skin);
        Bone(h, "R_Cuff", C(new Vector3(0.158f, -0.184f, 0.362f)), C(new Vector3(0.200f, -0.240f, 0.312f)), 0.046f, cuff);
        Bone(h, "R_Sleeve", C(new Vector3(0.206f, -0.248f, 0.306f)), C(new Vector3(0.560f, -0.720f, 0.090f)), 0.052f, sleeve);

        // ---- left hand: under the fore-end, fingers over the top of the wood ----
        Bone(h, "L_Palm", new Vector3(-0.060f, -0.044f, 0.246f), new Vector3(-0.048f, 0.000f, 0.146f), 0.040f, skin);
        Bone(h, "L_Heel", new Vector3(-0.062f, -0.046f, 0.238f), new Vector3(-0.058f, -0.028f, 0.194f), 0.042f, skin);
        float[] lz = { 0.148f, 0.184f, 0.220f, 0.256f };
        float[] lr = { 0.0195f, 0.0205f, 0.0195f, 0.0165f };
        for (int i = 0; i < 4; i++)
        {
            Vector3 knuckle = new Vector3(-0.046f, 0.014f, lz[i]);
            Vector3 middle = new Vector3(-0.004f, 0.024f, lz[i] + 0.004f);
            Vector3 tip = new Vector3(0.026f, -0.008f, lz[i] + 0.008f);
            Bone(h, "L_Knuckle" + i, knuckle, knuckle + new Vector3(0.0015f, 0, 0), lr[i] * 1.08f, skin);
            Bone(h, "L_Finger" + i + "a", knuckle, middle, lr[i], skin);
            Bone(h, "L_Finger" + i + "b", middle, tip, lr[i] * 0.84f, skin);
        }
        Bone(h, "L_ThumbA", new Vector3(-0.052f, -0.030f, 0.268f), new Vector3(-0.026f, 0.002f, 0.306f), 0.020f, skin);
        Bone(h, "L_ThumbB", new Vector3(-0.026f, 0.002f, 0.306f), new Vector3(0.000f, -0.004f, 0.322f), 0.017f, skin);
        Bone(h, "L_Wrist", new Vector3(-0.064f, -0.064f, 0.146f), C(new Vector3(0.022f, -0.192f, 0.452f)), 0.031f, skin);
        Bone(h, "L_Cuff", C(new Vector3(0.016f, -0.188f, 0.456f)), C(new Vector3(-0.030f, -0.246f, 0.412f)), 0.045f, cuff);
        Bone(h, "L_Sleeve", C(new Vector3(-0.038f, -0.256f, 0.404f)), C(new Vector3(-0.540f, -0.760f, 0.130f)), 0.050f, sleeve);
    }

    // A smooth organic limb: a sphere stretched between two points, which reads as flesh
    // where a stretched cube reads as a box. The sphere's own soft normals do the rest.
    static GameObject Bone(Transform parent, string name, Vector3 a, Vector3 b, float r, Material m)
    {
        var dir = b - a;
        var g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = (a + b) * 0.5f;
        if (dir.sqrMagnitude > 1e-7f)
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, dir.normalized);
        g.transform.localScale = new Vector3(r * 2f, r * 2f, dir.magnitude + r * 1.5f);
        g.GetComponent<Renderer>().sharedMaterial = m;
        var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
        return g;
    }

    // ---------- the rest of the character, for when the player looks down ----------
    static void BuildBody(GameObject player, Material skin, Material shirt, Material trouser, Material boot, Material collar, Material belt)
    {
        var body = new GameObject("Body");
        body.transform.SetParent(player.transform, false);
        var t = body.transform;

        var torso = L(PrimitiveType.Capsule, t, "Torso", new Vector3(0, 1.12f, 0.01f), new Vector3(0.32f, 0.24f, 0.21f), shirt, Vector3.zero);
        // a collar and a belt break the body up when the player looks down at it
        L(PrimitiveType.Cylinder, t, "Collar", new Vector3(0, 1.345f, 0.01f), new Vector3(0.17f, 0.012f, 0.155f), collar, Vector3.zero);
        L(PrimitiveType.Cube, t, "Belt", new Vector3(0, 0.885f, 0), new Vector3(0.305f, 0.055f, 0.215f), belt, Vector3.zero);
        L(PrimitiveType.Capsule, t, "Hips", new Vector3(0, 0.86f, 0), new Vector3(0.30f, 0.12f, 0.21f), trouser, Vector3.zero);
        // shoulders and arms, hanging at the sides
        for (int s = -1; s <= 1; s += 2)
        {
            string sn = s < 0 ? "L" : "R";
            Vector3 shoulder = new Vector3(0.185f * s, 1.30f, 0.01f);
            Vector3 elbow = new Vector3(0.220f * s, 1.04f, 0.05f);
            Vector3 wrist = new Vector3(0.200f * s, 0.80f, 0.15f);
            Limb(t, "Arm_" + sn + "_Upper", shoulder, elbow, 0.056f, shirt);
            Limb(t, "Arm_" + sn + "_Fore", elbow, wrist, 0.045f, skin);
            Bone(t, "Hand_" + sn, wrist, new Vector3(0.196f * s, 0.74f, 0.19f), 0.046f, skin);
        }

        // legs pivot at the hip so they can swing
        Transform legL = Leg(t, "LegL", 0.10f, trouser, boot);
        Transform legR = Leg(t, "LegR", -0.10f, trouser, boot);

        var fb = player.AddComponent<FirstPersonBody>();
        fb.torso = torso.transform;
        fb.legL = legL;
        fb.legR = legR;
        fb.kneeL = legL.Find("Knee");
        fb.kneeR = legR.Find("Knee");
    }

    static Transform Leg(Transform parent, string name, float x, Material trouser, Material boot)
    {
        var hip = new GameObject(name);
        hip.transform.SetParent(parent, false);
        hip.transform.localPosition = new Vector3(x, 0.82f, 0);
        Limb(hip.transform, name + "_Thigh", Vector3.zero, new Vector3(0, -0.38f, 0.01f), 0.085f, trouser);

        var knee = new GameObject("Knee");
        knee.transform.SetParent(hip.transform, false);
        knee.transform.localPosition = new Vector3(0, -0.38f, 0.01f);
        Limb(knee.transform, name + "_Shin", Vector3.zero, new Vector3(0, -0.36f, 0), 0.065f, trouser);
        L(PrimitiveType.Cube, knee.transform, name + "_Boot", new Vector3(0, -0.40f, 0.06f), new Vector3(0.135f, 0.11f, 0.28f), boot, Vector3.zero);
        return hip.transform;
    }

    // a limb between two points, as a capsule-ish cylinder
    static void Limb(Transform parent, string name, Vector3 a, Vector3 b, float r, Material m)
    {
        var dir = b - a;
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = (a + b) * 0.5f;
        g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
        g.transform.localScale = new Vector3(r * 2f, dir.magnitude * 0.5f, r * 2f);
        g.GetComponent<Renderer>().sharedMaterial = m;
        var c = g.GetComponent<Collider>(); if (c != null) Object.DestroyImmediate(c);
    }

    static Material Mat(string name, Color c, float smooth = 0.15f)
    {
        string path = "Assets/Materials/Rabbit_" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            Shader s = GraphicsSettings.currentRenderPipeline != null
                ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            m = new Material(s);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        EditorUtility.SetDirty(m);
        return m;
    }
}
