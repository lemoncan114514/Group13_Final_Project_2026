#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 匯入後在 Unity Editor 自動生成兩個原生 ParticleSystem Prefab：
/// 受擊：VFX_FlyingHit_BrownBlocks
/// 死亡：VFX_FlyingDeath_BrownExplosion
///
/// 生成出來的 Prefab 根物件就有 ParticleSystem，
/// 能直接拖入現有 FlyingEnemyVFX 的 ParticleSystem 型別欄位。
/// 不需 Play Mode、不依賴任何第三方套件。
/// </summary>
public static class BlockyBrownVFXGenerator
{
    private const string BaseDir = "Assets/VFX/BlockyBrown";
    private const string MaterialDir = BaseDir + "/Materials";
    private const string PrefabDir = BaseDir + "/Prefabs";
    private const string HitPath = PrefabDir + "/VFX_FlyingHit_BrownBlocks.prefab";
    private const string DeathPath = PrefabDir + "/VFX_FlyingDeath_BrownExplosion.prefab";
    private const string CubePath = BaseDir + "/BlockyParticleCube.asset";

    [InitializeOnLoadMethod]
    private static void QueueInitialGeneration()
    {
        EditorApplication.delayCall -= GenerateWhenReady;
        EditorApplication.delayCall += GenerateWhenReady;
    }

    private static void GenerateWhenReady()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall -= GenerateWhenReady;
            EditorApplication.delayCall += GenerateWhenReady;
            return;
        }
        if (AssetDatabase.LoadAssetAtPath<GameObject>(HitPath) != null &&
            AssetDatabase.LoadAssetAtPath<GameObject>(DeathPath) != null)
            return;

        CreatePrefabs(false);
    }

    [MenuItem("Tools/蟲出清大/重新產生方塊棕色爆炸粒子")]
    private static void RegenerateFromMenu()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("粒子生成", "請先離開 Play Mode 再重新生成。", "確定");
            return;
        }
        if (EditorUtility.DisplayDialog("重新生成粒子效果", "將覆蓋這套工具產生的兩個 Prefab 的粒子參數，確定嗎？", "產生", "取消"))
        {
            CreatePrefabs(true);
            EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<GameObject>(DeathPath));
        }
    }

    private static void CreatePrefabs(bool overwrite)
    {
        EnsureFolder("Assets", "VFX");
        EnsureFolder("Assets/VFX", "BlockyBrown");
        EnsureFolder(BaseDir, "Materials");
        EnsureFolder(BaseDir, "Prefabs");

        Mesh cube = GetOrCreateCubeMesh();
        Material chunkMat = GetOrCreateMaterial(MaterialDir + "/Mat_BrownChunks.mat", Color.white);
        Material smokeMat = GetOrCreateMaterial(MaterialDir + "/Mat_SquareSmoke.mat", Color.white);
        Material dustMat = GetOrCreateMaterial(MaterialDir + "/Mat_BrownDust.mat", Color.white);

        if (overwrite || AssetDatabase.LoadAssetAtPath<GameObject>(HitPath) == null)
            CreateOne(HitPath, false, cube, chunkMat, smokeMat, dustMat);
        if (overwrite || AssetDatabase.LoadAssetAtPath<GameObject>(DeathPath) == null)
            CreateOne(DeathPath, true, cube, chunkMat, smokeMat, dustMat);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BlockyBrownVFX] 已生成兩個原生 ParticleSystem Prefab：" + HitPath + " 、 " + DeathPath);
    }

    private static void CreateOne(string path, bool isDeath, Mesh cube,
        Material chunks, Material smokeMaterial, Material dustMaterial)
    {
        string name = isDeath ? "VFX_FlyingDeath_BrownExplosion" : "VFX_FlyingHit_BrownBlocks";
        GameObject root = new GameObject(name);
        try
        {
            // 根粒子＝棕色 3D 立方體爆散。這一層本身就是 ParticleSystem，
            // 可以直接用在 FlyingEnemyVFX 的 ParticleSystem Prefab 欄位。
            ParticleSystem chunkPS = root.AddComponent<ParticleSystem>();
            ConfigureBase(chunkPS, isDeath ? 1.7f : 1.1f, isDeath ? 100 : 40);
            var chunkMain = chunkPS.main;
            chunkMain.startLifetime = isDeath
                ? new ParticleSystem.MinMaxCurve(0.75f, 1.35f)
                : new ParticleSystem.MinMaxCurve(0.35f, 0.65f);
            chunkMain.startSpeed = isDeath
                ? new ParticleSystem.MinMaxCurve(3f, 7.5f)
                : new ParticleSystem.MinMaxCurve(1.8f, 3.8f);
            chunkMain.startSize = isDeath
                ? new ParticleSystem.MinMaxCurve(0.09f, 0.24f)
                : new ParticleSystem.MinMaxCurve(0.045f, 0.14f);
            chunkMain.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.29f, 0.12f, 0.055f, 1f),
                new Color(0.69f, 0.34f, 0.11f, 1f));
            chunkMain.gravityModifier = isDeath ? 1.0f : 0.65f;
            chunkMain.startRotation3D = true;
            chunkMain.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            chunkMain.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            chunkMain.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            ConfigureBurst(chunkPS, isDeath ? 55 : 14, isDeath ? 0.22f : 0.12f);
            ConfigureSizeOverLife(chunkPS, 0.85f, 1f, 0.2f);
            ConfigureAlphaOverLife(chunkPS, 1f, 1f, 0f);
            var chunkRotation = chunkPS.rotationOverLifetime;
            chunkRotation.enabled = true;
            chunkRotation.x = new ParticleSystem.MinMaxCurve(-4f, 4f);
            chunkRotation.y = new ParticleSystem.MinMaxCurve(-5f, 5f);
            chunkRotation.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

            var chunkRenderer = root.GetComponent<ParticleSystemRenderer>();
            chunkRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            chunkRenderer.mesh = cube;
            chunkRenderer.sharedMaterial = chunks;

            // 子粒子 A：透明方形煙塊，逐漸上升、膨脹、淡出。
            ParticleSystem smokePS = CreateChild(root, "SquareSmoke");
            ConfigureBase(smokePS, isDeath ? 1.9f : 1.15f, isDeath ? 85 : 30);
            var sm = smokePS.main;
            sm.startLifetime = isDeath
                ? new ParticleSystem.MinMaxCurve(0.85f, 1.6f)
                : new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            sm.startSpeed = isDeath
                ? new ParticleSystem.MinMaxCurve(0.35f, 1.1f)
                : new ParticleSystem.MinMaxCurve(0.1f, 0.55f);
            sm.startSize = isDeath
                ? new ParticleSystem.MinMaxCurve(0.18f, 0.48f)
                : new ParticleSystem.MinMaxCurve(0.10f, 0.25f);
            sm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.23f, 0.20f, 0.18f, 0.42f),
                new Color(0.49f, 0.40f, 0.31f, 0.58f));
            sm.gravityModifier = -0.045f;
            sm.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            ConfigureBurst(smokePS, isDeath ? 30 : 9, isDeath ? 0.35f : 0.11f);
            ConfigureSizeOverLife(smokePS, 0.35f, 1.3f, 2.0f);
            ConfigureAlphaOverLife(smokePS, 0f, 0.85f, 0f);
            var smokeVelocity = smokePS.velocityOverLifetime;
            smokeVelocity.enabled = true;
            smokeVelocity.space = ParticleSystemSimulationSpace.World;
            smokeVelocity.y = new ParticleSystem.MinMaxCurve(0.35f, 1.0f);
            var smokeNoise = smokePS.noise;
            smokeNoise.enabled = true;
            smokeNoise.strength = new ParticleSystem.MinMaxCurve(0.10f, 0.30f);
            smokeNoise.frequency = 0.45f;
            var smokeRenderer = smokePS.GetComponent<ParticleSystemRenderer>();
            smokeRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            smokeRenderer.sharedMaterial = smokeMaterial;

            // 子粒子 B：低速灰褐色塵土方塊，製造爆開的重量感。
            ParticleSystem dustPS = CreateChild(root, "BrownDust");
            ConfigureBase(dustPS, isDeath ? 1.2f : 0.75f, isDeath ? 70 : 25);
            var dm = dustPS.main;
            dm.startLifetime = isDeath
                ? new ParticleSystem.MinMaxCurve(0.4f, 0.95f)
                : new ParticleSystem.MinMaxCurve(0.22f, 0.46f);
            dm.startSpeed = isDeath
                ? new ParticleSystem.MinMaxCurve(2.0f, 4.3f)
                : new ParticleSystem.MinMaxCurve(0.85f, 1.9f);
            dm.startSize = isDeath
                ? new ParticleSystem.MinMaxCurve(0.07f, 0.20f)
                : new ParticleSystem.MinMaxCurve(0.035f, 0.085f);
            dm.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.28f, 0.20f, 0.13f, 0.85f),
                new Color(0.58f, 0.40f, 0.24f, 0.9f));
            dm.gravityModifier = isDeath ? 0.55f : 0.35f;
            ConfigureBurst(dustPS, isDeath ? 24 : 7, isDeath ? 0.16f : 0.08f);
            ConfigureSizeOverLife(dustPS, 1f, 1.0f, 0f);
            ConfigureAlphaOverLife(dustPS, 1f, 0.65f, 0f);
            var dustRenderer = dustPS.GetComponent<ParticleSystemRenderer>();
            dustRenderer.renderMode = ParticleSystemRenderMode.Mesh;
            dustRenderer.mesh = cube;
            dustRenderer.sharedMaterial = dustMaterial;

            // 重點：根物件與子物件必須都為非 Looping，讓舊的 FlyingEnemyVFX
            // 可以自行於 3/5 秒後清理整份效果。
            chunkPS.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            Object.DestroyImmediate(root);
        }
    }

    private static void ConfigureBase(ParticleSystem ps, float duration, int maxCount)
    {
        var main = ps.main;
        main.duration = duration;
        main.loop = false;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxCount;
        main.stopAction = ParticleSystemStopAction.None;
        var emission = ps.emission;
        emission.enabled = true;
        emission.rateOverTime = 0f;
        var shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.14f;
    }

    private static void ConfigureBurst(ParticleSystem ps, int count, float radius)
    {
        var emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 0, 32767)) });
        var shape = ps.shape;
        shape.radius = radius;
    }

    private static void ConfigureSizeOverLife(ParticleSystem ps, float first, float middle, float last)
    {
        var mod = ps.sizeOverLifetime;
        mod.enabled = true;
        mod.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
            new Keyframe(0f, first),
            new Keyframe(0.35f, middle),
            new Keyframe(1f, last)));
    }

    private static void ConfigureAlphaOverLife(ParticleSystem ps, float start, float middle, float end)
    {
        var mod = ps.colorOverLifetime;
        mod.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] {
                new GradientAlphaKey(start, 0f),
                new GradientAlphaKey(middle, 0.26f),
                new GradientAlphaKey(end, 1f)
            });
        mod.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    private static ParticleSystem CreateChild(GameObject root, string name)
    {
        GameObject child = new GameObject(name);
        child.transform.SetParent(root.transform, false);
        return child.AddComponent<ParticleSystem>();
    }

    private static Material GetOrCreateMaterial(string path, Color tint)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        // 原專案使用 Built-in RP；也支援使用者日後改用 URP。
        bool srp = GraphicsSettings.currentRenderPipeline != null;
        string[] shaderNames = srp
            ? new[] { "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Legacy Shaders/Particles/Alpha Blended", "Sprites/Default" }
            : new[] { "Particles/Standard Unlit", "Legacy Shaders/Particles/Alpha Blended", "Sprites/Default", "Universal Render Pipeline/Particles/Unlit" };
        Shader shader = null;
        foreach (string name in shaderNames)
        {
            shader = Shader.Find(name);
            if (shader != null) break;
        }
        if (shader == null) shader = Shader.Find("Unlit/Transparent");
        if (shader == null) shader = Shader.Find("Standard");
        if (shader == null)
            throw new System.InvalidOperationException("無法找到 Particle Shader，請檢查 Unity Render Pipeline。");

        Material mat = new Material(shader);
        mat.name = System.IO.Path.GetFileNameWithoutExtension(path);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
        if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
        if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
        if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 2f);
        if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
        if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.EnableKeyword("_ALPHABLEND_ON");
        mat.renderQueue = (int)RenderQueue.Transparent;
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static Mesh GetOrCreateCubeMesh()
    {
        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(CubePath);
        if (existing != null) return existing;
        var verts = new List<Vector3>(24);
        var uvs = new List<Vector2>(24);
        var tris = new List<int>(36);
        AddFace(verts, uvs, tris, new Vector3(-.5f, -.5f, .5f), new Vector3(.5f, -.5f, .5f), new Vector3(.5f, .5f, .5f), new Vector3(-.5f, .5f, .5f));
        AddFace(verts, uvs, tris, new Vector3(.5f, -.5f, -.5f), new Vector3(-.5f, -.5f, -.5f), new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f));
        AddFace(verts, uvs, tris, new Vector3(-.5f, -.5f, -.5f), new Vector3(-.5f, -.5f, .5f), new Vector3(-.5f, .5f, .5f), new Vector3(-.5f, .5f, -.5f));
        AddFace(verts, uvs, tris, new Vector3(.5f, -.5f, .5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, .5f, -.5f), new Vector3(.5f, .5f, .5f));
        AddFace(verts, uvs, tris, new Vector3(-.5f, .5f, .5f), new Vector3(.5f, .5f, .5f), new Vector3(.5f, .5f, -.5f), new Vector3(-.5f, .5f, -.5f));
        AddFace(verts, uvs, tris, new Vector3(-.5f, -.5f, -.5f), new Vector3(.5f, -.5f, -.5f), new Vector3(.5f, -.5f, .5f), new Vector3(-.5f, -.5f, .5f));
        Mesh mesh = new Mesh { name = "BlockyParticleCube" };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        AssetDatabase.CreateAsset(mesh, CubePath);
        return mesh;
    }

    private static void AddFace(List<Vector3> verts, List<Vector2> uv, List<int> tri,
        Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int start = verts.Count;
        verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
        uv.Add(new Vector2(0f, 0f)); uv.Add(new Vector2(1f, 0f));
        uv.Add(new Vector2(1f, 1f)); uv.Add(new Vector2(0f, 1f));
        tri.Add(start); tri.Add(start + 1); tri.Add(start + 2);
        tri.Add(start); tri.Add(start + 2); tri.Add(start + 3);
    }

    private static void EnsureFolder(string parent, string name)
    {
        string path = parent + "/" + name;
        if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, name);
    }
}
#endif
