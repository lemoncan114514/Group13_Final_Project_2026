using UnityEditor;
using UnityEngine;

// Unity Editor only. The generated objects are real prefabs, not screenshots.
public static class CreateSevenWeaponPrefabs
{
  private const string Root = "Assets/FPS7Weapons";

  [MenuItem("Tools/BugOutbreak/7 Weapons/Create Data and Pickups")]
  public static void Generate()
  {
    EnsureFolder("Assets", "FPS7Weapons");
    EnsureFolder(Root, "Data");
    EnsureFolder(Root, "Prefabs");

    WeaponData bat = MakeWeapon("Bat", "bat", "球棒", 1, false, 16, 1.9f, 550, 0, 0,
      WeaponData.AmmoKind.Light, WeaponData.AttackMode.Hitscan, 0);
    WeaponData pistol = MakeWeapon("Pistol", "pistol", "手槍", 2, true, 12, 35f, 260, 12, 36,
      WeaponData.AmmoKind.Bullet, WeaponData.AttackMode.Hitscan, 0);
    WeaponData slipper = MakeWeapon("Slipper", "slipper", "拖鞋", 3, false, 24, 1.8f, 580, 0, 0,
      WeaponData.AmmoKind.Light, WeaponData.AttackMode.Hitscan, 1);
    WeaponData insecticide = MakeWeapon("Insecticide", "insecticide", "殺蟲劑", 4, false, 35, 2.1f, 700, 0, 0,
      WeaponData.AmmoKind.Chemical, WeaponData.AttackMode.Hitscan, 2);
    WeaponData shotgun = MakeWeapon("Shotgun", "shotgun", "散彈槍", 5, true, 72, 18f, 850, 6, 18,
      WeaponData.AmmoKind.Bullet, WeaponData.AttackMode.Shotgun, 1);
    WeaponData flame = MakeWeapon("Flamethrower", "flamethrower", "噴火槍", 6, true, 8, 6.5f, 130, 50, 120,
      WeaponData.AmmoKind.Fire, WeaponData.AttackMode.FlameCone, 2);
    WeaponData chemical = MakeWeapon("Chemical", "chemical", "化學藥劑", 7, true, 55, 24f, 800, 5, 15,
      WeaponData.AmmoKind.Chemical, WeaponData.AttackMode.ChemicalProjectile, 3);
    shotgun.shotgunPellets = 6;
    shotgun.shotgunSpreadDegrees = 12f;
    flame.coneAngle = 75f;
    chemical.projectileSpeed = 17f;
    chemical.explosionRadius = 3.25f;
    EditorUtility.SetDirty(shotgun);
    EditorUtility.SetDirty(flame);
    EditorUtility.SetDirty(chemical);

    // 1 and 2 start owned and do not need ground pickups.
    WeaponPickupPrefab("Pickup_Slipper", slipper, new Color(0.3f, 0.85f, 0.65f));
    WeaponPickupPrefab("Pickup_Insecticide", insecticide, new Color(0.8f, 0.8f, 0.2f));
    WeaponPickupPrefab("Pickup_Shotgun", shotgun, new Color(0.9f, 0.3f, 0.25f));
    WeaponPickupPrefab("Pickup_Chemical", chemical, new Color(0.35f, 0.7f, 1f));
    MaterialPickupPrefab("Pickup_Lighter", WeaponInventory.CraftIngredient.Lighter, Color.yellow);
    // Insecticide is already acquired from the slot-4 weapon pickup.
    AmmoPickupPrefab("Ammo_Light", WeaponData.AmmoKind.Light, 0, Color.white);
    AmmoPickupPrefab("Ammo_Bullet", WeaponData.AmmoKind.Bullet, 24, Color.white);
    AmmoPickupPrefab("Ammo_Fire", WeaponData.AmmoKind.Fire, 60, Color.yellow);
    AmmoPickupPrefab("Ammo_Chemical", WeaponData.AmmoKind.Chemical, 8, Color.cyan);

    AssetDatabase.SaveAssets();
    AssetDatabase.Refresh();
    Debug.Log("Created 7 weapon data assets and pickup prefabs under " + Root);
    EditorUtility.DisplayDialog("Seven Weapon Setup", "Weapon data and pickups created in " + Root +
      ".\nNext: select Player and run Setup Selected Player Inventory.", "OK");
  }

  [MenuItem("Tools/BugOutbreak/7 Weapons/Setup Selected Player Inventory")]
  public static void SetupPlayer()
  {
    GameObject selected = Selection.activeGameObject;
    GameObject player = selected == null ? null :
      (selected.GetComponentInParent<PlayerAttack>() != null ?
      selected.GetComponentInParent<PlayerAttack>().gameObject : null);
    if (player == null)
    {
      EditorUtility.DisplayDialog("Select Player", "Please select the Player GameObject (which has PlayerAttack).", "OK");
      return;
    }
    WeaponData[] weapons = new WeaponData[7];
    string[] paths = { "Bat", "Pistol", "Slipper", "Insecticide", "Shotgun", "Flamethrower", "Chemical" };
    for (int i = 0; i < 7; i++)
    {
      weapons[i] = AssetDatabase.LoadAssetAtPath<WeaponData>(Root + "/Data/" + paths[i] + ".asset");
      if (weapons[i] == null)
      {
        EditorUtility.DisplayDialog("Generate First", "Run Create Data and Pickups before setting up the Player.", "OK");
        return;
      }
    }
    WeaponInventory inv = player.GetComponent<WeaponInventory>();
    if (inv == null) inv = Undo.AddComponent<WeaponInventory>(player);
    Undo.RecordObject(inv, "Setup seven weapon inventory");
    SerializedObject obj = new SerializedObject(inv);
    SerializedProperty slots = obj.FindProperty("slots");
    slots.arraySize = 9;
    for (int i = 0; i < 9; i++)
    {
      SerializedProperty slot = slots.GetArrayElementAtIndex(i);
      // Only the first two slots are initially owned.
      slot.FindPropertyRelative("weapon").objectReferenceValue = i < 2 ? weapons[i] : null;
      slot.FindPropertyRelative("magazine").intValue = i == 1 ? weapons[i].magazineCapacity : 0;
      slot.FindPropertyRelative("reserve").intValue = i == 1 ? weapons[i].startingReserve : 0;
    }
    obj.FindProperty("startingSlot").intValue = 0;
    SerializedProperty catalog = obj.FindProperty("weaponCatalog");
    catalog.arraySize = weapons.Length;
    for (int i = 0; i < weapons.Length; i++)
      catalog.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
    obj.FindProperty("flamethrowerRecipeResult").objectReferenceValue = weapons[5];
    obj.FindProperty("collectedLighter").boolValue = false;
    obj.FindProperty("collectedInsecticide").boolValue = false;
    obj.ApplyModifiedProperties();
    EditorUtility.SetDirty(inv);
    Debug.Log("Player ready: key 1 Bat, key 2 Pistol. Pickups unlock 3,4,5,7; 4 + lighter unlock 6.", player);
  }

  private static void EnsureFolder(string parent, string child)
  {
    if (!AssetDatabase.IsValidFolder(parent + "/" + child))
      AssetDatabase.CreateFolder(parent, child);
  }

  private static WeaponData MakeWeapon(string assetName, string id, string title,
    int key, bool ranged, float damage, float range, float cooldown,
    int capacity, int reserve, WeaponData.AmmoKind kind,
    WeaponData.AttackMode mode, int skin)
  {
    string path = Root + "/Data/" + assetName + ".asset";
    WeaponData data = AssetDatabase.LoadAssetAtPath<WeaponData>(path);
    if (data == null)
    {
      data = ScriptableObject.CreateInstance<WeaponData>();
      AssetDatabase.CreateAsset(data, path);
    }
    data.fixedSlot = key;
    data.weaponId = id;
    data.displayName = title;
    data.weaponType = ranged ? PlayerAttack.WeaponType.Gun : PlayerAttack.WeaponType.Melee;
    data.damage = damage;
    data.range = range;
    data.cooldownMs = cooldown;
    data.magazineCapacity = Mathf.Max(1, capacity);
    data.startingReserve = reserve;
    data.ammoKind = kind;
    data.attackMode = mode;
    data.animationSkin = skin;
    data.automatic = mode == WeaponData.AttackMode.FlameCone;
    data.reloadMs = mode == WeaponData.AttackMode.FlameCone ? 1700f : 1300f;
    data.meleeAngle = 110f;
    EditorUtility.SetDirty(data);
    return data;
  }

  private static GameObject CreateRoot(string name, Color color)
  {
    GameObject root = new GameObject(name);
    GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
    visual.name = "ReplaceableVisual";
    visual.transform.SetParent(root.transform, false);
    visual.transform.localScale = new Vector3(0.4f, 0.25f, 0.4f);
    Object.DestroyImmediate(visual.GetComponent<Collider>());
    // Material asset makes tint survive prefab save/reload reliably.
    string materialPath = Root + "/" + name + "_mat.mat";
    Material mat = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
    if (mat == null)
    {
      Shader shader = Shader.Find("Universal Render Pipeline/Lit");
      if (shader == null) shader = Shader.Find("Standard");
      if (shader != null)
      {
        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, materialPath);
      }
    }
    if (mat != null)
    {
      mat.color = color;
      EditorUtility.SetDirty(mat);
      visual.GetComponent<Renderer>().sharedMaterial = mat;
    }
    SphereCollider trigger = root.AddComponent<SphereCollider>();
    trigger.radius = 0.85f;
    trigger.isTrigger = true;
    Rigidbody body = root.AddComponent<Rigidbody>();
    body.isKinematic = true;
    body.useGravity = false;
    return root;
  }

  private static void SavePrefab(GameObject root)
  {
    string path = Root + "/Prefabs/" + root.name + ".prefab";
    PrefabUtility.SaveAsPrefabAsset(root, path);
    Object.DestroyImmediate(root);
  }

  private static void WeaponPickupPrefab(string name, WeaponData data, Color color)
  {
    GameObject root = CreateRoot(name, color);
    WeaponPickup script = root.AddComponent<WeaponPickup>();
    SerializedObject obj = new SerializedObject(script);
    obj.FindProperty("weapon").objectReferenceValue = data;
    obj.FindProperty("preferredSlot").intValue = data.fixedSlot;
    obj.ApplyModifiedPropertiesWithoutUndo();
    SavePrefab(root);
  }

  private static void MaterialPickupPrefab(string name, WeaponInventory.CraftIngredient ingredient, Color color)
  {
    GameObject root = CreateRoot(name, color);
    CraftMaterialPickup script = root.AddComponent<CraftMaterialPickup>();
    SerializedObject obj = new SerializedObject(script);
    obj.FindProperty("ingredient").enumValueIndex = (int)ingredient;
    obj.ApplyModifiedPropertiesWithoutUndo();
    SavePrefab(root);
  }

  private static void AmmoPickupPrefab(string name, WeaponData.AmmoKind kind, int amount, Color color)
  {
    GameObject root = CreateRoot(name, color);
    AmmoPickup script = root.AddComponent<AmmoPickup>();
    SerializedObject obj = new SerializedObject(script);
    obj.FindProperty("ammoKind").enumValueIndex = (int)kind;
    obj.FindProperty("amount").intValue = amount;
    obj.ApplyModifiedPropertiesWithoutUndo();
    SavePrefab(root);
  }
}
