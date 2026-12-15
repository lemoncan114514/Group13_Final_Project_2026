using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public static class WeaponSystemBuilder
{
    const string WeaponDir = "Assets/Prefabs/Player/Weapons/";
    const string PickupDir = "Assets/Prefabs/Loot/";
    const string MatDir = "Assets/Materials/Loot/Materials/";
    const string PlayerPrefabPath = "Assets/Prefabs/Player/Player.prefab";
    const string CrateMaterialPath = "Assets/Materials/Loot/Materials/mp5_box.mat";

    public static WeaponDefinition Bat, Pistol, Mp5;
    public static GameObject BatPickup, PistolPickup, Mp5Pickup, PistolAmmo, SmgAmmo;

    static Material gunmetalM, glowM, woodM, pistolAmmoM, smgAmmoM, stripeM, crateM;

    [MenuItem("Tools/Weapons/Build Weapon System")]
    public static void BuildAll()
    {
        BuildDefinitions();
        BuildPickups();
        SetupPlayerPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log("WeaponSystemBuilder: weapons, pickups and Player prefab are ready");
    }

    public static void BuildDefinitions()
    {
        EnsureFolder(WeaponDir);

        Bat = Definition("W_Bat", def =>
        {
            def.displayName = "Bat";
            def.slot = 1;
            def.kind = PlayerAttack.WeaponType.Melee;
            def.skin = 0;
            def.ammoType = AmmoType.None;
            def.meleeDamage = 10f;
            def.meleeRange = 4f;
            def.meleeAngle = 100f;
            def.meleeCooldown = 1000f;
            def.meleeHeightTolerance = 1.5f;
        });

        Pistol = Definition("W_Pistol", def =>
        {
            def.displayName = "Pistol";
            def.slot = 2;
            def.kind = PlayerAttack.WeaponType.Gun;
            def.skin = 0;
            def.ammoType = AmmoType.Pistol;
            def.rangedDamage = 20f;
            def.rangedRange = 30f;
            def.rangedIsAuto = false;
            def.rangedCooldown = 200f;
            def.magazineSize = 12;
            def.reloadTime = 1500f;
        });

        Mp5 = Definition("W_MP5", def =>
        {
            def.displayName = "MP5";
            def.slot = 3;
            def.kind = PlayerAttack.WeaponType.Gun;
            def.skin = 1;
            def.ammoType = AmmoType.SMG;
            def.rangedDamage = 10f;
            def.rangedRange = 50f;
            def.rangedIsAuto = true;
            def.rangedCooldown = 100f;
            def.magazineSize = 30;
            def.reloadTime = 1500f;
        });
    }

    static WeaponDefinition Definition(string name, Action<WeaponDefinition> setup)
    {
        string path = WeaponDir + name + ".asset";
        var def = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);

        if (def == null)
        {
            def = ScriptableObject.CreateInstance<WeaponDefinition>();
            setup(def);
            AssetDatabase.CreateAsset(def, path);
        }

        return def;
    }

    public static void BuildPickups()
    {
        if (Bat == null || Pistol == null || Mp5 == null)
            BuildDefinitions();

        EnsureFolder(PickupDir);
        EnsureFolder(MatDir);
        MakeMaterials();

        BatPickup = SavePickup(WeaponRoot("Pickup_Bat", Bat, 0), "Pickup_Bat", visual =>
        {
            var handle = Shape(PrimitiveType.Cylinder, "Handle", visual, new Vector3(0, -0.25f, 0),
                new Vector3(0.07f, 0.2f, 0.07f), gunmetalM);
            handle.localRotation = Quaternion.identity;
            Shape(PrimitiveType.Cylinder, "Barrel", visual, new Vector3(0, 0.2f, 0),
                new Vector3(0.12f, 0.32f, 0.12f), woodM);
            visual.localRotation = Quaternion.Euler(0, 0, 35f);
        });

        PistolPickup = SavePickup(WeaponRoot("Pickup_Pistol", Pistol, 30), "Pickup_Pistol", visual =>
        {
            Shape(PrimitiveType.Cube, "Slide", visual, new Vector3(0.05f, 0.08f, 0),
                new Vector3(0.5f, 0.14f, 0.12f), gunmetalM);
            var grip = Shape(PrimitiveType.Cube, "Grip", visual, new Vector3(-0.12f, -0.1f, 0),
                new Vector3(0.13f, 0.28f, 0.1f), gunmetalM);
            grip.localRotation = Quaternion.Euler(0, 0, -12f);
        });

        Mp5Pickup = SavePickup(WeaponRoot("Pickup_MP5", Mp5, 60), "Pickup_MP5", visual =>
        {
            Shape(PrimitiveType.Cube, "Crate", visual, Vector3.zero, new Vector3(0.75f, 0.45f, 0.45f), crateM);
            Shape(PrimitiveType.Cube, "Barrel", visual, new Vector3(0.25f, 0.3f, 0),
                new Vector3(0.6f, 0.1f, 0.1f), gunmetalM);
        });

        PistolAmmo = SavePickup(AmmoRoot("Ammo_Pistol", AmmoType.Pistol, 24), "Ammo_Pistol", visual =>
        {
            Shape(PrimitiveType.Cube, "Box", visual, Vector3.zero, new Vector3(0.45f, 0.28f, 0.3f), pistolAmmoM);
            Shape(PrimitiveType.Cube, "Stripe", visual, new Vector3(0, 0, 0.152f),
                new Vector3(0.46f, 0.08f, 0.01f), stripeM);
        });

        SmgAmmo = SavePickup(AmmoRoot("Ammo_SMG", AmmoType.SMG, 60), "Ammo_SMG", visual =>
        {
            Shape(PrimitiveType.Cube, "Box", visual, Vector3.zero, new Vector3(0.6f, 0.32f, 0.34f), smgAmmoM);
            Shape(PrimitiveType.Cube, "Stripe", visual, new Vector3(0, 0, 0.172f),
                new Vector3(0.61f, 0.08f, 0.01f), stripeM);
        });
    }

    static GameObject WeaponRoot(string name, WeaponDefinition def, int bonusAmmo)
    {
        var root = PickupRoot(name);
        var pickup = root.AddComponent<WeaponPickup>();
        pickup.weapon = def;
        pickup.bonusReserveAmmo = bonusAmmo;
        pickup.visual = root.transform.Find("Visual");
        return root;
    }

    static GameObject AmmoRoot(string name, AmmoType type, int amount)
    {
        var root = PickupRoot(name);
        var pickup = root.AddComponent<AmmoPickup>();
        pickup.ammoType = type;
        pickup.amount = amount;
        pickup.visual = root.transform.Find("Visual");
        return root;
    }

    static GameObject PickupRoot(string name)
    {
        var root = new GameObject(name);
        root.tag = "Pickable_Item";

        var trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.9f;
        trigger.center = new Vector3(0, 0.6f, 0);
        root.AddComponent<Rigidbody>().isKinematic = true;

        var visual = new GameObject("Visual").transform;
        visual.SetParent(root.transform, false);
        visual.localPosition = new Vector3(0, 0.65f, 0);

        Shape(PrimitiveType.Cylinder, "GlowPad", root.transform, new Vector3(0, 0.02f, 0),
            new Vector3(0.9f, 0.01f, 0.9f), glowM);

        return root;
    }

    static GameObject SavePickup(GameObject root, string name, Action<Transform> buildVisual)
    {
        buildVisual(root.transform.Find("Visual"));

        int layer = LayerMask.NameToLayer("Pickable_Item");
        if (layer >= 0)
            SetLayerRecursive(root, layer);

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PickupDir + name + ".prefab");
        UnityEngine.Object.DestroyImmediate(root);
        return prefab;
    }

    static Transform Shape(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go.transform;
    }

    static void MakeMaterials()
    {
        gunmetalM = Mat("M_Gunmetal", new Color(0.22f, 0.24f, 0.28f), null, 0.6f);
        glowM = Mat("M_PickupGlow", new Color(0.35f, 0.75f, 1f), new Color(0.2f, 0.55f, 1.2f), 0.2f);
        woodM = Mat("M_BatWood", new Color(0.72f, 0.5f, 0.28f), null, 0.3f);
        pistolAmmoM = Mat("M_AmmoPistol", new Color(0.98f, 0.8f, 0.15f), new Color(0.25f, 0.18f, 0f), 0.3f);
        smgAmmoM = Mat("M_AmmoSMG", new Color(1f, 0.48f, 0.1f), new Color(0.3f, 0.1f, 0f), 0.3f);
        stripeM = Mat("M_AmmoStripe", new Color(0.1f, 0.08f, 0.12f), null, 0.2f);
        crateM = AssetDatabase.LoadAssetAtPath<Material>(CrateMaterialPath);

        if (crateM == null)
            crateM = Mat("M_WeaponCrate", new Color(0.35f, 0.4f, 0.3f), null, 0.2f);
    }

    static Material Mat(string name, Color color, Color? emission, float smoothness)
    {
        string path = MatDir + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);

        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }

        m.color = color;
        m.SetFloat("_Glossiness", smoothness);

        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    public static void SetupPlayerPrefab()
    {
        if (Bat == null || Pistol == null)
            BuildDefinitions();

        GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);

        try
        {
            var inventory = root.GetComponent<WeaponInventory>();
            if (inventory == null)
                inventory = root.AddComponent<WeaponInventory>();

            inventory.startingWeapons = new[] { Bat, Pistol };
            inventory.startingSlot = 2;
            inventory.startingAmmo = new[] { new WeaponInventory.AmmoAmount(AmmoType.Pistol, 60) };
            inventory.maxAmmo = new[]
            {
                new WeaponInventory.AmmoAmount(AmmoType.Pistol, 150),
                new WeaponInventory.AmmoAmount(AmmoType.SMG, 300),
                new WeaponInventory.AmmoAmount(AmmoType.Shell, 40),
                new WeaponInventory.AmmoAmount(AmmoType.Rifle, 90),
            };

            var input = root.GetComponent<PlayerInput>();
            if (input != null)
                WireInput(input, inventory);
            else
                Debug.LogWarning("WeaponSystemBuilder: Player prefab has no PlayerInput; wire OnSelectWeapon / OnScrollWeapon by hand.");

            var ui = root.GetComponentInChildren<PlayerUI>(true);
            if (ui != null && ui.UIWeaponText == null && ui.UIAmmoText != null)
                ui.UIWeaponText = MakeWeaponLabel(ui.UIAmmoText);

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }
    }

    static void WireInput(PlayerInput input, WeaponInventory inventory)
    {
        InputActionAsset asset = input.actions;
        if (asset == null)
            return;

        InputAction select = asset.FindAction("Player/SelectWeapon");
        InputAction scroll = asset.FindAction("Player/ScrollWeapon");

        if (select == null || scroll == null)
        {
            Debug.LogWarning("WeaponSystemBuilder: SelectWeapon / ScrollWeapon actions are missing from " + asset.name);
            return;
        }

        var events = new List<PlayerInput.ActionEvent>(input.actionEvents);

        foreach (PlayerInput.ActionEvent evt in events)
        {
            for (int i = evt.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                string method = evt.GetPersistentMethodName(i);
                bool stale = method == "OnSelectMelee" || method == "OnSelectRanged";

                if (stale || evt.GetPersistentTarget(i) == inventory)
                    UnityEventTools.RemovePersistentListener(evt, i);
            }
        }

        Bind(events, select, inventory.OnSelectWeapon);
        Bind(events, scroll, inventory.OnScrollWeapon);

        input.actionEvents = events.ToArray();
        EditorUtility.SetDirty(input);
    }

    static void Bind(List<PlayerInput.ActionEvent> events, InputAction action,
        UnityAction<InputAction.CallbackContext> call)
    {
        PlayerInput.ActionEvent target = events.Find(e => SameId(e.actionId, action.id));

        if (target == null)
        {
            target = new PlayerInput.ActionEvent(action);
            events.Add(target);
        }

        UnityEventTools.AddPersistentListener(target, call);
    }

    static bool SameId(string text, Guid id)
    {
        return Guid.TryParse(text, out Guid parsed) && parsed == id;
    }

    static TMP_Text MakeWeaponLabel(TMP_Text ammoText)
    {
        var copy = UnityEngine.Object.Instantiate(ammoText.gameObject, ammoText.transform.parent);
        copy.name = "UIWeaponText";

        var rect = (RectTransform)copy.transform;
        rect.anchoredPosition += new Vector2(0, Mathf.Max(30f, rect.rect.height) + 6f);

        var label = copy.GetComponent<TMP_Text>();
        label.text = string.Empty;
        label.fontSize = Mathf.Max(14f, ammoText.fontSize * 0.6f);
        return label;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;

        foreach (Transform child in go.transform)
            SetLayerRecursive(child.gameObject, layer);
    }

    static void EnsureFolder(string path)
    {
        path = path.TrimEnd('/');

        if (AssetDatabase.IsValidFolder(path))
            return;

        int slash = path.LastIndexOf('/');
        string parent = path.Substring(0, slash);
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, path.Substring(slash + 1));
    }
}
