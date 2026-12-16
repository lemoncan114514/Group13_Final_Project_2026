using FinalDemo.Enemies;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.ProBuilder;

public static partial class LevelBuilder
{
    const float Story = 4f;
    const string EnemyDir = "Assets/Prefabs/Enemies/";

    static GameObject playerPrefab, elevatorPrefab;
    static GameObject gruntPrefab, minionPrefab, brutePrefab, rangedPrefab, toxicPrefab, bossPrefab;
    static Transform enemiesRoot;

    static void BuildLevel1()
    {
        BeginLevel(Story, "化工館");

        SetStory(0);
        Room("ElevatorLobby", -7, 0, 7, 10, n: new[] { 0f, 4f }, s: Solid, e: Solid, w: Solid);
        Corridor("Corridor1", -2, 10, 2, 16);
        Floor("MainLab", -16, 16, 16, 44);
        Wall("MainLab", -16, 16, 16, 16, new[] { 0f, 4f });
        Wall("MainLab", -16, 16, -16, 44, Solid);
        Wall("MainLab", 16, 16, 16, 44, new[] { 33f, 4f });
        Wall("MainLab", -16, 44, 16, 44, Solid);
        Room("Storage", 16, 27, 24, 39, n: Solid, s: Solid, e: Solid, w: null);

        CultureTank(V(0, 0, 30));
        Bench(-11, 21, 3f, 1.2f); Bench(-4, 21, 3f, 1.2f); Bench(3, 21, 3f, 1.2f);
        Bench(-11, 37, 3f, 1.2f); Bench(-4, 37, 3f, 1.2f); Bench(4, 37, 3f, 1.2f);
        for (int i = 0; i < 6; i++) Prop("Locker", V(-15.4f, 1f, 25f + i * 0.9f), new Vector3(0.6f, 2f, 0.85f), lockerM, true);
        Prop("Shelf", V(20, 1.1f, 38.4f), new Vector3(5f, 2.2f, 0.6f), lockerM, true);
        StairFlight("Stairs_Lab", V(14, 0, 18), 0f, 3f, 8f, Story);
        Column(-8, 38.5f); Column(8, 38.5f);
        RoomLight(0, 5); RoomLight(0, 13); RoomLight(-8, 24); RoomLight(8, 24); RoomLight(20, 33);
        EmergencyLight(new Vector3(-15, 0, 17));

        SetStory(1);
        Wall("MainLab2F", -16, 16, 16, 16, Solid);
        Wall("MainLab2F", -16, 16, -16, 44, Solid);
        Wall("MainLab2F", 16, 16, 16, 44, new[] { 41f, 4f });
        Wall("MainLab2F", -16, 44, 16, 44, new[] { -10f, 4f });
        Floor("BalconyEast", 10, 26, 16, 44);
        Floor("BalconyNorth", -16, 38, 10, 44);
        Rail(10, 26, 10, 38); Rail(-16, 38, 10, 38); Rail(10, 26, 12.5f, 26);
        Room("ChemStore", 16, 36, 26, 46, n: Solid, s: Solid, e: Solid, w: null);
        Corridor("OfficeHall", -12, 44, -8, 52);
        Room("Office", -22, 52, 2, 66, n: Solid, s: new[] { -10f, 4f }, e: Solid, w: Solid);

        Prop("ChemShelf", V(25.4f, 1.1f, 41), new Vector3(0.6f, 2.2f, 6f), lockerM, true);
        Cover(20, 40, 2.5f, 1.2f);
        Desk(-18.5f, 55, 60); Desk(-14, 55, 60); Desk(-5.5f, 55, 60); Desk(-1, 55, 60);
        RoomLight(13, 34); RoomLight(-4, 41); RoomLight(21, 41); RoomLight(-10, 48); RoomLight(-14, 58); RoomLight(-4, 62);
        EmergencyLight(new Vector3(1, 0, 53));

        SetStory(0);
        ArrivalElevator(0, 2f, 0f);
        Pickup(WeaponSystemBuilder.PistolAmmo, 14, 30);
        PlaceMedkit(22, 30);
        Pickup(WeaponSystemBuilder.PistolAmmo, 18.5f, 37);
        // Level 1 teaches: only grunts and minions on the ground floor, then one ranged bug at a time upstairs.
        // No brute or toxic bug yet (they arrive in Level 2). See LevelDesignTests for the rules.
        Enemy(minionPrefab, -8, 27); Enemy(minionPrefab, -6, 32); Enemy(minionPrefab, 8, 34);
        Enemy(gruntPrefab, -12, 30); Enemy(gruntPrefab, 8, 30);
        Enemy(gruntPrefab, 21, 35);

        SetStory(1);
        Pickup(WeaponSystemBuilder.PistolAmmo, -14, 41);
        Pickup(WeaponSystemBuilder.Mp5Pickup, 24, 38);
        Pickup(WeaponSystemBuilder.SmgAmmo, 18, 45);
        PlaceMedkit(-20, 64);
        Pickup(WeaponSystemBuilder.SmgAmmo, 0, 54);
        Enemy(rangedPrefab, -4, 41);
        Enemy(gruntPrefab, 22, 42); Enemy(minionPrefab, 19, 38); Enemy(minionPrefab, 24, 44);
        Enemy(gruntPrefab, -16, 62); Enemy(gruntPrefab, -3, 57); Enemy(rangedPrefab, -10, 57);
        DepartureElevator(-10, 64f, 180f, "Level2");

        EndLevel("Level1", new Vector3(0, 0, 30));
    }

    static void BuildLevel2()
    {
        BeginLevel(Story, "綜合大講堂");

        SetStory(0);
        Floor("LectureHall", -18, 14, 18, 56);
        Wall("LectureHall", -18, 14, 18, 14, Solid);
        Wall("LectureHall", -18, 14, -18, 56, Solid);
        Wall("LectureHall", 18, 14, 18, 56, Solid);
        Wall("LectureHall", -18, 56, 18, 56, new[] { 13f, 4f });
        Room("Backstage", 6, 56, 20, 66, n: Solid, s: null, e: Solid, w: Solid);

        Block("Stage", V(-2, 0.6f, 51), new Vector3(20, 1.2f, 10), platformM);
        StairFlight("StageSteps", V(-2, 0, 43), 0f, 4f, 3f, 1.2f);
        Cover(-8, 47.2f, 3, 0.8f, 1.2f); Cover(4, 47.2f, 3, 0.8f, 1.2f);
        Prop("ProjectorScreen", V(-2, 4.5f, 55.6f), new Vector3(14f, 4f, 0.1f), screenM, false);
        PointLight("ScreenGlow", V(-2, 4f, 52), new Color(0.45f, 0.65f, 1f), 16f, 1.8f);
        foreach (float x in new[] { -11f, -6f, 1f, 6f, 11f })
        {
            Desk(x, 27, 33);
            Desk(x, 36, 41);
        }
        StairFlight("Stairs_West", V(-16, 0, 32), 180f, 3f, 8f, Story);
        StairFlight("Stairs_East", V(16, 0, 32), 180f, 3f, 8f, Story);
        Column(-8, 23.5f); Column(8, 23.5f);
        Prop("Crate", V(8, 0.6f, 58), new Vector3(1.2f, 1.2f, 1.2f), lockerM, true);
        Prop("Crate", V(18, 0.6f, 61), new Vector3(1.2f, 1.2f, 1.2f), lockerM, true);
        RoomLight(-10, 30); RoomLight(10, 30); RoomLight(-10, 44); RoomLight(12, 46); RoomLight(13, 61);
        EmergencyLight(new Vector3(17, 0, 55));

        SetStory(1);
        Room("Lobby", -7, 0, 7, 10, n: new[] { 0f, 4f }, s: Solid, e: Solid, w: Solid);
        Corridor("Foyer", -2, 10, 2, 14);
        Wall("Hall2F", -18, 14, 18, 14, new[] { 0f, 4f });
        Wall("Hall2F", -18, 14, -18, 56, new[] { 19f, 3f });
        Wall("Hall2F", 18, 14, 18, 56, Solid);
        Wall("Hall2F", -18, 56, 18, 56, Solid);
        Floor("Balcony", -18, 14, 18, 24);
        Rail(-14.5f, 24, 14.5f, 24);
        SeatsX(17, -12, -3); SeatsX(17, 3, 12);
        SeatsX(21, -12, -3); SeatsX(21, 3, 12);
        Room("Projection", -28, 13, -18, 25, n: Solid, s: Solid, e: null, w: Solid);
        Prop("Projector", V(-26, 1f, 19), new Vector3(1.2f, 1f, 1.6f), lockerM, true);
        RoomLight(0, 5); RoomLight(-8, 19); RoomLight(8, 19); RoomLight(-23, 19);
        EmergencyLight(new Vector3(-27, 0, 24));

        SetStory(1);
        ArrivalElevator(0, 2f, 0f);
        Pickup(WeaponSystemBuilder.PistolAmmo, 0, 16);
        PlaceMedkit(-26, 15);
        Pickup(WeaponSystemBuilder.Mp5Pickup, -22, 23);
        // Level 2 adds the brute (centre of the hall) and the toxic bug.
        Enemy(gruntPrefab, 0, 20);
        Enemy(minionPrefab, -8, 19); Enemy(minionPrefab, -6, 22.5f); Enemy(minionPrefab, 9, 19);
        Enemy(toxicPrefab, 8, 22.5f);
        Enemy(rangedPrefab, -25, 22);

        SetStory(0);
        Pickup(WeaponSystemBuilder.SmgAmmo, -16.5f, 50);
        PlaceMedkit(16.5f, 16);
        Pickup(WeaponSystemBuilder.PistolAmmo, 16, 54);
        Pickup(WeaponSystemBuilder.SmgAmmo, 8, 64);
        Enemy(rangedPrefab, -8, 50, 1.2f); Enemy(rangedPrefab, 4, 52, 1.2f);
        Enemy(brutePrefab, -2.5f, 35);
        Enemy(gruntPrefab, -8.5f, 30); Enemy(gruntPrefab, 8.5f, 38);
        Enemy(minionPrefab, -13, 38); Enemy(minionPrefab, 3.5f, 30); Enemy(minionPrefab, 12, 48);
        Enemy(toxicPrefab, 14, 50);
        Enemy(gruntPrefab, 10, 59); Enemy(gruntPrefab, 17, 59);
        DepartureElevator(13, 64f, 180f, "Level3");

        EndLevel("Level2", new Vector3(0, 0, 35));
    }

    static void BuildLevel3()
    {
        BeginLevel(Story, "生科館");

        SetStory(0);
        Room("Lobby", -7, 0, 7, 10, n: null, s: Solid, e: Solid, w: Solid);
        Floor("SpecimenHall", -16, 10, 16, 32);
        Wall("SpecimenHall", -16, 10, 16, 10, new[] { 0f, 4f });
        Wall("SpecimenHall", -16, 10, -16, 32, Solid);
        Wall("SpecimenHall", 16, 10, 16, 32, Solid);
        Wall("SpecimenHall", -16, 32, 16, 32, Solid);
        CultureTank(V(-8, 0, 17)); CultureTank(V(-8, 0, 26)); CultureTank(V(1, 0, 21));
        Bench(6, 16, 3f, 1.2f); Bench(6, 26, 3f, 1.2f); Bench(-13, 30, 3f, 1.2f);
        StairFlight("Stairs_Hall", V(13.5f, 0, 14), 0f, 3f, 8f, Story);
        RoomLight(0, 5); RoomLight(-6, 14); RoomLight(8, 20); RoomLight(-4, 29);
        EmergencyLight(new Vector3(15, 0, 31));

        SetStory(1);
        Floor("Labs2F_West", -16, 10, 12, 32);
        Floor("Labs2F_EastS", 12, 10, 16, 14);
        Floor("Labs2F_EastN", 12, 22, 16, 32);
        Rail(12, 14, 12, 22); Rail(12, 14, 16, 14);
        Wall("Labs2F", -16, 10, 16, 10, Solid);
        Wall("Labs2F", -16, 10, -16, 32, Solid);
        Wall("Labs2F", 16, 10, 16, 32, Solid);
        Wall("Labs2F", -16, 32, 16, 32, Solid);
        Wall("Labs2F", -2, 10, -2, 32, new[] { 21f, 4f });
        StairFlight("Stairs_Roof", V(-14.2f, 0, 28), 180f, 3f, 8f, Story);
        Bench(4, 16, 3f, 1.2f); Bench(4, 26, 3f, 1.2f); Cover(9, 21, 1.2f, 3f);
        Prop("Shelf", V(-9, 1.1f, 31.4f), new Vector3(5f, 2.2f, 0.6f), lockerM, true);
        Cover(-7, 16, 3f, 1.2f); Cover(-7, 24, 1.2f, 3f);
        RoomLight(7, 14); RoomLight(7, 28); RoomLight(-9, 14); RoomLight(-9, 26);
        EmergencyLight(new Vector3(-3, 0, 11));

        SetStory(2);
        Floor("Roof_East", -12.5f, 10, 16, 44);
        Floor("Roof_WestS", -16, 10, -12.5f, 20);
        Floor("Roof_WestN", -16, 28, -12.5f, 44);
        Rail(-12.5f, 20, -12.5f, 28); Rail(-16, 28, -12.5f, 28);
        Wall("Rooftop", -16, 10, 16, 10, Solid);
        Wall("Rooftop", -16, 10, -16, 44, Solid);
        Wall("Rooftop", 16, 10, 16, 44, Solid);
        Wall("Rooftop", -16, 44, 16, 44, Solid);
        Cover(-6, 30, 3f, 1.2f); Cover(6, 30, 3f, 1.2f);
        Cover(-8, 20, 1.2f, 3f); Cover(8, 20, 1.2f, 3f); Cover(0, 24, 3f, 1.2f);
        Column(-9, 37); Column(9, 37); Column(-9, 14); Column(9, 14);
        PointLight("BossGlow", V(0, 3.4f, 36), new Color(0.35f, 1f, 0.45f), 18f, 2.2f);
        RoomLight(-8, 26); RoomLight(8, 26); RoomLight(0, 16); RoomLight(0, 40);
        EmergencyLight(new Vector3(-15, 0, 43)); EmergencyLight(new Vector3(15, 0, 43));

        SetStory(0);
        ArrivalElevator(0, 2f, 0f);
        Pickup(WeaponSystemBuilder.PistolAmmo, -14, 12);
        Pickup(WeaponSystemBuilder.SmgAmmo, 14, 30);
        PlaceMedkit(-14.5f, 26);
        // Level 3 mixes every type before the boss. The floors are small, so the ranged bugs (30 m detection)
        // sit in the far corners, and KeepArrivalQuiet limits the patrol of the bugs near the arrival.
        Enemy(gruntPrefab, 4, 19);
        Enemy(minionPrefab, -4, 20); Enemy(minionPrefab, -2, 28); Enemy(minionPrefab, 4, 29); Enemy(minionPrefab, 9, 20);
        Enemy(gruntPrefab, -12, 14); Enemy(rangedPrefab, 12, 31); Enemy(toxicPrefab, 2, 30);

        SetStory(1);
        PlaceMedkit(14, 26);
        Pickup(WeaponSystemBuilder.SmgAmmo, -4, 30);
        Pickup(WeaponSystemBuilder.PistolAmmo, 14, 11.5f);
        PlaceMedkit(-12, 12);
        Enemy(rangedPrefab, 13, 30.5f); Enemy(rangedPrefab, -13, 31); Enemy(brutePrefab, 6, 23); Enemy(minionPrefab, 4, 20);
        Enemy(toxicPrefab, -10, 18); Enemy(toxicPrefab, -5, 29); Enemy(minionPrefab, -10, 21); Enemy(minionPrefab, -4, 19);

        SetStory(2);
        PlaceMedkit(-14, 41); PlaceMedkit(14, 41);
        Pickup(WeaponSystemBuilder.SmgAmmo, 14, 12);
        Pickup(WeaponSystemBuilder.PistolAmmo, -10, 12);
        var boss = Enemy(bossPrefab, 0, 36);
        var exit = DepartureElevator(0, 42f, 180f, "MainMenu", true);
        exit.requireEnemiesCleared = true;
        if (boss != null) exit.requiredTargets = new[] { boss };
        PrefabUtility.RecordPrefabInstancePropertyModifications(exit);

        EndLevel("Level3", new Vector3(0, 0, 25));
    }

    static void SetStory(int story) => floorY = story * Story;

    static Vector3 V(float x, float y, float z) => new Vector3(x, floorY + y, z);

    static void LoadGameplayPrefabs()
    {
        playerPrefab = LoadPrefab("Assets/Prefabs/Player/Player.prefab");
        gruntPrefab = LoadPrefab(EnemyDir + "Enemy_Grunt.prefab");
        minionPrefab = LoadPrefab(EnemyDir + "Enemy_Minion.prefab");
        brutePrefab = LoadPrefab(EnemyDir + "Enemy_Brute.prefab");
        rangedPrefab = LoadPrefab(EnemyDir + "Enemy_Ranged.prefab");
        toxicPrefab = LoadPrefab(EnemyDir + "Enemy_Toxic.prefab");
        bossPrefab = LoadPrefab(EnemyDir + "Enemy_Boss.prefab");
    }

    static GameObject LoadPrefab(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) Debug.LogWarning("LevelBuilder: missing prefab " + path);
        return prefab;
    }

    static GameObject Enemy(GameObject prefab, float x, float z, float y = 0f)
    {
        if (prefab == null) return null;
        if (enemiesRoot == null) enemiesRoot = new GameObject("Enemies").transform;
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.transform.SetParent(enemiesRoot, false);
        go.transform.position = V(x, y, z);
        go.transform.rotation = Quaternion.Euler(0, 180f, 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return go;
    }

    // A patrolling enemy wanders up to patrolRadius from where it was placed, plus up to PatrolSnap m when its
    // target point is snapped to the NavMesh (EnemyBase.TryPickPatrolPoint). Near the arrival elevator that walks it
    // into detection range seconds after the doors open, so shrink its patrol, or keep it still, until its worst
    // case stays 1 m outside detection range. LevelDesignTests checks the same rule.
    public const float PatrolSnap = 2f;

    static void KeepArrivalQuiet()
    {
        var spawn = Object.FindObjectOfType<PlayerSpawn>();
        if (spawn == null) return;
        foreach (var enemy in Object.FindObjectsOfType<EnemyBase>())
        {
            var so = new SerializedObject(enemy);
            var patrol = so.FindProperty("enablePatrol");
            var radius = so.FindProperty("patrolRadius");
            Vector3 d = enemy.transform.position - spawn.transform.position;
            d.y = 0f;
            float room = d.magnitude - so.FindProperty("detectionRange").floatValue - PatrolSnap - 1f;
            if (!patrol.boolValue || radius.floatValue <= room) continue;
            if (room >= 2f) radius.floatValue = room;
            else patrol.boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    static GameObject Pickup(GameObject prefab, float x, float z, float y = 0f)
    {
        if (prefab == null) return null;
        var go = Place(prefab, prefab.name, V(x, y, z));
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        return go;
    }

    static GameObject PlaceMedkit(float x, float z, float y = 0f) => Pickup(medkitPrefab, x, z, y);

    static Elevator ArrivalElevator(float x, float z, float yaw)
    {
        var elevator = PlaceElevator("Elevator_Arrival", x, z, yaw, Elevator.Mode.Arrival);
        var spawn = Place(spawnPrefab, "PlayerSpawn", elevator.transform.TransformPoint(new Vector3(0, 1.05f, -0.4f)));
        spawn.transform.rotation = elevator.transform.rotation;
        PrefabUtility.RecordPrefabInstancePropertyModifications(spawn.transform);
        return elevator;
    }

    static Elevator DepartureElevator(float x, float z, float yaw, string nextScene, bool finishRun = false)
    {
        var elevator = PlaceElevator("Elevator_Departure", x, z, yaw, Elevator.Mode.Departure);
        elevator.nextScene = nextScene;
        elevator.finishRun = finishRun;
        PrefabUtility.RecordPrefabInstancePropertyModifications(elevator);
        return elevator;
    }

    static Elevator PlaceElevator(string name, float x, float z, float yaw, Elevator.Mode mode)
    {
        var go = Place(elevatorPrefab, name, V(x, 0, z));
        go.transform.rotation = Quaternion.Euler(0, yaw, 0);
        PrefabUtility.RecordPrefabInstancePropertyModifications(go.transform);
        var elevator = go.GetComponent<Elevator>();
        elevator.mode = mode;
        PrefabUtility.RecordPrefabInstancePropertyModifications(elevator);
        return elevator;
    }

    static GameObject PlacePlayer()
    {
        var spawn = Object.FindObjectOfType<PlayerSpawn>();
        if (spawn == null || playerPrefab == null) return null;
        var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
        player.name = "Player";
        player.transform.SetPositionAndRotation(spawn.transform.position, spawn.transform.rotation);
        PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);
        return player;
    }

    static void MakeEventSystem()
    {
        if (Object.FindObjectOfType<EventSystem>() != null) return;
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static Vector3 DepartureTarget()
    {
        foreach (var elevator in Object.FindObjectsOfType<Elevator>())
            if (elevator.mode == Elevator.Mode.Departure)
                return elevator.transform.TransformPoint(new Vector3(0, 0.1f, -0.3f));
        var exit = Object.FindObjectOfType<LevelExit>();
        return exit != null ? exit.transform.position : Vector3.zero;
    }

    static void Rail(float x0, float z0, float x1, float z1)
    {
        bool alongX = Mathf.Abs(z1 - z0) < 0.01f;
        float len = alongX ? Mathf.Abs(x1 - x0) : Mathf.Abs(z1 - z0);
        if (len < 0.05f) return;
        var center = new Vector3((x0 + x1) / 2, floorY + 0.55f, (z0 + z1) / 2);
        var size = alongX ? new Vector3(len, 1.1f, 0.15f) : new Vector3(0.15f, 1.1f, len);
        Block("Railing", center, size, lockerM, wallTopM);
    }

    static void SeatsX(float z, float x0, float x1)
    {
        float len = x1 - x0;
        Block("Seats", V((x0 + x1) / 2, 0.475f, z), new Vector3(len, 0.95f, 0.9f), coverM);
        Prop("SeatsTop", V((x0 + x1) / 2, 0.99f, z), new Vector3(len + 0.1f, 0.08f, 1.1f), benchTopM, true, false);
    }

    static void Column(float x, float z) =>
        Block("Column", V(x, Story / 2, z), new Vector3(1.2f, Story, 1.2f), wallM, wallTopM);

    static void RoomLight(float x, float z) =>
        PointLight("RoomLight", V(x, wallHeight - 0.6f, z), new Color(0.85f, 0.82f, 1f), 14f, 1.1f);

    static void StairFlight(string name, Vector3 bottom, float yaw, float width, float run, float rise)
    {
        var root = new GameObject(name).transform;
        root.SetParent(geometry, false);
        root.SetPositionAndRotation(bottom, Quaternion.Euler(0, yaw, 0));

        int steps = Mathf.Max(2, Mathf.RoundToInt(rise / 0.25f));
        var pb = ShapeGenerator.GenerateStair(PivotLocation.Center, new Vector3(width, rise, run), steps, true);
        var mesh = Finish(pb, name + "_Steps", Vector3.zero, platformM, root);
        mesh.transform.localPosition = new Vector3(0, rise / 2, run / 2);
        mesh.transform.localRotation = Quaternion.identity;

        float tread = run / steps;
        float angle = Mathf.Atan2(rise, run);
        const float thickness = 0.3f;
        var ramp = new GameObject(name + "_Ramp").transform;
        ramp.SetParent(root, false);
        var normal = new Vector3(0, Mathf.Cos(angle), -Mathf.Sin(angle));
        ramp.localPosition = new Vector3(0, rise / 2, run / 2 - tread / 2) - normal * (thickness / 2);
        ramp.localRotation = Quaternion.Euler(-angle * Mathf.Rad2Deg, 0, 0);
        ramp.gameObject.AddComponent<BoxCollider>().size =
            new Vector3(width, thickness, Mathf.Sqrt(run * run + rise * rise) + 0.6f);

        const int fillers = 4;
        for (int k = 1; k < fillers; k++)
        {
            float h = rise * k / fillers - 0.3f;
            if (h <= 0.05f) continue;
            float z0 = run * k / fillers, z1 = run * (k + 1) / fillers;
            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
            fill.name = name + "_Under";
            fill.SetParent(root, false);
            fill.localPosition = new Vector3(0, h / 2, (z0 + z1) / 2);
            fill.localScale = new Vector3(width - 0.02f, h, z1 - z0);
            fill.GetComponent<MeshRenderer>().sharedMaterial = platformM;
        }
    }

    static void MakeElevatorPrefab()
    {
        var metal = Mat("M_ElevatorMetal", new Color(0.55f, 0.57f, 0.64f));
        var doorM = Mat("M_ElevatorDoor", new Color(0.74f, 0.78f, 0.86f));
        var floorMat = Mat("M_ElevatorFloor", new Color(0.16f, 0.15f, 0.2f));
        var lampM = Mat("M_ElevatorLamp", Color.white, Color.white);

        var root = new GameObject("Elevator");
        var trigger = root.AddComponent<BoxCollider>();
        trigger.isTrigger = true;
        trigger.center = new Vector3(0, 1.2f, -0.4f);
        trigger.size = new Vector3(3.2f, 2.2f, 2f);

        var shell = new GameObject("Shell").transform;
        shell.SetParent(root.transform, false);
        CabPart("Floor", shell, new Vector3(0, 0.02f, 0), new Vector3(4.2f, 0.04f, 3.2f), floorMat, true, true);
        CabPart("BackWall", shell, new Vector3(0, 1.6f, -1.6f), new Vector3(4.4f, 3.2f, 0.2f), metal, true, true);
        CabPart("LeftWall", shell, new Vector3(-2.1f, 1.6f, 0), new Vector3(0.2f, 3.2f, 3.4f), metal, true, true);
        CabPart("RightWall", shell, new Vector3(2.1f, 1.6f, 0), new Vector3(0.2f, 3.2f, 3.4f), metal, true, true);
        CabPart("Ceiling", shell, new Vector3(0, 3.25f, 0), new Vector3(4.4f, 0.1f, 3.4f), metal, true, true);
        CabPart("FrontLeft", shell, new Vector3(-1.6f, 1.6f, 1.6f), new Vector3(1.2f, 3.2f, 0.2f), metal, true, true);
        CabPart("FrontRight", shell, new Vector3(1.6f, 1.6f, 1.6f), new Vector3(1.2f, 3.2f, 0.2f), metal, true, true);
        CabPart("Header", shell, new Vector3(0, 2.85f, 1.6f), new Vector3(2f, 0.7f, 0.2f), metal, true, true);
        CabPart("ButtonPanel", shell, new Vector3(1.97f, 1.3f, 0.9f), new Vector3(0.06f, 0.5f, 0.3f), floorMat, false, false);
        CabPart("Handrail", shell, new Vector3(0, 0.95f, -1.45f), new Vector3(3.6f, 0.06f, 0.08f), doorM, false, false);

        var left = CabPart("DoorLeft", root.transform, new Vector3(-0.5f, 1.25f, 1.42f), new Vector3(1f, 2.5f, 0.08f), doorM, true, false);
        var right = CabPart("DoorRight", root.transform, new Vector3(0.5f, 1.25f, 1.42f), new Vector3(1f, 2.5f, 0.08f), doorM, true, false);
        left.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        right.gameObject.AddComponent<Rigidbody>().isKinematic = true;

        var indicator = CabPart("Indicator", root.transform, new Vector3(0, 2.95f, 1.72f), new Vector3(0.6f, 0.16f, 0.04f), lampM, false, false);
        var signal = new GameObject("IndicatorLight").AddComponent<Light>();
        signal.transform.SetParent(root.transform, false);
        signal.transform.localPosition = new Vector3(0, 2.6f, 2.4f);
        signal.type = LightType.Point;
        signal.range = 5f;
        signal.intensity = 1.6f;
        var cabin = new GameObject("CabinLight").AddComponent<Light>();
        cabin.transform.SetParent(root.transform, false);
        cabin.transform.localPosition = new Vector3(0, 2.9f, 0);
        cabin.type = LightType.Point;
        cabin.color = new Color(1f, 0.95f, 0.85f);
        cabin.range = 6f;
        cabin.intensity = 1.4f;

        var elevator = root.AddComponent<Elevator>();
        elevator.leftDoor = left;
        elevator.rightDoor = right;
        elevator.doorOpenOffset = 0.95f;
        elevator.indicator = indicator.GetComponent<Renderer>();
        elevator.indicatorLight = signal;
        elevatorPrefab = Save(root, "Elevator");
    }

    static Transform CabPart(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat, bool collider, bool navStatic)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = size;
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (navStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.NavigationStatic);
        return go.transform;
    }
}
