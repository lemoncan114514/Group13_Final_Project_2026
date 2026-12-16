using FinalDemo.Enemies;
using FinalDemo.VFX;
using UnityEditor;
using UnityEngine;

public static class ParticleEffectBuilder
{
    const string MatDir = "Assets/Materials/VFX";
    const string PrefabDir = "Assets/Prefabs/VFX";
    const string EnemyPrefabDir = "Assets/Prefabs/Enemies";
    const string HitPath = PrefabDir + "/VFX_EnemyHit.prefab";
    const string DeathPath = PrefabDir + "/VFX_EnemyDeath.prefab";
    const string FirePath = PrefabDir + "/VFX_Fire.prefab";
    const string SmokePath = PrefabDir + "/VFX_Smoke.prefab";

    static Material pixelMat;
    static Material glowMat;

    [MenuItem("Tools/VFX/Build Particle Prefabs")]
    public static void BuildAll()
    {
        EnsureFolder("Assets/Materials", "VFX");
        EnsureFolder("Assets/Prefabs", "VFX");

        pixelMat = MakeMaterial("VFX_PixelSquare", "Sprites/Default", null);
        glowMat = MakeMaterial(
            "VFX_PixelSquareGlow",
            "Legacy Shaders/Particles/Additive",
            "Sprites/Default"
        );

        Save(BuildEnemyHit(), HitPath);
        Save(BuildEnemyDeath(), DeathPath);
        Save(BuildFire(), FirePath);
        Save(BuildSmoke(), SmokePath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[ParticleEffectBuilder] Particle prefabs built in " + PrefabDir);
    }

    [MenuItem("Tools/VFX/Attach Hit VFX To Enemy Prefabs")]
    public static void AttachToEnemies()
    {
        ParticleSystem hit = AssetDatabase.LoadAssetAtPath<ParticleSystem>(HitPath);
        ParticleSystem death = AssetDatabase.LoadAssetAtPath<ParticleSystem>(DeathPath);
        if (hit == null || death == null)
        {
            BuildAll();
            hit = AssetDatabase.LoadAssetAtPath<ParticleSystem>(HitPath);
            death = AssetDatabase.LoadAssetAtPath<ParticleSystem>(DeathPath);
        }

        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { EnemyPrefabDir }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);

            if (root.GetComponent<EnemyBase>() != null)
            {
                EnemyHitVFX vfx = root.GetComponent<EnemyHitVFX>();
                if (vfx == null)
                    vfx = root.AddComponent<EnemyHitVFX>();

                SerializedObject so = new SerializedObject(vfx);
                so.FindProperty("hitEffectPrefab").objectReferenceValue = hit;
                so.FindProperty("deathEffectPrefab").objectReferenceValue = death;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
                count++;
            }

            PrefabUtility.UnloadPrefabContents(root);
        }

        Debug.Log("[ParticleEffectBuilder] EnemyHitVFX attached to " + count + " enemy prefabs.");
    }

    static GameObject BuildEnemyHit()
    {
        ParticleSystem ps = CreateSystem("VFX_EnemyHit", null, pixelMat);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.15f, 0.1f),
            new Color(1f, 0.85f, 0.6f)
        );
        main.gravityModifier = 1.5f;
        main.maxParticles = 50;
        main.stopAction = ParticleSystemStopAction.Destroy;

        SetBurst(ps, 12, 18);
        SetSphere(ps, 0.1f);
        SetSizeOverLifetime(ps, 1f, 0f);
        SetColorOverLifetime(ps, FadeOut(0.6f, 1f), false);

        AddFlash(ps.transform, 0.5f);
        return ps.gameObject;
    }

    static GameObject BuildEnemyDeath()
    {
        ParticleSystem ps = CreateSystem("VFX_EnemyDeath", null, pixelMat);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.2f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.55f, 0.05f, 0.05f),
            new Color(1f, 0.25f, 0.15f)
        );
        main.gravityModifier = 2.5f;
        main.maxParticles = 80;
        main.stopAction = ParticleSystemStopAction.Destroy;

        SetBurst(ps, 30, 40);
        SetSphere(ps, 0.25f);
        SetSizeOverLifetime(ps, 1f, 0.3f);
        SetColorOverLifetime(ps, FadeOut(0.7f, 1f), false);

        ParticleSystem.CollisionModule collision = ps.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision3D;
        collision.bounce = 0.3f;
        collision.dampen = 0.4f;

        AddFlash(ps.transform, 0.9f);

        ParticleSystem smoke = CreateSystem("Smoke", ps.transform, pixelMat);
        ParticleSystem.MainModule smokeMain = smoke.main;
        smokeMain.duration = 0.5f;
        smokeMain.loop = false;
        smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
        smokeMain.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.5f);
        smokeMain.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        smokeMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.35f, 0.35f, 0.35f),
            new Color(0.55f, 0.55f, 0.55f)
        );
        smokeMain.gravityModifier = -0.2f;
        SetBurst(smoke, 8, 10);
        SetSphere(smoke, 0.3f);
        SetSizeOverLifetime(smoke, 0.6f, 1.3f);
        SetColorOverLifetime(smoke, FadeOut(0f, 0.8f), false);

        return ps.gameObject;
    }

    static GameObject BuildFire()
    {
        ParticleSystem ps = CreateSystem("VFX_Fire", null, glowMat);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.22f);
        main.startColor = Color.white;
        main.maxParticles = 120;

        SetRate(ps, 40f);
        SetUpCone(ps, 8f, 0.25f);
        SetSizeOverLifetime(ps, 1f, 0.2f);
        SetColorOverLifetime(
            ps,
            Grad(
                (0.2f, new Color(1f, 0.95f, 0.5f, 1f)),
                (0.45f, new Color(1f, 0.6f, 0.1f, 1f)),
                (0.7f, new Color(0.9f, 0.2f, 0.05f, 1f)),
                (0.9f, new Color(0.35f, 0.06f, 0.02f, 0.7f)),
                (1f, new Color(0.2f, 0.05f, 0.02f, 0f))
            ),
            true
        );
        SetNoise(ps, 0.4f, 1.5f);

        ParticleSystem embers = CreateSystem("Embers", ps.transform, glowMat);
        ParticleSystem.MainModule emberMain = embers.main;
        emberMain.duration = 1f;
        emberMain.loop = true;
        emberMain.prewarm = true;
        emberMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.5f);
        emberMain.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
        emberMain.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.07f);
        emberMain.startColor = new ParticleSystem.MinMaxGradient(
            new Color(1f, 0.8f, 0.3f),
            new Color(1f, 0.45f, 0.1f)
        );
        emberMain.gravityModifier = -0.1f;
        emberMain.maxParticles = 30;
        SetRate(embers, 6f);
        SetUpCone(embers, 20f, 0.2f);
        SetColorOverLifetime(embers, FadeOut(0.5f, 1f), false);
        SetNoise(embers, 0.8f, 1f);

        ParticleSystem smoke = CreateSystem("Smoke", ps.transform, pixelMat);
        ParticleSystem.MainModule smokeMain = smoke.main;
        smokeMain.duration = 1f;
        smokeMain.loop = true;
        smokeMain.prewarm = true;
        smokeMain.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
        smokeMain.startSpeed = new ParticleSystem.MinMaxCurve(0.8f, 1.2f);
        smokeMain.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.35f);
        smokeMain.startColor = new Color(0.2f, 0.2f, 0.2f);
        smokeMain.maxParticles = 30;
        SetRate(smoke, 5f);
        smoke.transform.localPosition = new Vector3(0f, 0.6f, 0f);
        SetUpCone(smoke, 10f, 0.2f);
        SetSizeOverLifetime(smoke, 0.5f, 1.2f);
        SetColorOverLifetime(smoke, FadeInOut(0.5f), false);
        SetNoise(smoke, 0.3f, 0.8f);

        GameObject lightGo = new GameObject("FireLight");
        lightGo.transform.SetParent(ps.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        Light light = lightGo.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.55f, 0.2f);
        light.range = 4f;
        light.intensity = 1.5f;
        light.shadows = LightShadows.None;

        return ps.gameObject;
    }

    static GameObject BuildSmoke()
    {
        ParticleSystem ps = CreateSystem("VFX_Smoke", null, pixelMat);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startColor = new ParticleSystem.MinMaxGradient(
            new Color(0.78f, 0.78f, 0.78f),
            new Color(0.5f, 0.5f, 0.53f)
        );
        main.gravityModifier = -0.05f;
        main.maxParticles = 250;
        main.stopAction = ParticleSystemStopAction.Destroy;

        SetRate(ps, 14f);
        SetBurst(ps, 30, 40);
        SetSphere(ps, 0.6f);
        SetSizeOverLifetime(ps, 0.6f, 1.4f);
        SetColorOverLifetime(ps, FadeInOut(0.85f), false);
        SetNoise(ps, 0.2f, 0.4f);

        ParticleSystem.LimitVelocityOverLifetimeModule limit = ps.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 0.15f;
        limit.dampen = 0.08f;

        return ps.gameObject;
    }

    static void AddFlash(Transform parent, float size)
    {
        ParticleSystem flash = CreateSystem("Flash", parent, glowMat);
        ParticleSystem.MainModule main = flash.main;
        main.duration = 0.1f;
        main.loop = false;
        main.startLifetime = 0.08f;
        main.startSpeed = 0f;
        main.startSize = size;
        main.startColor = Color.white;
        main.maxParticles = 1;
        SetBurst(flash, 1, 1);
        ParticleSystem.ShapeModule shape = flash.shape;
        shape.enabled = false;
    }

    static ParticleSystem CreateSystem(string name, Transform parent, Material mat)
    {
        GameObject go = new GameObject(name);
        if (parent != null)
            go.transform.SetParent(parent, false);

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = ps.main;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Hierarchy;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        return ps;
    }

    static void SetRate(ParticleSystem ps, float rate)
    {
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = rate;
    }

    static void SetBurst(ParticleSystem ps, short min, short max)
    {
        ParticleSystem.EmissionModule emission = ps.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, min, max) });
    }

    static void SetSphere(ParticleSystem ps, float radius)
    {
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = radius;
    }

    static void SetUpCone(ParticleSystem ps, float angle, float radius)
    {
        ParticleSystem.ShapeModule shape = ps.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = angle;
        shape.radius = radius;
        shape.rotation = new Vector3(-90f, 0f, 0f);
    }

    static void SetSizeOverLifetime(ParticleSystem ps, float from, float to)
    {
        ParticleSystem.SizeOverLifetimeModule size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, from, 1f, to));
    }

    static void SetColorOverLifetime(ParticleSystem ps, Gradient gradient, bool stepped)
    {
        if (stepped)
            gradient.mode = GradientMode.Fixed;

        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        col.color = new ParticleSystem.MinMaxGradient(gradient);
    }

    static void SetNoise(ParticleSystem ps, float strength, float frequency)
    {
        ParticleSystem.NoiseModule noise = ps.noise;
        noise.enabled = true;
        noise.strength = strength;
        noise.frequency = frequency;
    }

    static Gradient FadeOut(float holdUntil, float startAlpha)
    {
        return Grad(
            (0f, new Color(1f, 1f, 1f, startAlpha)),
            (holdUntil, new Color(1f, 1f, 1f, startAlpha)),
            (1f, new Color(1f, 1f, 1f, 0f))
        );
    }

    static Gradient FadeInOut(float peakAlpha)
    {
        return Grad(
            (0f, new Color(1f, 1f, 1f, 0f)),
            (0.1f, new Color(1f, 1f, 1f, peakAlpha)),
            (0.7f, new Color(1f, 1f, 1f, peakAlpha)),
            (1f, new Color(1f, 1f, 1f, 0f))
        );
    }

    static Gradient Grad(params (float time, Color color)[] keys)
    {
        GradientColorKey[] colorKeys = new GradientColorKey[keys.Length];
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[keys.Length];
        for (int i = 0; i < keys.Length; i++)
        {
            colorKeys[i] = new GradientColorKey(keys[i].color, keys[i].time);
            alphaKeys[i] = new GradientAlphaKey(keys[i].color.a, keys[i].time);
        }

        Gradient gradient = new Gradient();
        gradient.SetKeys(colorKeys, alphaKeys);
        return gradient;
    }

    static Material MakeMaterial(string name, string shaderName, string fallbackShader)
    {
        Shader shader = Shader.Find(shaderName);
        if (shader == null && fallbackShader != null)
            shader = Shader.Find(fallbackShader);

        string path = MatDir + "/" + name + ".mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        else
        {
            mat.shader = shader;
        }

        mat.mainTexture = null;
        EditorUtility.SetDirty(mat);
        return mat;
    }

    static void Save(GameObject go, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(go, path);
        Object.DestroyImmediate(go);
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name))
            AssetDatabase.CreateFolder(parent, name);
    }
}
