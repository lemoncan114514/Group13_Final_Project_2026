using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.ProBuilder;
using UnityEngine.UI;

// Generates the MainMenu / Level1 / Level2 scenes, level prefabs and materials.
// Menu: Tools > Levels > Build All.  WARNING: overwrites those three scenes.
// Level geometry is ProBuilder meshes, so it can be edited by hand afterwards with the ProBuilder tools.
// Menu layout mirrors the Figma file "蟲出清大 BUG OUT! — UI (Group 13)" (frames 01 Title / 02 Rules / 03 Victory);
// its sprites live in Assets/Materials/Levels/UI (exported from that file's Assets section).
public static class LevelBuilder
{
    const string MatDir = "Assets/Materials/Levels/";
    const string UiDir = "Assets/Materials/Levels/UI/";
    const string PrefabDir = "Assets/Prefabs/Levels/";
    const string SceneDir = "Assets/Scenes/";
    const float WallThickness = 0.5f;
    const float CoverHeight = 1.1f;   // low cover: blocks bullets, does not block the top-down view
    const float PillarHeight = 3f;
    static readonly float[] Solid = new float[0];

    static Material floorM, wallM, wallTopM, coverM, benchTopM, platformM, lockerM, exitM, medkitM, whiteM,
        tankM, spillM, emergencyM, arrowM, screenM;
    static GameObject medkitPrefab, exitPrefab, spawnPrefab;
    static Transform geometry, gameplay, props, lighting;
    static float wallHeight;

    [MenuItem("Tools/Levels/Build All")]
    public static void BuildAll()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        MakeMaterials();
        MakePrefabs();
        BuildMainMenu();
        BuildLevel1();
        BuildLevel2();
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(SceneDir + "MainMenu.unity", true),
            new EditorBuildSettingsScene(SceneDir + "Level1.unity", true),
            new EditorBuildSettingsScene(SceneDir + "Level2.unity", true),
        };
        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(SceneDir + "MainMenu.unity");
        Debug.Log("LevelBuilder: built MainMenu, Level1, Level2");
    }

    // ================================================================ levels

    // Level 1 — 化工實驗室 (chemistry lab, where the accident happened)
    // Beats: safe prep room -> corridor (1 bug, learn to shoot) -> main lab arena (mixed fight)
    //        -> equipment room (medkit, breather) -> corridor -> emergency exit.
    static void BuildLevel1()
    {
        BeginLevel(3f, "化工實驗室");
        Room("PrepRoom", -6, -6, 6, 6, n: new[] { 0f, 4f }, s: Solid, e: Solid, w: Solid);
        Corridor("Corridor1", -2, 6, 2, 14);
        Room("MainLab", -11, 14, 11, 34, n: new[] { 0f, 4f }, s: new[] { 0f, 4f }, e: new[] { 30f, 4f }, w: Solid);
        Room("EquipmentRoom", 11, 27, 17, 33, n: Solid, s: Solid, e: Solid, w: null);
        Corridor("Corridor2", -2, 34, 2, 42);
        Room("ExitRoom", -6, 42, 6, 54, n: Solid, s: new[] { 0f, 4f }, e: Solid, w: Solid);

        // Landmark: the broken culture tank that started it all, glowing green in the middle of the lab.
        CultureTank(new Vector3(0, 0, 24));
        Bench(-5, 19, 3f, 1f); Bench(5, 19, 3f, 1f); Bench(-5, 29, 3f, 1f); Bench(5, 29, 3f, 1f);
        for (int i = 0; i < 4; i++) Prop("Locker", new Vector3(-5.4f, 1f, -3.6f + i * 0.9f), new Vector3(0.6f, 2f, 0.85f), lockerM, true);
        Prop("Shelf", new Vector3(14, 1.1f, 32.4f), new Vector3(4f, 2.2f, 0.6f), lockerM, true);
        ExitDoor(new Vector3(0, 0, 53.75f));

        EmergencyLight(new Vector3(-10.5f, 0, 33.5f));
        EmergencyLight(new Vector3(10.5f, 0, 14.5f));

        Place(spawnPrefab, "PlayerSpawn", new Vector3(0, 0, -2));
        Place(medkitPrefab, "Medkit", new Vector3(14, 0, 30));
        Place(exitPrefab, "LevelExit", new Vector3(0, 0, 51)).GetComponent<LevelExit>().nextScene = "Level2";

        Marker("EnemySpawn_Fodder", new Vector3(0, 0, 10), 1);   // corridor: first contact, one bug
        Marker("EnemySpawn_Fodder", new Vector3(-8, 0, 30), 1);
        Marker("EnemySpawn_Fodder", new Vector3(8, 0, 18), 1);
        Marker("EnemySpawn_Brute", new Vector3(0, 0, 31), 6);
        Marker("EnemySpawn_Ranged", new Vector3(-9, 0, 16), 4);
        Marker("EnemySpawn_Fodder", new Vector3(3, 0, 47), 1);

        EndLevel("Level1", new Vector3(3, 0, 24));
    }

    // Level 2 — 綜合大講堂 (lecture hall)
    // Beats: corridor -> hall with desk-row cover, ranged bugs on the stage (stairs on its south side),
    //        medkits as risk (stage) / reward (far corner) -> brute guarding the emergency exit.
    static void BuildLevel2()
    {
        BeginLevel(4f, "綜合大講堂");
        Room("Lobby", -5, -5, 5, 5, n: new[] { 0f, 4f }, s: Solid, e: Solid, w: Solid);
        Corridor("Corridor1", -2, 5, 2, 11);
        Room("LectureHall", -15, 11, 15, 41, n: new[] { 10f, 4f }, s: new[] { 0f, 4f }, e: Solid, w: Solid);
        Corridor("Corridor2", 8, 41, 12, 49);
        Room("ExitRoom", 4, 49, 16, 59, n: Solid, s: new[] { 10f, 4f }, e: Solid, w: Solid);

        Block("Stage", new Vector3(-11, 0.75f, 33), new Vector3(8, 1.5f, 16), platformM);
        Stairs("StageStairs", new Vector3(-11, 0.75f, 22), new Vector3(4, 1.5f, 6), 8);
        Cover(-7.5f, 30, 1, 3, 1.5f); Cover(-7.5f, 37, 1, 3, 1.5f); // stage parapets
        Prop("ProjectorScreen", new Vector3(-14.65f, 2.9f, 33), new Vector3(0.1f, 1.8f, 10f), screenM, false);
        PointLight("ScreenGlow", new Vector3(-12.5f, 3f, 33), new Color(0.45f, 0.65f, 1f), 11f, 1.6f);

        // Desk rows (cover) with 4 m aisles between them.
        foreach (float x in new[] { 1f, 6f, 11f })
            foreach (var z in new[] { new Vector2(15, 20), new Vector2(24, 29), new Vector2(33, 38) })
                Desk(x, z.x, z.y);
        Block("Column", new Vector3(-2, PillarHeight / 2, 20), new Vector3(2, PillarHeight, 2), wallM, wallTopM);
        Block("Column", new Vector3(-1, PillarHeight / 2, 34), new Vector3(2, PillarHeight, 2), wallM, wallTopM);
        ExitDoor(new Vector3(10, 0, 58.75f));

        EmergencyLight(new Vector3(14.5f, 0, 11.5f));
        EmergencyLight(new Vector3(14.5f, 0, 40.5f));

        Place(spawnPrefab, "PlayerSpawn", new Vector3(0, 0, -2));
        Place(medkitPrefab, "Medkit", new Vector3(-11, 1.5f, 38));
        Place(medkitPrefab, "Medkit", new Vector3(13.5f, 0, 39));
        var exit = Place(exitPrefab, "LevelExit", new Vector3(10, 0, 56)).GetComponent<LevelExit>();
        exit.nextScene = "MainMenu";
        exit.finishRun = true;

        Marker("EnemySpawn_Ranged", new Vector3(-11, 1.5f, 30), 4);
        Marker("EnemySpawn_Ranged", new Vector3(-9, 1.5f, 39), 4);
        Marker("EnemySpawn_Brute", new Vector3(8.5f, 0, 31), 6);
        Marker("EnemySpawn_Fodder", new Vector3(3.5f, 0, 26), 1);
        Marker("EnemySpawn_Fodder", new Vector3(8.5f, 0, 22), 1);
        Marker("EnemySpawn_Fodder", new Vector3(-6, 0, 15), 1);
        Marker("EnemySpawn_Brute", new Vector3(10, 0, 53), 6);

        EndLevel("Level2", new Vector3(0, 0, 27));
    }

    static void BeginLevel(float height, string areaName)
    {
        wallHeight = height;
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        geometry = new GameObject("Level Geometry").transform;
        props = new GameObject("Props").transform;
        lighting = new GameObject("Lighting").transform;
        gameplay = new GameObject("Gameplay").transform;
        new GameObject("Area: " + areaName);

        // Mood from the concept art: dark indigo night, purple walls, red emergency light.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.36f, 0.32f, 0.50f);
        var sun = Object.FindObjectOfType<Light>();
        sun.color = new Color(0.86f, 0.82f, 1f);
        sun.intensity = 0.8f;
        sun.shadows = LightShadows.Soft;
    }

    static void EndLevel(string name, Vector3 center)
    {
        // Overview camera at roughly the concept-art angle; replace with the player's camera when integrating.
        var cam = Camera.main;
        cam.transform.position = center + new Vector3(0, 38, -26);
        cam.transform.LookAt(center);
        cam.fieldOfView = 55f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.055f, 0.04f, 0.11f);

        string path = SceneDir + name + ".unity";
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene, path);
        UnityEditor.AI.NavMeshBuilder.BuildNavMesh(); // bakes the active scene; asset goes to Assets/Scenes/<name>/
        EvacuationArrows();                           // after the bake: follows the real walking path
        EditorSceneManager.SaveScene(scene, path);
    }

    // Green floor chevrons along the NavMesh path from entry to exit, like evacuation route markings.
    static void EvacuationArrows()
    {
        var from = Object.FindObjectOfType<PlayerSpawn>().transform.position;
        var to = Object.FindObjectOfType<LevelExit>().transform.position;
        NavMesh.SamplePosition(from, out var a, 1f, NavMesh.AllAreas);
        NavMesh.SamplePosition(to, out var b, 1f, NavMesh.AllAreas);
        var path = new NavMeshPath();
        if (!NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path)) { Debug.LogError("LevelBuilder: no path for arrows"); return; }

        var root = new GameObject("EvacuationArrows").transform;
        root.SetParent(props, false);
        const float spacing = 3.5f;
        float walked = 0f, next = 3f;
        for (int i = 1; i < path.corners.Length; i++)
        {
            Vector3 p0 = path.corners[i - 1], p1 = path.corners[i];
            float len = Vector3.Distance(p0, p1);
            Vector3 dir = p1 - p0; dir.y = 0;
            while (next <= walked + len)
            {
                var pos = Vector3.Lerp(p0, p1, (next - walked) / len);
                if (Vector3.Distance(pos, b.position) > 3.5f && dir.sqrMagnitude > 0.001f) Chevron(root, pos, dir);
                next += spacing;
            }
            walked += len;
        }
    }

    static void Chevron(Transform root, Vector3 pos, Vector3 dir)
    {
        var c = new GameObject("Arrow").transform;
        c.SetParent(root, false);
        c.position = pos + Vector3.up * 0.045f;
        c.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        for (int s = -1; s <= 1; s += 2)
        {
            var bar = Primitive("Bar", c, new Vector3(s * 0.2f, 0, 0.05f), new Vector3(0.16f, 0.02f, 0.57f), arrowM);
            bar.localRotation = Quaternion.Euler(0, -s * 45f, 0);
        }
    }

    // ---------------------------------------------------------------- set dressing

    static void CultureTank(Vector3 basePos)
    {
        var pb = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 16, 1.2f, 2.6f, 0);
        var tank = Finish(pb, "CultureTank", basePos + Vector3.up * 1.3f, tankM, geometry);
        tank.AddComponent<MeshCollider>();
        var spill = ShapeGenerator.GenerateCylinder(PivotLocation.Center, 20, 2.8f, 0.03f, 0);
        var go = Finish(spill, "Spill", basePos + new Vector3(0.7f, 0.016f, -0.6f), spillM, props);
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        PointLight("TankGlow", basePos + Vector3.up * 2.2f, new Color(0.3f, 1f, 0.5f), 11f, 2.2f);
    }

    // Lab bench: red cabinet body (the "cover" colour from the rules screen) with a pale worktop.
    static void Bench(float x, float z, float len, float depth)
    {
        Block("Bench", new Vector3(x, 0.475f, z), new Vector3(len, 0.95f, depth), coverM);
        Prop("BenchTop", new Vector3(x, 0.99f, z), new Vector3(len + 0.2f, 0.08f, depth + 0.2f), benchTopM, true, false);
    }

    static void Desk(float x, float z0, float z1)
    {
        float len = z1 - z0;
        Block("Desk", new Vector3(x, 0.475f, (z0 + z1) / 2), new Vector3(0.9f, 0.95f, len), coverM);
        Prop("DeskTop", new Vector3(x, 0.99f, (z0 + z1) / 2), new Vector3(1.1f, 0.08f, len + 0.1f), benchTopM, true, false);
    }

    static void ExitDoor(Vector3 wallBase)
    {
        Prop("ExitDoorFrame", wallBase + new Vector3(0, 1.45f, 0), new Vector3(2.9f, 2.9f, 0.3f), lockerM, false);
        Prop("ExitDoor", wallBase + new Vector3(0, 1.3f, -0.1f), new Vector3(2.4f, 2.6f, 0.2f), exitM, false);
    }

    // Red rotating-beacon style light: emissive fixture on the wall top plus a point light just inside.
    static void EmergencyLight(Vector3 floorPos)
    {
        Prop("EmergencyLamp", new Vector3(floorPos.x, wallHeight + 0.12f, floorPos.z), new Vector3(0.5f, 0.24f, 0.5f), emergencyM, false);
        PointLight("EmergencyLight", new Vector3(floorPos.x, wallHeight - 0.4f, floorPos.z), new Color(1f, 0.15f, 0.12f), 11f, 2f);
    }

    static void PointLight(string name, Vector3 pos, Color color, float range, float intensity)
    {
        var l = new GameObject(name).AddComponent<Light>();
        l.transform.SetParent(lighting, false);
        l.transform.position = pos;
        l.type = LightType.Point;
        l.color = color;
        l.range = range;
        l.intensity = intensity;
    }

    // ---------------------------------------------------------------- geometry helpers

    // Axis-aligned room: floor plus walls. Per side: null = no wall, Solid = full wall,
    // {center, width, ...} = wall with door gaps (center is world x for n/s, world z for e/w).
    static void Room(string name, float x0, float z0, float x1, float z1, float[] n, float[] s, float[] e, float[] w)
    {
        Floor(name, x0, z0, x1, z1);
        if (n != null) Wall(name, x0, z1, x1, z1, n);
        if (s != null) Wall(name, x0, z0, x1, z0, s);
        if (e != null) Wall(name, x1, z0, x1, z1, e);
        if (w != null) Wall(name, x0, z0, x0, z1, w);
    }

    // Corridor running along z (or x if wider than long): floor plus the two long walls.
    static void Corridor(string name, float x0, float z0, float x1, float z1)
    {
        Floor(name, x0, z0, x1, z1);
        if (z1 - z0 >= x1 - x0) { Wall(name, x0, z0, x0, z1, Solid); Wall(name, x1, z0, x1, z1, Solid); }
        else { Wall(name, x0, z0, x1, z0, Solid); Wall(name, x0, z1, x1, z1, Solid); }
    }

    static void Floor(string name, float x0, float z0, float x1, float z1) =>
        Block(name + "_Floor", new Vector3((x0 + x1) / 2, -0.1f, (z0 + z1) / 2), new Vector3(x1 - x0, 0.2f, z1 - z0), floorM);

    static void Wall(string name, float x0, float z0, float x1, float z1, float[] gaps)
    {
        bool alongX = Mathf.Approximately(z0, z1);
        float a = (alongX ? Mathf.Min(x0, x1) : Mathf.Min(z0, z1)) - WallThickness / 2; // overlap corners
        float b = (alongX ? Mathf.Max(x0, x1) : Mathf.Max(z0, z1)) + WallThickness / 2;
        var cuts = new List<Vector2>();
        for (int i = 0; i + 1 < gaps.Length; i += 2) cuts.Add(new Vector2(gaps[i] - gaps[i + 1] / 2, gaps[i] + gaps[i + 1] / 2));
        cuts.Sort((p, q) => p.x.CompareTo(q.x));

        float start = a;
        foreach (var c in cuts) { Segment(start, c.x); start = c.y; }
        Segment(start, b);

        void Segment(float p, float q)
        {
            if (q - p < 0.01f) return;
            float mid = (p + q) / 2, len = q - p;
            var center = alongX ? new Vector3(mid, wallHeight / 2, z0) : new Vector3(x0, wallHeight / 2, mid);
            var size = alongX ? new Vector3(len, wallHeight, WallThickness) : new Vector3(WallThickness, wallHeight, len);
            Block(name + "_Wall", center, size, wallM, wallTopM);
        }
    }

    static void Cover(float x, float z, float sx, float sz, float baseY = 0f) =>
        Block("Cover", new Vector3(x, baseY + CoverHeight / 2, z), new Vector3(sx, CoverHeight, sz), coverM);

    // ProBuilder box with a box collider; optional different material on the top face (wall tops read better top-down).
    static GameObject Block(string name, Vector3 center, Vector3 size, Material mat, Material topMat = null)
    {
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        var go = Finish(pb, name, center, mat, geometry, topMat);
        go.AddComponent<BoxCollider>();
        return go;
    }

    // Set dressing box (ProBuilder). collider = blocks movement/bullets; navBlock = carves the NavMesh.
    static GameObject Prop(string name, Vector3 center, Vector3 size, Material mat, bool collider, bool navBlock = true)
    {
        var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
        var go = Finish(pb, name, center, mat, props);
        if (collider) go.AddComponent<BoxCollider>();
        if (!collider || !navBlock) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        return go;
    }

    // Stairs rise toward +z; center is the bounds center.
    static void Stairs(string name, Vector3 center, Vector3 size, int steps)
    {
        var pb = ShapeGenerator.GenerateStair(PivotLocation.Center, size, steps, true);
        var go = Finish(pb, name, center, platformM, geometry);
        go.AddComponent<MeshCollider>();
    }

    static GameObject Finish(ProBuilderMesh pb, string name, Vector3 center, Material mat, Transform parent, Material topMat = null)
    {
        pb.SetMaterial(pb.faces, mat);
        if (topMat != null)
        {
            var top = pb.faces.Where(f => UnityEngine.ProBuilder.Math.Normal(pb, f).y > 0.9f).ToList();
            pb.SetMaterial(top, topMat);
        }
        pb.ToMesh();
        pb.Refresh();
        var go = pb.gameObject;
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.NavigationStatic | StaticEditorFlags.BatchingStatic);
        return go;
    }

    static Transform Primitive(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    static GameObject Place(GameObject prefab, string name, Vector3 pos)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.SetParent(gameplay, false);
        go.transform.position = pos;
        return go;
    }

    // Empty placeholder: drop the matching enemy prefab here when integrating.
    static void Marker(string name, Vector3 pos, int iconColor)
    {
        var go = new GameObject(name);
        go.transform.SetParent(gameplay, false);
        go.transform.position = pos;
        var icon = EditorGUIUtility.IconContent("sv_label_" + iconColor).image as Texture2D;
        EditorGUIUtility.SetIconForObject(go, icon);
    }

    // ================================================================ assets

    static void MakeMaterials()
    {
        var tile = FloorTileTexture();
        floorM = Mat("M_Floor", new Color(0.36f, 0.30f, 0.56f), null, tile, 0.5f);
        wallM = Mat("M_Wall", new Color(0.36f, 0.27f, 0.50f));
        wallTopM = Mat("M_WallTop", new Color(0.74f, 0.66f, 0.88f));
        coverM = Mat("M_Cover", new Color(0.80f, 0.06f, 0.10f));
        benchTopM = Mat("M_BenchTop", new Color(0.95f, 0.32f, 0.34f));
        platformM = Mat("M_Platform", new Color(0.55f, 0.36f, 0.24f));
        lockerM = Mat("M_Locker", new Color(0.30f, 0.33f, 0.45f));
        exitM = Mat("M_Exit", new Color(0.2f, 0.85f, 0.35f), new Color(0.05f, 0.55f, 0.15f));
        medkitM = Mat("M_Medkit", new Color(0.85f, 0.12f, 0.12f), new Color(0.35f, 0.02f, 0.02f));
        whiteM = Mat("M_MedkitCross", Color.white, new Color(0.4f, 0.4f, 0.4f));
        tankM = Mat("M_CultureTank", new Color(0.35f, 1f, 0.55f), new Color(0.12f, 0.75f, 0.3f));
        spillM = Mat("M_Spill", new Color(0.45f, 0.95f, 0.2f), new Color(0.15f, 0.45f, 0.05f));
        emergencyM = Mat("M_EmergencyLamp", new Color(1f, 0.2f, 0.15f), new Color(1.5f, 0.1f, 0.05f));
        arrowM = Mat("M_EvacArrow", new Color(0.25f, 0.95f, 0.45f), new Color(0.06f, 0.5f, 0.18f));
        screenM = Mat("M_ProjectorScreen", new Color(0.8f, 0.9f, 1f), new Color(0.45f, 0.6f, 0.9f));
    }

    static Material Mat(string name, Color color, Color? emission = null, Texture2D tex = null, float tiling = 1f)
    {
        string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.color = color;
        m.SetFloat("_Glossiness", 0.2f);
        m.mainTexture = tex;
        m.mainTextureScale = Vector2.one * tiling;
        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // 2 m floor tiles with darker grout (grayscale, tinted by the material colour).
    static Texture2D FloorTileTexture()
    {
        string path = MatDir + "T_FloorTile.png";
        var tex = new Texture2D(128, 128, TextureFormat.RGB24, true);
        for (int y = 0; y < 128; y++)
            for (int x = 0; x < 128; x++)
            {
                int ex = Mathf.Min(x, 127 - x), ey = Mathf.Min(y, 127 - y);
                float v = Mathf.Min(ex, ey) < 3 ? 0.55f : 0.9f + 0.05f * Mathf.PerlinNoise(x * 0.08f, y * 0.08f);
                tex.SetPixel(x, y, new Color(v, v, v));
            }
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static void MakePrefabs()
    {
        // Medkit: trigger on tag/layer Pickable_Item. Kinematic Rigidbody so triggers fire whatever the player uses.
        var medkit = new GameObject("Medkit");
        medkit.tag = "Pickable_Item";
        var trigger = medkit.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;
        trigger.center = new Vector3(0, 0.6f, 0);
        medkit.AddComponent<Rigidbody>().isKinematic = true;
        var visual = new GameObject("Visual").transform;
        visual.SetParent(medkit.transform, false);
        visual.localPosition = new Vector3(0, 0.6f, 0);
        Primitive("Box", visual, Vector3.zero, new Vector3(0.9f, 0.5f, 0.9f), medkitM);
        Primitive("CrossA", visual, new Vector3(0, 0.26f, 0), new Vector3(0.65f, 0.04f, 0.18f), whiteM);
        Primitive("CrossB", visual, new Vector3(0, 0.26f, 0), new Vector3(0.18f, 0.04f, 0.65f), whiteM);
        medkit.AddComponent<Medkit>().visual = visual;
        SetLayerRecursive(medkit, LayerMask.NameToLayer("Pickable_Item"));
        medkitPrefab = Save(medkit, "Medkit");

        // Exit: glowing pad + trigger volume.
        var exit = new GameObject("LevelExit");
        var box = exit.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(3, 3, 3);
        box.center = new Vector3(0, 1.5f, 0);
        exit.AddComponent<Rigidbody>().isKinematic = true;
        exit.AddComponent<LevelExit>();
        Primitive("Pad", exit.transform, new Vector3(0, 0.05f, 0), new Vector3(3, 0.1f, 3), exitM);
        var light = new GameObject("Glow").AddComponent<Light>();
        light.transform.SetParent(exit.transform, false);
        light.transform.localPosition = new Vector3(0, 1.5f, 0);
        light.color = new Color(0.3f, 1f, 0.5f);
        light.range = 7f;
        light.intensity = 2f;
        exitPrefab = Save(exit, "LevelExit");

        var spawn = new GameObject("PlayerSpawn");
        spawn.AddComponent<PlayerSpawn>();
        spawnPrefab = Save(spawn, "PlayerSpawn");
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform t in go.transform) SetLayerRecursive(t.gameObject, layer);
    }

    static GameObject Save(GameObject go, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + name + ".prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ================================================================ main menu (mirrors the Figma frames)

    static readonly Color Ink = Hex("#150F28"), Lilac = Hex("#B9A9D9"), Purple = Hex("#523D6E"), Red = Hex("#F61B21"),
        DeepRed = Hex("#CB0008"), Yellow = Hex("#FACC15"), Soft = Hex("#E9E3F5"), Green = Hex("#22C55E"), Violet = Hex("#6D28D9");
    static Font font;

    static void BuildMainMenu()
    {
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Ink;

        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;
        var menu = canvasGo.AddComponent<MainMenu>();
        var canvas = (RectTransform)canvasGo.transform;

        // ---- 01 Title
        var title = Panel(canvas, "MenuPanel");
        var titleStage = Backdrop(title, out var titleGlows,
            (Red, 1650, 120, 1500, 0.45f), (Violet, 150, 1000, 1300, 0.5f), (DeepRed, 1200, 900, 700, 0.25f));
        var giant = Img(titleStage, "GiantBug", Spr("bg_giant_bug"), 1160, 80, 960, 960, new Color(1, 1, 1, 0.6f));
        giant.localEulerAngles = new Vector3(0, 0, 24);
        var crawlers = new List<RectTransform>();
        foreach (var c in new[] { new Vector4(1580, 760, 150, 140), new Vector4(980, 860, 110, 70), new Vector4(1760, 420, 120, -110),
                                  new Vector4(1200, 140, 100, 200), new Vector4(80, 620, 90, 30), new Vector4(700, 40, 80, -60) })
        {
            var b = Img(titleStage, "CrawlingBug", Spr("icon_bug_small"), c.x, c.y, c.z, c.z, new Color(0, 0, 0, 0.55f));
            b.localEulerAngles = new Vector3(0, 0, c.w);
            crawlers.Add(b);
        }
        var logo = Img(titleStage, "Logo", Spr("ui_logo"), 120, 90, 900, 378, Color.white);
        Txt(titleStage, "Tagline", "實驗室爆炸了，蟲……變大了。\n拿起武器，從化工館一路殺出清大！", 40, Soft, 150, 500, 1000, 130, TextAnchor.UpperLeft);
        Btn(titleStage, "StartButton", "開始遊戲", "ui_btn_primary", 150, 680, 560, 130, Color.white, 56, menu.StartGame, true);
        Btn(titleStage, "RulesButton", "遊戲規則", "ui_btn_secondary", 150, 840, 560, 104, Color.black, 44, menu.OpenRules);
        Btn(titleStage, "QuitButton", "離開", "ui_btn_dark", 740, 840, 220, 104, Color.white, 40, menu.QuitGame);
        var badge = Card(titleStage, "BestBadge", "ui_card", 1480, 60, 380, 130);
        Txt(badge, "Label", "最佳紀錄", 30, Purple, 32, 16, 300, 40, TextAnchor.UpperLeft);
        var bestText = Txt(badge, "Value", "00:00.0", 56, Color.black, 32, 48, 330, 70, TextAnchor.UpperLeft);
        var tape1 = Img(titleStage, "Tape", Spr("ui_tape"), -60, 985, 1280, 120, Color.white); tape1.localEulerAngles = new Vector3(0, 0, -2);
        var tape2 = Img(titleStage, "Tape", Spr("ui_tape"), 1220, 962, 1280, 120, Color.white); tape2.localEulerAngles = new Vector3(0, 0, -2);
        Txt(titleStage, "Footer", "第13組 · 遊戲設計 期末 DEMO 2026", 26, Lilac, 1440, 900, 440, 40, TextAnchor.UpperRight, false);
        var amb = title.gameObject.AddComponent<MenuAmbience>();
        amb.crawlers = crawlers.ToArray();
        amb.giant = giant;
        amb.emergencyGlow = titleGlows[0];
        amb.logo = logo;

        // ---- 02 Rules
        var rules = Panel(canvas, "RulesPanel");
        var rs = Backdrop(rules, out _, (Red, 1800, 0, 1100, 0.3f), (Violet, 100, 1080, 1200, 0.45f));
        Txt(rs, "Title", "遊戲規則", 84, Color.white, 120, 50, 420, 110, TextAnchor.UpperLeft);
        Txt(rs, "TitleEn", "HOW TO PLAY", 48, Red, 470, 84, 500, 64, TextAnchor.UpperLeft);
        // card 1: goal
        var c1 = Card(rs, "GoalCard", "ui_card", 120, 220, 540, 680);
        CardHeader(c1, "目標", "GOAL");
        Img(c1, "ExitIcon", Spr("icon_exit"), 40, 120, 150, 150, Color.white);
        Txt(c1, "Goal", "擊倒變異蟲，\n找到綠色的\n「安全出口」！", 38, Color.black, 210, 126, 310, 170, TextAnchor.UpperLeft);
        Txt(c1, "Arrows", "跟著地上的綠色箭頭走\n就不會迷路。", 32, Purple, 40, 330, 470, 100, TextAnchor.UpperLeft, false);
        Img(c1, "Flask", Spr("icon_flask"), 40, 470, 96, 96, Color.white);
        Txt(c1, "Route", "化工實驗室\n→ 綜合大講堂\n→ 逃出清大！", 34, Color.black, 160, 456, 360, 150, TextAnchor.UpperLeft);
        // card 2: controls (core set from the concept doc)
        var c2 = Card(rs, "ControlsCard", "ui_card", 690, 220, 540, 680);
        CardHeader(c2, "操作", "CONTROLS");
        var rows = new (string[] keys, string label)[]
        {
            (new[] { "W", "A", "S", "D" }, "移動"), (new[] { "mouse" }, "瞄準"), (new[] { "左鍵" }, "射擊／近戰"),
            (new[] { "右鍵" }, "重擊／特殊射擊"), (new[] { "滾輪" }, "切換武器"), (new[] { "R" }, "換彈"),
        };
        float ry = 118;
        foreach (var row in rows)
        {
            float kx = 40;
            foreach (var k in row.keys)
            {
                if (k == "mouse") { Img(c2, "Mouse", Spr("icon_mouse"), kx, ry - 4, 84, 84, Color.white); kx += 92; continue; }
                float w = k.Length > 1 ? 120 : 64;
                var key = Card(c2, "Key " + k, "ui_key", kx, ry, w, 104);
                key.localScale = Vector3.one * 0.72f;
                Txt(key, "Label", k, k.Length > 1 ? 32 : 44, Color.black, 0, 0, w, 96, TextAnchor.MiddleCenter);
                kx += w * 0.72f + 10;
            }
            Txt(c2, "Action", row.label, 36, Color.black, Mathf.Max(kx + 14, 230), ry + 12, 300, 50, TextAnchor.UpperLeft);
            ry += 88;
        }
        // card 3: bugs & supplies
        var c3 = Card(rs, "BugsCard", "ui_card", 1260, 220, 540, 680);
        Txt(c3, "Header", "蟲群 & 補給", 48, Color.black, 40, 30, 460, 64, TextAnchor.UpperLeft);
        var foes = new (string icon, string name, string desc)[]
        {
            ("icon_bug_small", "小蟲", "成群衝過來咬人"), ("icon_bug_brute", "巨甲蟲", "又大又硬，打很痛"),
            ("icon_bug_ranged", "噴酸蟲", "會保持距離吐酸\n躲到紅色掩體後！"), ("icon_medkit", "醫療包", "碰到就回血"),
        };
        float fy = 116;
        foreach (var f in foes)
        {
            Img(c3, f.name, Spr(f.icon), 32, fy, 110, 110, Color.white);
            Txt(c3, "Name", f.name, 38, Color.black, 160, fy + 6, 340, 50, TextAnchor.UpperLeft);
            Txt(c3, "Desc", f.desc, 30, Purple, 160, fy + 54, 360, 80, TextAnchor.UpperLeft, false);
            fy += 138;
        }
        Btn(rs, "BackButton", "返回  (Esc)", "ui_btn_secondary", 690, 940, 540, 104, Color.black, 44, menu.CloseRules);

        // ---- 03 Victory
        var victory = Panel(canvas, "VictoryPanel");
        var vs = Backdrop(victory, out _, (Green, 960, 380, 1500, 0.35f), (Red, 1900, 1080, 900, 0.3f));
        var vCrawlers = new List<RectTransform>();
        foreach (var c in new[] { new Vector4(160, 700, 180, 30), new Vector4(1600, 160, 200, -40), new Vector4(1500, 760, 150, 120), new Vector4(260, 120, 130, -80) })
        {
            var b = Img(vs, "CrawlingBug", Spr("icon_bug_small"), c.x, c.y, c.z, c.z, new Color(0, 0, 0, 0.45f));
            b.localEulerAngles = new Vector3(0, 0, c.w);
            vCrawlers.Add(b);
        }
        var vt = Txt(vs, "Title", "成功蟲出清大！", 150, Color.white, 0, 70, 1920, 200, TextAnchor.UpperCenter);
        var sh = vt.gameObject.AddComponent<Shadow>(); sh.effectColor = Green; sh.effectDistance = new Vector2(8, -12);
        var ol = vt.gameObject.AddComponent<Outline>(); ol.effectColor = Color.black; ol.effectDistance = new Vector2(6, -6);
        Txt(vs, "Subtitle", "YOU BUGGED OUT!", 64, Yellow, 0, 290, 1920, 90, TextAnchor.UpperCenter);
        var vc = Card(vs, "TimeCard", "ui_card", 560, 420, 800, 330);
        Txt(vc, "Label", "通關時間", 40, Purple, 0, 30, 800, 56, TextAnchor.UpperCenter);
        var timeText = Txt(vc, "Time", "00:00.0", 130, Color.black, 0, 82, 800, 160, TextAnchor.UpperCenter);
        var bestLine = Txt(vc, "Best", "最佳紀錄  00:00.0", 34, Purple, 0, 252, 800, 50, TextAnchor.UpperCenter);
        var tag = Card(vs, "NewRecord", "ui_btn_primary", 1250, 392, 230, 74);
        tag.localEulerAngles = new Vector3(0, 0, -8);
        Txt(tag, "Label", "新紀錄！", 34, Color.white, 0, 0, 230, 64, TextAnchor.MiddleCenter);
        Btn(vs, "RetryButton", "再玩一次", "ui_btn_primary", 560, 800, 390, 120, Color.white, 50, menu.StartGame, true);
        Btn(vs, "HomeButton", "回主選單", "ui_btn_secondary", 970, 800, 390, 120, Color.black, 50, menu.BackToMenu);
        victory.gameObject.AddComponent<MenuAmbience>().crawlers = vCrawlers.ToArray();

        rules.gameObject.SetActive(false);
        victory.gameObject.SetActive(false);
        menu.menuPanel = title.gameObject;
        menu.rulesPanel = rules.gameObject;
        menu.victoryPanel = victory.gameObject;
        menu.victoryTimeText = timeText;
        menu.victoryBestText = bestLine;
        menu.newRecordTag = tag.gameObject;
        menu.bestBadge = badge.gameObject;
        menu.bestBadgeText = bestText;
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), SceneDir + "MainMenu.unity");
    }

    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

    static Sprite Spr(string name)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(UiDir + name + ".png");
        if (s == null) Debug.LogError("LevelBuilder: missing sprite " + name);
        return s;
    }

    // Full-screen panel; children are laid out on a centred 1920x1080 "stage" using Figma coordinates.
    static RectTransform Panel(RectTransform parent, string name)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    static RectTransform Backdrop(RectTransform panel, out Image[] glows, params (Color c, float x, float y, float size, float a)[] glowSpecs)
    {
        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        bg.SetParent(panel, false);
        bg.anchorMin = Vector2.zero; bg.anchorMax = Vector2.one; bg.offsetMin = bg.offsetMax = Vector2.zero;
        bg.GetComponent<Image>().color = Ink;
        var stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
        stage.SetParent(panel, false);
        stage.sizeDelta = new Vector2(1920, 1080);
        var list = new List<Image>();
        foreach (var g in glowSpecs)
        {
            var c = g.c; c.a = g.a;
            var rt = Img(stage, "Glow", Spr("ui_glow"), g.x - g.size / 2, g.y - g.size / 2, g.size, g.size, c);
            list.Add(rt.GetComponent<Image>());
        }
        glows = list.ToArray();
        return stage;
    }

    // Figma-style placement: (x, y) is the top-left corner inside the parent, y grows downwards.
    static void Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x + w / 2, -(y + h / 2)); // centre pivot so rotation/scale match Figma visually
    }

    static RectTransform Img(RectTransform parent, string name, Sprite sprite, float x, float y, float w, float h, Color color)
    {
        var rt = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Place(rt, x, y, w, h);
        var img = rt.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return rt;
    }

    static RectTransform Card(RectTransform parent, string name, string sprite, float x, float y, float w, float h)
    {
        var rt = Img(parent, name, Spr(sprite), x, y, w, h, Color.white);
        rt.GetComponent<Image>().type = Image.Type.Sliced;
        rt.pivot = new Vector2(0, 1); // children use the card's top-left as origin
        rt.anchoredPosition = new Vector2(x, -y);
        return rt;
    }

    static void CardHeader(RectTransform card, string zh, string en)
    {
        Txt(card, "Header", zh, 48, Color.black, 40, 30, 140, 64, TextAnchor.UpperLeft);
        Txt(card, "HeaderEn", en, 30, DeepRed, 160, 44, 320, 44, TextAnchor.UpperLeft);
    }

    static Text Txt(RectTransform parent, string name, string text, int size, Color color, float x, float y, float w, float h, TextAnchor anchor, bool bold = true)
    {
        var rt = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        Place(rt, x, y, w, h);
        var t = rt.GetComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = anchor;
        t.color = color;
        t.lineSpacing = 1.05f;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        return t;
    }

    static void Btn(RectTransform parent, string name, string label, string sprite, float x, float y, float w, float h,
        Color textColor, int size, UnityAction onClick, bool pulse = false)
    {
        var rt = Img(parent, name, Spr(sprite), x, y, w, h, Color.white);
        var img = rt.GetComponent<Image>();
        img.type = Image.Type.Sliced;
        img.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.92f, 0.92f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        button.colors = colors;
        UnityEventTools.AddPersistentListener(button.onClick, onClick);
        rt.gameObject.AddComponent<UIButtonFx>().idlePulse = pulse;
        var t = Txt(rt, "Text", label, size, textColor, 0, 0, w, h - 10, TextAnchor.MiddleCenter);
        t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        t.rectTransform.anchoredPosition = new Vector2(0, 5); // centre on the face, above the 10px shadow
    }
}
