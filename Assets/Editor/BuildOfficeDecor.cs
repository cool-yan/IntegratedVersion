using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Tools > Build Office Decor
//
// Dresses the Office scene: a painted view of the reserve standing outside the door,
// grass and trees in front of it, and a pass over the interior so the room reads as a
// place people work in rather than a bare box. Everything it makes hangs off a single
// "OfficeDecor" object, so running it again replaces what it made last time.
public static class BuildOfficeDecor
{
    const string DecorRoot = "OfficeDecor";

    static Material wood, desk, trim, bone, metal, plant, pot, grass, rug, board, lamp, staff;
    static Material fabric, cloth, bulb, backdrop;
    static Mesh softBox;

    [MenuItem("Tools/Build Office Decor")]
    static void Build()
    {
        LoadMaterials();
        softBox = null;

        var old = GameObject.Find(DecorRoot);
        if (old != null) Object.DestroyImmediate(old);
        var oldOutside = GameObject.Find("Outside");
        if (oldOutside != null) Object.DestroyImmediate(oldOutside);

        var root = new GameObject(DecorRoot);

        var outside = Node("Outside", root.transform, Vector3.zero);
        BuildOutside(outside.transform);
        var inside = Node("Interior", root.transform, Vector3.zero);
        BuildInterior(inside.transform);

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("Office decor built. Press Ctrl+S to save the scene.");
    }

    static void LoadMaterials()
    {
        wood   = Mat("Office_Wood");
        desk   = Mat("Office_Desk");
        trim   = Mat("Office_Trim");
        bone   = Mat("Office_Bone");
        metal  = Mat("Office_Glass");
        plant  = Mat("Office_Plant");
        pot    = Mat("Office_Pot");
        grass  = Mat("Office_Grass");
        rug    = Mat("Office_Rug");
        board  = Mat("Office_Board");
        lamp   = Mat("Office_Lamp");
        staff  = Mat("Office_Staff");

        // new for the sofa, the pendant shades and the bulbs
        fabric = Make("Office_Fabric", new Color(0.72f, 0.66f, 0.55f), 0.08f);
        cloth  = Make("Office_Cloth",  new Color(0.55f, 0.25f, 0.17f), 0.06f);
        bulb   = Make("Office_Bulb",   new Color(1.00f, 0.95f, 0.84f), 0.30f, new Color(1.7f, 1.5f, 1.05f));
        Make("Office_Shade", new Color(0.93f, 0.90f, 0.80f), 0.55f);
        PaintWoodFloor();
    }

    static Material Mat(string n)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + n + ".mat");
        if (m == null) Debug.LogWarning("Missing material: " + n);
        return m;
    }

    // Creates the material if the scene does not already have one, so the new pieces
    // do not depend on assets existing beforehand.
    static Material Make(string n, Color c, float smooth = 0.2f, Color? emission = null)
    {
        string path = "Assets/Materials/" + n + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        else if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_EmissionColor"))
        {
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.black);
            }
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // A painted plank floor, so the floorboards have grain and a shadowed joint
    // instead of being sixteen flat brown boxes.
    static void PaintWoodFloor()
    {
        string texPath = "Assets/Materials/Wood_Planks.png";
        if (!File.Exists(texPath))
        {
            const int S = 512;
            var px = new Color32[S * S];
            Color a = new Color(0.76f, 0.56f, 0.35f), b = new Color(0.54f, 0.37f, 0.22f);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = x / (float)S, v = y / (float)S;
                    // the grain is stretched along the board, so the noise is squeezed
                    // across it and drawn out along its length
                    float n = 0.52f * Mathf.PerlinNoise(u * 26f + 11f, v * 1.6f)
                            + 0.28f * Mathf.PerlinNoise(u * 74f + 31f, v * 3.4f + 7f)
                            + 0.20f * Mathf.PerlinNoise(u * 9f + 3f, v * 41f);
                    var c = Color.Lerp(a, b, Mathf.Clamp01(n));
                    c *= Mathf.Lerp(0.93f, 1.05f, Mathf.PerlinNoise(u * 180f + 61f, v * 2.2f));
                    // a dark joint down each edge of the board
                    float edge = Mathf.Min(u, 1f - u);
                    c *= Mathf.Lerp(0.62f, 1f, Mathf.SmoothStep(0f, 0.018f, edge));
                    px[y * S + x] = c;
                }
            var t = new Texture2D(S, S, TextureFormat.RGBA32, true);
            t.SetPixels32(px); t.Apply();
            File.WriteAllBytes(texPath, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(texPath);
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.maxTextureSize = 512;
            imp.SaveAndReimport();
        }

        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        foreach (var n in new[] { "Office_FloorA", "Office_FloorB" })
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/" + n + ".mat");
            if (m == null || tex == null) continue;
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            m.color = Color.white;                          // the texture carries the colour
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            m.mainTextureScale = new Vector2(1f, 8f);      // the grain runs the length of each board
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.32f);
            EditorUtility.SetDirty(m);
        }
        AssetDatabase.SaveAssets();
    }

    // ================= the view out of the door =================

    static void BuildOutside(Transform parent)
    {
        // ---- the painted distance ----
        // Four times wider than it is tall and set well back, so that from anywhere in
        // the room the doorway frames hills and sky rather than the edge of a picture.
        var tex = MenuPainter.DoorView();
        backdrop = UnlitMaterial("Outside_Backdrop", tex);
        if (backdrop != null)
        {
            var plane = Quad(parent, "Backdrop", new Vector3(0f, 21f, -45f), new Vector2(200f, 50f), backdrop);
            var r = plane.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
        }

        // ---- the ground in front of it ----
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.SetParent(parent, false);
        ground.transform.position = new Vector3(0f, 0.0f, -27.5f);
        ground.transform.localScale = new Vector3(30f, 1f, 3.5f);   // 300 x 35, from the door out to the backdrop
        ground.GetComponent<Renderer>().sharedMaterial = grass;

        // ---- a treeline either side, to give the flat plate some depth ----
        var rnd = new System.Random(8801);
        for (int i = 0; i < 26; i++)
        {
            float side = rnd.NextDouble() > 0.5 ? 1f : -1f;
            float x = side * (8f + (float)rnd.NextDouble() * 26f);
            float z = -14f - (float)rnd.NextDouble() * 26f;
            float h = 5f + (float)rnd.NextDouble() * 7f;
            Tree(parent, new Vector3(x, 0f, z), h, 0.6f + (float)rnd.NextDouble() * 0.5f);
        }
        // a couple standing right in the view, so the eye has something near to judge
        Tree(parent, new Vector3(-5.2f, 0f, -17.5f), 8.5f, 1.0f);
        Tree(parent, new Vector3(5.6f, 0f, -21f), 7.0f, 0.9f);

        // ---- a low fence along the path, which also hides the ground's join ----
        for (int i = 0; i < 9; i++)
        {
            float z = -12.5f - i * 3.2f;
            Box(parent, "FencePost_" + i, new Vector3(-4.6f, 0.45f, z), new Vector3(0.16f, 0.9f, 0.16f), wood);
            Box(parent, "FencePostR_" + i, new Vector3(4.6f, 0.45f, z), new Vector3(0.16f, 0.9f, 0.16f), wood);
        }
        Box(parent, "FenceRailL", new Vector3(-4.6f, 0.75f, -25.3f), new Vector3(0.1f, 0.1f, 26f), wood);
        Box(parent, "FenceRailR", new Vector3(4.6f, 0.75f, -25.3f), new Vector3(0.1f, 0.1f, 26f), wood);

        // ---- a path of packed earth from the step to the gate ----
        Box(parent, "Path", new Vector3(0f, 0.02f, -20f), new Vector3(3.4f, 0.04f, 20f), desk);
    }

    static void Tree(Transform parent, Vector3 at, float height, float width)
    {
        Box(parent, "Trunk", at + new Vector3(0f, height * 0.16f, 0f),
            new Vector3(0.34f * width, height * 0.32f, 0.34f * width), trim);
        Cone(parent, "Crown1", at + new Vector3(0f, height * 0.46f, 0f), 1.9f * width, 0f, height * 0.55f, plant);
        Cone(parent, "Crown2", at + new Vector3(0f, height * 0.66f, 0f), 1.45f * width, 0f, height * 0.46f, plant);
        Cone(parent, "Crown3", at + new Vector3(0f, height * 0.84f, 0f), 0.95f * width, 0f, height * 0.38f, plant);
    }

    // ================= the room =================

    static void BuildInterior(Transform parent)
    {
        // ---- the desk on the left wall, where the paperwork happens ----
        var deskAt = new Vector3(-7.15f, 0f, 2.2f);
        Box(parent, "DeskTop", deskAt + new Vector3(0f, 0.76f, 0f), new Vector3(0.95f, 0.09f, 2.30f), desk, true);
        Box(parent, "DeskSideA", deskAt + new Vector3(0f, 0.38f, -1.05f), new Vector3(0.90f, 0.76f, 0.10f), wood);
        Box(parent, "DeskSideB", deskAt + new Vector3(0f, 0.38f, 1.05f), new Vector3(0.90f, 0.76f, 0.10f), wood);
        Box(parent, "DeskDrawer", deskAt + new Vector3(-0.05f, 0.52f, 0.55f), new Vector3(0.80f, 0.30f, 0.85f), wood);
        // the screen, turned to face whoever sits at it
        Box(parent, "MonitorStand", deskAt + new Vector3(0.05f, 0.90f, 0.15f), new Vector3(0.18f, 0.20f, 0.18f), trim);
        var screen = Box(parent, "Monitor", deskAt + new Vector3(0.08f, 1.16f, 0.15f), new Vector3(0.07f, 0.46f, 0.72f), trim);
        Box(parent, "MonitorFace", deskAt + new Vector3(0.125f, 1.16f, 0.15f), new Vector3(0.02f, 0.38f, 0.64f), metal);
        // a stack of papers and a mug
        Box(parent, "Papers", deskAt + new Vector3(-0.15f, 0.82f, -0.62f), new Vector3(0.52f, 0.05f, 0.40f), bone);
        Cyl(parent, "Mug", deskAt + new Vector3(0.05f, 0.86f, 0.72f), 0.075f, 0.14f, staff);

        // the chair, tucked in
        var chairAt = new Vector3(-6.05f, 0f, 2.2f);
        Box(parent, "ChairSeat", chairAt + new Vector3(0f, 0.46f, 0f), new Vector3(0.50f, 0.08f, 0.50f), wood, true);
        Box(parent, "ChairBack", chairAt + new Vector3(0.24f, 0.78f, 0f), new Vector3(0.08f, 0.60f, 0.48f), wood);
        Box(parent, "ChairPost", chairAt + new Vector3(0f, 0.23f, 0f), new Vector3(0.10f, 0.46f, 0.10f), trim);
        Box(parent, "ChairBase", chairAt + new Vector3(0f, 0.04f, 0f), new Vector3(0.46f, 0.06f, 0.46f), trim);

        // ---- a filing cabinet further along the wall ----
        var cabAt = new Vector3(-7.25f, 0f, 6.2f);
        Box(parent, "Cabinet", cabAt + new Vector3(0f, 0.75f, 0f), new Vector3(0.70f, 1.50f, 1.60f), trim, true);
        for (int i = 0; i < 3; i++)
            Box(parent, "CabinetDrawer_" + i, cabAt + new Vector3(0.37f, 0.28f + i * 0.45f, 0f),
                new Vector3(0.04f, 0.34f, 1.42f), bone);
        Box(parent, "CabinetTop", cabAt + new Vector3(0f, 1.53f, 0f), new Vector3(0.76f, 0.06f, 1.66f), desk);

        // ---- somewhere to sit and wait, by the sofa in the corner ----
        var tableAt = new Vector3(5.5f, 0f, -6.9f);
        // a soft-edged top, a shelf under it for magazines and four round tapered legs
        SoftBox(parent, "CoffeeTop", tableAt + new Vector3(0f, 0.43f, 0f), new Vector3(1.10f, 0.075f, 1.62f), desk, true);
        SoftBox(parent, "CoffeeShelf", tableAt + new Vector3(0f, 0.13f, 0f), new Vector3(0.88f, 0.045f, 1.30f), wood);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            {
                Cyl(parent, "CoffeeLegA" + i + j, tableAt + new Vector3(0.44f * i, 0.215f, 0.68f * j), 0.032f, 0.43f, wood);
                Cyl(parent, "CoffeeLegB" + i + j, tableAt + new Vector3(0.38f * i, 0.215f, 0.58f * j), 0.026f, 0.43f, wood);
            }
        // a closed book and a magazine thrown down, instead of one white slab
        var bookAt = tableAt + new Vector3(-0.16f, 0.478f, 0.30f);
        Box(parent, "BookCover", bookAt, new Vector3(0.52f, 0.045f, 0.36f), cloth);
        Box(parent, "BookPages", bookAt + new Vector3(0f, 0f, 0f), new Vector3(0.49f, 0.030f, 0.34f), bone);
        Box(parent, "BookCoverTop", bookAt + new Vector3(0f, 0.022f, 0f), new Vector3(0.52f, 0.012f, 0.36f), cloth);
        var mag = Box(parent, "Magazine", tableAt + new Vector3(0.22f, 0.474f, -0.26f), new Vector3(0.32f, 0.010f, 0.44f), board);
        mag.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);
        Cyl(parent, "TableMug", tableAt + new Vector3(0.34f, 0.505f, 0.42f), 0.062f, 0.13f, staff);
        Cyl(parent, "TableMugHandle", tableAt + new Vector3(0.34f, 0.515f, 0.49f), 0.024f, 0.05f, staff);

        // a floor lamp leaning over the sofa
        var lampAt = new Vector3(7.05f, 0f, -7.35f);
        Cyl(parent, "LampBase", lampAt + new Vector3(0f, 0.03f, 0f), 0.24f, 0.06f, trim);
        Cyl(parent, "LampPole", lampAt + new Vector3(0f, 0.85f, 0f), 0.028f, 1.70f, trim);
        Cone(parent, "LampShade", lampAt + new Vector3(0f, 1.76f, 0f), 0.32f, 0.13f, 0.34f, bone, false);
        var warm = new GameObject("LampLight");
        warm.transform.SetParent(parent, false);
        warm.transform.position = lampAt + new Vector3(0f, 1.62f, 0f);
        var light = warm.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1.00f, 0.82f, 0.55f);
        light.intensity = 2.2f;
        light.range = 7f;
        light.shadows = LightShadows.None;

        // ---- coat hooks just inside the door ----
        var hookAt = new Vector3(-7.74f, 0f, -8.8f);
        Box(parent, "CoatBoard", hookAt + new Vector3(0.10f, 1.72f, 0f), new Vector3(0.08f, 0.90f, 1.10f), wood);
        for (int i = -1; i <= 1; i++)
            Box(parent, "Hook_" + i, hookAt + new Vector3(0.22f, 1.95f, i * 0.34f), new Vector3(0.22f, 0.06f, 0.06f), trim);
        Box(parent, "Coat", hookAt + new Vector3(0.30f, 1.42f, -0.34f), new Vector3(0.26f, 0.72f, 0.36f), board);
        Box(parent, "Bench", hookAt + new Vector3(0.34f, 0.22f, 0.55f), new Vector3(0.60f, 0.10f, 1.10f), wood, true);
        Box(parent, "BenchLegA", hookAt + new Vector3(0.34f, 0.11f, 0.15f), new Vector3(0.10f, 0.22f, 0.10f), trim);
        Box(parent, "BenchLegB", hookAt + new Vector3(0.34f, 0.11f, 0.95f), new Vector3(0.10f, 0.22f, 0.10f), trim);

        // ---- crates either side of the board ----
        Crate(parent, new Vector3(-4.6f, 0f, 8.3f), 1.1f);
        Crate(parent, new Vector3(4.6f, 0f, 8.3f), 1.1f);
        Crate(parent, new Vector3(3.9f, 0f, 8.1f), 0.8f);

        // ---- plants, one in each quiet corner ----
        PottedPlant(parent, new Vector3(-7.0f, 0f, 9.2f), 1.15f);
        PottedPlant(parent, new Vector3(7.2f, 0f, 9.0f), 1.05f);
        PottedPlant(parent, new Vector3(-7.1f, 0f, -3.6f), 0.95f);
        PottedPlant(parent, new Vector3(7.3f, 0f, -1.6f), 1.0f);

        // ---- pendant shades over the lamps, so the light comes from somewhere ----
        foreach (var name in new[] { "Lamp_0", "Lamp_1", "Lamp_2", "Lamp_3" })
        {
            var l = GameObject.Find(name);
            if (l != null) Pendant(parent, l);
        }

        // ---- the two tall wall units that were already in the scene are bare slabs.
        //      Give them boards and books so they read as shelving. ----
        var shelf1 = GameObject.Find("Decor_Shelf_1");
        if (shelf1 != null) DressShelf(parent, "ShelfA", shelf1.GetComponent<Renderer>().bounds,
                                       new[] { 0.95f, 1.75f, 2.55f, 3.35f });
        var shelf2 = GameObject.Find("Decor_Shelf_2");
        if (shelf2 != null) DressShelf(parent, "ShelfB", shelf2.GetComponent<Renderer>().bounds,
                                       new[] { 1.05f, 1.95f, 2.85f });

        // ---- a proper three-seat sofa in the corner ----
        Sofa(parent);

        // ---- posters: the four species, framed, along the side walls ----
        Poster(parent, "Rabbit",    new Vector3(-7.95f, 3.35f, 4.6f), new Vector3(0f, 90f, 0f), new Color(0.85f, 0.72f, 0.45f));
        Poster(parent, "Snail",     new Vector3(-7.95f, 3.35f, 7.4f), new Vector3(0f, 90f, 0f), new Color(0.60f, 0.80f, 0.40f));
        Poster(parent, "Lionfish",  new Vector3(7.95f, 3.35f, 1.2f),  new Vector3(0f, -90f, 0f), new Color(0.30f, 0.60f, 0.85f));
        Poster(parent, "Snake",     new Vector3(7.95f, 3.35f, 5.0f),  new Vector3(0f, -90f, 0f), new Color(0.20f, 0.45f, 0.25f));
        // and two either side of the board, on the far wall
        Poster(parent, "Rabbit",    new Vector3(-4.4f, 3.9f, 10.19f), new Vector3(0f, 180f, 0f), new Color(0.85f, 0.72f, 0.45f));
        Poster(parent, "Lionfish",  new Vector3(4.4f, 3.9f, 10.19f), new Vector3(0f, 180f, 0f), new Color(0.30f, 0.60f, 0.85f));
    }

    static void Crate(Transform parent, Vector3 at, float size)
    {
        Box(parent, "Crate", at + new Vector3(0f, size * 0.5f, 0f),
            new Vector3(size, size, size), wood, true);
        Box(parent, "CrateBand", at + new Vector3(0f, size * 0.5f, 0f),
            new Vector3(size * 1.02f, size * 0.12f, size * 1.02f), trim);
    }

    // Turn one of the bare wall slabs into a bookcase: boards out into the room, then
    // books, files and a jar or two standing on them.
    static void DressShelf(Transform parent, string name, Bounds slab, float[] levels)
    {
        var holder = Node(name, parent, Vector3.zero);
        float faceX = slab.max.x;
        float zMin = slab.min.z + 0.16f, zMax = slab.max.z - 0.16f;
        float zMid = (zMin + zMax) * 0.5f, zLen = zMax - zMin;
        var rnd = new System.Random(name.GetHashCode());

        var bookMats = new[] { board, rug, staff, trim, bone, pot };
        foreach (float y in levels)
        {
            Box(holder.transform, "Board", new Vector3(faceX + 0.26f, y, zMid),
                new Vector3(0.52f, 0.055f, zLen), desk);

            float z = zMin + 0.12f;
            while (z < zMax - 0.35f)
            {
                double pick = rnd.NextDouble();
                if (pick < 0.24)
                {
                    float w = 0.30f + (float)rnd.NextDouble() * 0.16f;
                    float h = 0.26f + (float)rnd.NextDouble() * 0.10f;
                    Box(holder.transform, "BoxFile", new Vector3(faceX + 0.26f, y + h * 0.5f + 0.03f, z + w * 0.5f),
                        new Vector3(0.40f, h, w), bone);
                    z += w + 0.10f;
                }
                else if (pick < 0.42)
                {
                    float r = 0.07f + (float)rnd.NextDouble() * 0.04f;
                    Cyl(holder.transform, "Jar", new Vector3(faceX + 0.26f, y + 0.13f, z + r),
                        r, 0.26f, metal);
                    Cyl(holder.transform, "JarLid", new Vector3(faceX + 0.26f, y + 0.28f, z + r),
                        r * 1.05f, 0.04f, trim);
                    z += r * 2f + 0.10f;
                }
                else
                {
                    int n = 3 + rnd.Next(4);
                    for (int i = 0; i < n && z < zMax - 0.10f; i++)
                    {
                        float t = 0.035f + (float)rnd.NextDouble() * 0.035f;
                        float h = 0.24f + (float)rnd.NextDouble() * 0.14f;
                        Box(holder.transform, "Book", new Vector3(faceX + 0.26f, y + h * 0.5f + 0.03f, z + t * 0.5f),
                            new Vector3(0.34f, h, t), bookMats[rnd.Next(bookMats.Length)]);
                        z += t + 0.008f;
                    }
                    z += 0.14f;
                }
            }
        }
    }

    // ================= a proper sofa =================
    //
    // The room's old couch is one stretched furniture model, scaled until its back
    // reached the height of a wardrobe, with three spheres pushed into the backrest
    // for cushions. This builds a correctly proportioned three-seater instead: a
    // frame, two seat cushions, two back cushions, padded arms, short legs, a throw
    // pillow and a folded blanket. Everything soft is a rounded box, not a ball.
    static void Sofa(Transform parent)
    {
        var old = GameObject.Find("loungeSofa");
        if (old != null)
        {
            // hidden rather than deleted: the old couch stays in the scene, just out of
            // the way. Delete it from the Hierarchy if it is not wanted at all.
            var r = old.GetComponent<Renderer>();
            if (r != null) r.enabled = false;
            foreach (var c in old.GetComponentsInChildren<Collider>()) c.enabled = false;
        }

        var holder = Node("Sofa", parent, Vector3.zero);
        var t = holder.transform;
        const float cx = 5.45f;                 // the middle of the old couch
        const float zBack = -9.80f, zFront = -8.88f;
        float zc = (zBack + zFront) * 0.5f, depth = zFront - zBack;

        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                Cyl(t, "SofaLeg", new Vector3(cx + i * 1.06f, 0.07f, zc + j * 0.34f), 0.032f, 0.14f, trim);

        SoftBox(t, "SofaFrame", new Vector3(cx, 0.28f, zc), new Vector3(2.42f, 0.28f, depth), fabric, true);
        SoftBox(t, "SofaBack", new Vector3(cx, 0.60f, zBack + 0.10f), new Vector3(2.42f, 0.58f, 0.20f), fabric, true, -7f);

        for (int i = -1; i <= 1; i += 2)
        {
            float x = cx + i * 1.115f;
            SoftBox(t, "SofaArm", new Vector3(x, 0.42f, zc), new Vector3(0.19f, 0.48f, depth - 0.04f), fabric, true);
            SoftBox(t, "SofaArmPad", new Vector3(x, 0.675f, zc), new Vector3(0.24f, 0.09f, depth), fabric);
        }
        for (int i = -1; i <= 1; i += 2)
        {
            SoftBox(t, "SeatCushion", new Vector3(cx + i * 0.52f, 0.485f, -9.25f), new Vector3(1.02f, 0.17f, 0.76f), fabric);
            SoftBox(t, "BackCushion", new Vector3(cx + i * 0.53f, 0.655f, -9.52f), new Vector3(0.93f, 0.46f, 0.17f), fabric, false, -14f);
        }

        var pillow = SoftBox(t, "ThrowPillow", new Vector3(cx - 0.72f, 0.66f, -9.42f), new Vector3(0.40f, 0.40f, 0.13f), cloth);
        pillow.transform.localRotation = Quaternion.Euler(-18f, 14f, 8f);
        // a throw folded over the far arm
        SoftBox(t, "Blanket", new Vector3(cx + 1.115f, 0.71f, zc), new Vector3(0.27f, 0.13f, 0.56f), cloth);
    }

    // ================= pendant lamps =================
    //
    // The room's lamps were flat glowing blobs with a paper cone pushed up inside the
    // ceiling beams. This hangs a real fitting under the beam: a canopy, a cord, an
    // open enamel shade that can be seen from below, a dark rim and a bulb. The old
    // glow blob is switched off, since the bulb and the light take its place.
    static void Pendant(Transform parent, GameObject lamp)
    {
        var p = lamp.transform.position;
        var r = lamp.GetComponent<Renderer>();
        if (r != null) r.enabled = false;

        var holder = Node("Pendant_" + lamp.name, parent, p);
        var t = holder.transform;
        var shadeMat = Mat("Office_Shade");
        var shadeIn = Make("Office_ShadeIn", new Color(1.00f, 0.94f, 0.82f), 0.40f, new Color(0.10f, 0.08f, 0.05f));

        // local y is relative to the lamp, which sits at 5.90 in the beams
        Cyl(t, "Canopy", new Vector3(0f, -0.14f, 0f), 0.09f, 0.05f, trim);
        Cyl(t, "Cord", new Vector3(0f, -0.26f, 0f), 0.012f, 0.26f, trim);
        Shell(t, "Shade", new Vector3(0f, -0.50f, 0f), 0.30f, 0.105f, 0.26f, shadeMat, shadeIn);
        // a thin rim band around the mouth: a solid cylinder here would be a lid
        Shell(t, "ShadeRim", new Vector3(0f, -0.622f, 0f), 0.313f, 0.305f, 0.022f, trim, trim);
        Sphere(t, "Bulb", new Vector3(0f, -0.552f, 0f), 0.105f, bulb);
    }

    static void PottedPlant(Transform parent, Vector3 at, float scale)
    {
        Cyl(parent, "Pot", at + new Vector3(0f, 0.24f * scale, 0f), 0.26f * scale, 0.48f * scale, pot, true);
        Cyl(parent, "PotRim", at + new Vector3(0f, 0.48f * scale, 0f), 0.28f * scale, 0.06f * scale, trim);
        Box(parent, "Soil", at + new Vector3(0f, 0.49f * scale, 0f), new Vector3(0.46f, 0.03f, 0.46f) * scale, trim);
        var rnd = new System.Random((int)(at.x * 31 + at.z * 17));
        for (int i = 0; i < 7; i++)
        {
            float a = i / 7f * Mathf.PI * 2f;
            float r = 0.10f * scale;
            var p = at + new Vector3(Mathf.Cos(a) * r, (0.62f + (float)rnd.NextDouble() * 0.34f) * scale, Mathf.Sin(a) * r);
            Sphere(parent, "Leaf_" + i, p, 0.30f * scale * (0.7f + (float)rnd.NextDouble() * 0.6f), plant);
        }
        Sphere(parent, "LeafTop", at + new Vector3(0f, 1.02f * scale, 0f), 0.26f * scale, plant);
    }

    static void Poster(Transform parent, string species, Vector3 at, Vector3 euler, Color accent)
    {
        string path = "Assets/UI/Poster_" + species + ".png";
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (tex == null) tex = MakePoster(species, accent);
        var mat = UnlitMaterial("Poster_" + species, tex);

        var holder = Node("Poster_" + species, parent, at, euler);
        // frame
        Box(holder.transform, "Frame", new Vector3(0f, 0f, 0.03f), new Vector3(0.92f, 1.16f, 0.06f), trim);
        // the print
        var face = Quad(holder.transform, "Face", new Vector3(0f, 0f, 0.075f), new Vector2(0.80f, 1.02f), mat);
        face.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    // Compose a poster: the painted animal on cream paper, with a colour band under it.
    static Texture2D MakePoster(string species, Color accent)
    {
        string srcPath = "Assets/UI/Species_" + species + ".png";
        if (!File.Exists(srcPath)) return null;
        var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        srcTex.LoadImage(File.ReadAllBytes(srcPath));

        const int W = 400, H = 512;
        var px = new Color[W * H];
        var paper = new Color(0.94f, 0.91f, 0.82f);
        for (int i = 0; i < px.Length; i++) px[i] = paper;

        // The painted animals sit in a lot of empty space, so find the part that is
        // actually drawn and fit that to the sheet instead of the whole canvas.
        int sx0 = srcTex.width, sy0 = srcTex.height, sx1 = 0, sy1 = 0;
        var srcPx = srcTex.GetPixels();
        for (int y = 0; y < srcTex.height; y++)
            for (int x = 0; x < srcTex.width; x++)
                if (srcPx[y * srcTex.width + x].a > 0.15f)
                {
                    if (x < sx0) sx0 = x;
                    if (x > sx1) sx1 = x;
                    if (y < sy0) sy0 = y;
                    if (y > sy1) sy1 = y;
                }
        if (sx1 <= sx0 || sy1 <= sy0) { sx0 = 0; sy0 = 0; sx1 = srcTex.width - 1; sy1 = srcTex.height - 1; }
        int sW = sx1 - sx0 + 1, sH = sy1 - sy0 + 1;

        // the animal, fitted into the upper part of the sheet
        int boxW = W - 56, boxH = H - 150;
        float scale = Mathf.Min(boxW / (float)sW, boxH / (float)sH);
        int dw = Mathf.RoundToInt(sW * scale), dh = Mathf.RoundToInt(sH * scale);
        int ox = (W - dw) / 2, oy = H - 44 - 40 - dh;

        for (int y = 0; y < dh; y++)
            for (int x = 0; x < dw; x++)
            {
                int dx = ox + x, dy = oy + y;
                if (dx < 0 || dy < 0 || dx >= W || dy >= H) continue;
                int srcX = Mathf.Clamp(sx0 + Mathf.RoundToInt((x + 0.5f) / dw * sW), 0, srcTex.width - 1);
                int srcY = Mathf.Clamp(sy0 + Mathf.RoundToInt((y + 0.5f) / dh * sH), 0, srcTex.height - 1);
                var s = srcPx[srcY * srcTex.width + srcX];
                int i = dy * W + dx;
                px[i] = new Color(s.r * s.a + px[i].r * (1f - s.a),
                                  s.g * s.a + px[i].g * (1f - s.a),
                                  s.b * s.a + px[i].b * (1f - s.a), 1f);
            }
        Object.DestroyImmediate(srcTex);

        // a colour band along the bottom, and a hairline round the edge
        for (int y = 0; y < 44; y++)
            for (int x = 0; x < W; x++) px[y * W + x] = accent;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
                if (x < 6 || y < 6 || x >= W - 6 || y >= H - 6) px[y * W + x] = new Color(0.24f, 0.20f, 0.15f);

        var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();

        string path = "Assets/UI/Poster_" + species + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Default;
        imp.alphaIsTransparency = false;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ================= little builders =================

    static GameObject Node(string name, Transform parent, Vector3 pos)
    {
        return Node(name, parent, pos, Vector3.zero);
    }

    static GameObject Node(string name, Transform parent, Vector3 pos, Vector3 euler)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localEulerAngles = euler;
        return go;
    }

    static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = size;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Cyl(Transform parent, string name, Vector3 pos, float radius, float height, Material mat, bool solid = false)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        // a Unity cylinder is two units tall and one across
        go.transform.localScale = new Vector3(radius * 2f, height * 0.5f, radius * 2f);
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    static GameObject Sphere(Transform parent, string name, Vector3 pos, float diameter, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * diameter;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        Object.DestroyImmediate(go.GetComponent<Collider>());
        return go;
    }

    // A rounded box: the shape a cushion, an arm pad or a table top actually has.
    // The unit mesh is a sphere pushed most of the way out to a cube, so it keeps
    // rounded corners without turning into a ball.
    static GameObject SoftBox(Transform parent, string name, Vector3 pos, Vector3 size, Material mat,
                              bool solid = false, float tiltX = 0f)
    {
        if (softBox == null) softBox = SoftBoxMesh();
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(tiltX, 0f, 0f);
        go.transform.localScale = size;
        go.AddComponent<MeshFilter>().sharedMesh = softBox;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        if (solid) go.AddComponent<BoxCollider>().size = Vector3.one;
        return go;
    }

    static Mesh SoftBoxMesh()
    {
        const string path = "Assets/Models/SoftBox.asset";
        if (!AssetDatabase.IsValidFolder("Assets/Models")) AssetDatabase.CreateFolder("Assets", "Models");
        // rebuilt on every run, so a change to the roundness takes effect
        AssetDatabase.DeleteAsset(path);

        var tmp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        var src = tmp.GetComponent<MeshFilter>().sharedMesh;
        var verts = src.vertices;
        var tris = src.triangles;
        const float k = 0.45f;                                  // 1 = ball, 0 = box

        for (int i = 0; i < verts.Length; i++)
        {
            var n = verts[i].normalized;
            float m = Mathf.Max(Mathf.Abs(n.x), Mathf.Max(Mathf.Abs(n.y), Mathf.Abs(n.z)));
            verts[i] = Vector3.Lerp(n / m, n, k) * 0.5f;
        }

        // normals welded across the sphere's UV seam, so no shading line shows
        System.Func<Vector3, Vector3Int> Key = v => new Vector3Int(
            Mathf.RoundToInt(v.x * 1e4f), Mathf.RoundToInt(v.y * 1e4f), Mathf.RoundToInt(v.z * 1e4f));
        var acc = new System.Collections.Generic.Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < tris.Length; i += 3)
        {
            var a = verts[tris[i]]; var b = verts[tris[i + 1]]; var c = verts[tris[i + 2]];
            var fn = Vector3.Cross(b - a, c - a);
            foreach (var v in new[] { a, b, c })
            {
                var key = Key(v);
                acc[key] = acc.TryGetValue(key, out var s) ? s + fn : fn;
            }
        }
        var norms = new Vector3[verts.Length];
        for (int i = 0; i < verts.Length; i++) norms[i] = acc[Key(verts[i])].normalized;

        var mesh = new Mesh { name = "SoftBox" };
        mesh.vertices = verts;
        mesh.triangles = tris;
        mesh.normals = norms;
        mesh.RecalculateBounds();
        Object.DestroyImmediate(tmp);
        AssetDatabase.CreateAsset(mesh, path);
        return AssetDatabase.LoadAssetAtPath<Mesh>(path);
    }

    // An open shade that can be seen from the inside as well as the outside. A single
    // cone is invisible from below (its faces point away), which is why the old shades
    // read as a thin crescent. The inside gets its own warm material so the shade looks
    // lit by the bulb inside it.
    static GameObject Shell(Transform parent, string name, Vector3 pos, float radiusBottom,
                            float radiusTop, float height, Material outside, Material inside)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.AddComponent<MeshFilter>().sharedMesh = ShellMesh(16, radiusBottom, radiusTop, height, false);
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = outside;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        var inner = new GameObject(name + "In");
        inner.transform.SetParent(go.transform, false);
        inner.AddComponent<MeshFilter>().sharedMesh = ShellMesh(16, radiusBottom, radiusTop, height, true);
        var imr = inner.AddComponent<MeshRenderer>();
        imr.sharedMaterial = inside;
        imr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go;
    }

    static Mesh ShellMesh(int sides, float rBottom, float rTop, float h, bool inside)
    {
        float half = h * 0.5f;
        var verts = new System.Collections.Generic.List<Vector3>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        float slope = Mathf.Atan2(rBottom - rTop, h);
        float dir = inside ? -1f : 1f;

        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
            var b0 = new Vector3(Mathf.Cos(a0) * rBottom, -half, Mathf.Sin(a0) * rBottom);
            var b1 = new Vector3(Mathf.Cos(a1) * rBottom, -half, Mathf.Sin(a1) * rBottom);
            var t0 = new Vector3(Mathf.Cos(a0) * rTop, half, Mathf.Sin(a0) * rTop);
            var t1 = new Vector3(Mathf.Cos(a1) * rTop, half, Mathf.Sin(a1) * rTop);
            var n0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(slope), Mathf.Sin(a0)).normalized * dir;
            var n1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(slope), Mathf.Sin(a1)).normalized * dir;

            int i0 = verts.Count;
            verts.Add(b0); verts.Add(t0); verts.Add(t1);
            verts.Add(b0); verts.Add(t1); verts.Add(b1);
            for (int k = 0; k < 6; k++) norms.Add(k % 2 == 0 ? n0 : n1);
            if (inside)
            {
                tris.Add(i0); tris.Add(i0 + 2); tris.Add(i0 + 1);
                tris.Add(i0 + 3); tris.Add(i0 + 5); tris.Add(i0 + 4);
            }
            else
            {
                tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
                tris.Add(i0 + 3); tris.Add(i0 + 4); tris.Add(i0 + 5);
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static GameObject Cone(Transform parent, string name, Vector3 pos, float radiusBottom, float radiusTop,
                           float height, Material mat, bool capBottom = true)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        var mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = ConeMesh(14, radiusBottom, radiusTop, height, capBottom);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static Mesh ConeMesh(int sides, float rBottom, float rTop, float h, bool capBottom = true)
    {
        float half = h * 0.5f;
        var verts = new System.Collections.Generic.List<Vector3>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();
        float slope = Mathf.Atan2(rBottom - rTop, h);

        for (int i = 0; i < sides; i++)
        {
            float a0 = i / (float)sides * Mathf.PI * 2f;
            float a1 = (i + 1) / (float)sides * Mathf.PI * 2f;
            var b0 = new Vector3(Mathf.Cos(a0) * rBottom, -half, Mathf.Sin(a0) * rBottom);
            var b1 = new Vector3(Mathf.Cos(a1) * rBottom, -half, Mathf.Sin(a1) * rBottom);
            var t0 = new Vector3(Mathf.Cos(a0) * rTop, half, Mathf.Sin(a0) * rTop);
            var t1 = new Vector3(Mathf.Cos(a1) * rTop, half, Mathf.Sin(a1) * rTop);

            var n0 = new Vector3(Mathf.Cos(a0), Mathf.Sin(slope), Mathf.Sin(a0)).normalized;
            var n1 = new Vector3(Mathf.Cos(a1), Mathf.Sin(slope), Mathf.Sin(a1)).normalized;

            int i0 = verts.Count;
            verts.Add(b0); verts.Add(t0); verts.Add(t1);
            verts.Add(b0); verts.Add(t1); verts.Add(b1);
            for (int k = 0; k < 6; k++) norms.Add(k % 2 == 0 ? n0 : n1);
            tris.Add(i0); tris.Add(i0 + 1); tris.Add(i0 + 2);
            tris.Add(i0 + 3); tris.Add(i0 + 4); tris.Add(i0 + 5);

            // the underside, so it is not see-through from below
            if (rBottom > 0.01f && capBottom)
            {
                int c0 = verts.Count;
                verts.Add(Vector3.down * half); norms.Add(Vector3.down);
                verts.Add(b0); norms.Add(Vector3.down);
                verts.Add(b1); norms.Add(Vector3.down);
                tris.Add(c0); tris.Add(c0 + 2); tris.Add(c0 + 1);
            }
        }

        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    // A flat panel standing at pos, facing along its local Z. It is built two-sided so
    // that the camera can never end up looking at the back of it.
    static GameObject Quad(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;

        float w = size.x * 0.5f, h = size.y * 0.5f;
        var verts = new System.Collections.Generic.List<Vector3>();
        var uvs = new System.Collections.Generic.List<Vector2>();
        var norms = new System.Collections.Generic.List<Vector3>();
        var tris = new System.Collections.Generic.List<int>();

        // front face, looking down +Z
        verts.Add(new Vector3(-w, -h, 0f)); verts.Add(new Vector3(-w, h, 0f));
        verts.Add(new Vector3(w, h, 0f));   verts.Add(new Vector3(w, -h, 0f));
        uvs.Add(new Vector2(0f, 0f)); uvs.Add(new Vector2(0f, 1f));
        uvs.Add(new Vector2(1f, 1f)); uvs.Add(new Vector2(1f, 0f));
        for (int i = 0; i < 4; i++) norms.Add(Vector3.forward);
        tris.Add(0); tris.Add(1); tris.Add(2); tris.Add(0); tris.Add(2); tris.Add(3);

        // back face, mirrored
        verts.Add(new Vector3(w, -h, 0f));  verts.Add(new Vector3(w, h, 0f));
        verts.Add(new Vector3(-w, h, 0f));  verts.Add(new Vector3(-w, -h, 0f));
        uvs.Add(new Vector2(1f, 0f)); uvs.Add(new Vector2(1f, 1f));
        uvs.Add(new Vector2(0f, 1f)); uvs.Add(new Vector2(0f, 0f));
        for (int i = 0; i < 4; i++) norms.Add(Vector3.back);
        tris.Add(4); tris.Add(5); tris.Add(6); tris.Add(4); tris.Add(6); tris.Add(7);

        var mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();

        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    // An unlit material keeps the painted backdrop at the brightness it was painted at.
    static Material UnlitMaterial(string name, Texture2D tex)
    {
        if (tex == null) return null;
        string path = "Assets/Materials/" + name + ".mat";
        var shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Unlit/Texture");
        var mat = new Material(shader);
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        mat.mainTexture = tex;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        mat.color = Color.white;

        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            existing.shader = mat.shader;
            existing.CopyPropertiesFromMaterial(mat);
            EditorUtility.SetDirty(existing);
            return existing;
        }
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }
}
