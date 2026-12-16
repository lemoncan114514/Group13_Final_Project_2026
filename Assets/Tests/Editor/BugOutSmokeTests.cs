using System.Collections;
using System.Reflection;
using FinalDemo.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class BugOutSmokeTests
{
    const string ScenePath = "Assets/Scenes/";
    const string Mp5Path = "Assets/Prefabs/Player/Weapons/W_MP5.asset";

    [TestCase("Level1")]
    [TestCase("Level2")]
    [TestCase("Level3")]
    public void Level_IsReachableOnNavMesh(string level)
    {
        EditorSceneManager.OpenScene(ScenePath + level + ".unity");

        var spawn = Object.FindAnyObjectByType<PlayerSpawn>();
        Assert.IsNotNull(spawn, "PlayerSpawn missing");
        Assert.IsNotNull(Object.FindAnyObjectByType<PlayerHealth>(), "Player missing");

        Elevator departure = null;
        Elevator arrival = null;
        foreach (var elevator in Object.FindObjectsByType<Elevator>(FindObjectsSortMode.None))
        {
            if (elevator.mode == Elevator.Mode.Departure) departure = elevator;
            else arrival = elevator;
        }

        Assert.IsNotNull(arrival, "Arrival elevator missing");
        Assert.IsNotNull(departure, "Departure elevator missing");
        Assert.IsTrue(Application.CanStreamedLevelBeLoaded(departure.nextScene) ||
                      EditorBuildSettingsContains(departure.nextScene), "Next scene not in build: " + departure.nextScene);

        Vector3 start = OnNavMesh(spawn.transform.position, 2f, "spawn");
        Vector3 goal = OnNavMesh(departure.transform.TransformPoint(new Vector3(0, 0.1f, -0.3f)), 2f, "departure");
        AssertPath(start, goal, "spawn -> departure");

        int checkedCount = 0;
        foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            AssertPath(start, OnNavMesh(enemy.transform.position, 1.5f, enemy.name), "spawn -> " + enemy.name);
            checkedCount++;
        }

        foreach (var pickup in Object.FindObjectsByType<PickupBase>(FindObjectsSortMode.None))
        {
            AssertPath(start, OnNavMesh(pickup.transform.position, 1.5f, pickup.name), "spawn -> " + pickup.name);
            checkedCount++;
        }

        foreach (var medkit in Object.FindObjectsByType<Medkit>(FindObjectsSortMode.None))
        {
            AssertPath(start, OnNavMesh(medkit.transform.position, 1.5f, medkit.name), "spawn -> " + medkit.name);
            checkedCount++;
        }

        Debug.Log("[Smoke] " + level + " navmesh ok, " + checkedCount + " objects reachable");
    }

    [UnityTest]
    public IEnumerator Weapons_SwitchAndAmmo()
    {
        OpenLevel("Level1");
        yield return new EnterPlayMode();
        yield return AfterEnter();

        var inventory = Object.FindAnyObjectByType<WeaponInventory>();
        var attack = inventory.GetComponent<PlayerAttack>();
        var mp5 = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Mp5Path);

        Assert.AreEqual(2, inventory.CurrentSlotNumber, "start slot");
        Assert.AreEqual(PlayerAttack.WeaponType.Gun, attack.currentWeapon);

        Assert.IsTrue(inventory.SelectSlot(1));
        Assert.AreEqual(PlayerAttack.WeaponType.Melee, attack.currentWeapon);
        Assert.IsFalse(inventory.SelectSlot(3), "empty slot must be ignored");

        inventory.Scroll(-120f);
        Assert.AreEqual(2, inventory.CurrentSlotNumber, "scroll down -> next");
        attack.rangedCurrentAmmo = 5;

        Assert.IsTrue(inventory.AddWeapon(mp5, -1, true));
        Assert.AreEqual(3, inventory.CurrentSlotNumber);
        Assert.AreEqual(30, attack.rangedCurrentAmmo);
        Assert.IsTrue(attack.rangedIsAuto);

        Assert.IsTrue(inventory.SelectSlot(2));
        Assert.AreEqual(5, attack.rangedCurrentAmmo, "pistol magazine kept");

        int before = inventory.GetReserve(AmmoType.Pistol);
        Assert.AreEqual(24, inventory.AddAmmo(AmmoType.Pistol, 24));
        Assert.AreEqual(before + 24, attack.rangedStorageAmmo);
        inventory.AddAmmo(AmmoType.Pistol, 9999);
        Assert.AreEqual(inventory.GetMaxAmmo(AmmoType.Pistol), inventory.GetReserve(AmmoType.Pistol));
        Assert.AreEqual(0, inventory.AddAmmo(AmmoType.Pistol, 10), "full ammo is refused");

        Debug.Log("[Smoke] weapons ok");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Level1_StairsAndElevatorToLevel2()
    {
        OpenLevel("Level1");
        yield return new EnterPlayMode();
        yield return AfterEnter();
        DisableEnemies();

        var arrival = FindElevator(Elevator.Mode.Arrival);
        yield return Wait(2.5f);
        Assert.Less(arrival.leftDoor.localPosition.x, -1.2f, "arrival doors open");

        var player = Object.FindAnyObjectByType<PlayerInputScript>();
        Teleport(player, new Vector3(14f, 1.1f, 16.8f), 0f);
        yield return Walk(player, 4f);
        Debug.Log("[Smoke] L1 stairs end at " + player.transform.position);
        Assert.Greater(player.transform.position.y, 4.5f, "climbed to the balcony");

        var inventory = player.GetComponent<WeaponInventory>();
        var mp5 = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Mp5Path);
        inventory.AddWeapon(mp5, -1, true);

        Teleport(player, new Vector3(-10f, 5.1f, 64.2f), 180f);
        yield return WaitForScene("Level2", 8f);
        yield return Wait(1f);

        var newInventory = Object.FindAnyObjectByType<WeaponInventory>();
        Assert.IsTrue(newInventory.HasWeapon(mp5), "MP5 carried to Level2");
        Assert.AreEqual(3, newInventory.CurrentSlotNumber, "current slot carried");
        Debug.Log("[Smoke] L1 -> L2 ok");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Level2_StairsDownAndElevatorToLevel3()
    {
        OpenLevel("Level2");
        yield return new EnterPlayMode();
        yield return AfterEnter();
        DisableEnemies();
        yield return Wait(1f);

        var player = Object.FindAnyObjectByType<PlayerInputScript>();
        Teleport(player, new Vector3(-16f, 5.1f, 21.5f), 0f);
        yield return Walk(player, 3f);
        Debug.Log("[Smoke] L2 stairs end at " + player.transform.position);
        Assert.Less(player.transform.position.y, 1.6f, "walked down to the hall");
        Assert.Greater(player.transform.position.z, 32f);

        Teleport(player, new Vector3(13f, 1.1f, 64.2f), 180f);
        yield return WaitForScene("Level3", 8f);
        Debug.Log("[Smoke] L2 -> L3 ok");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Level3_StairsToRoof()
    {
        OpenLevel("Level3");
        yield return new EnterPlayMode();
        yield return AfterEnter();
        DisableEnemies();
        yield return Wait(1f);

        var player = Object.FindAnyObjectByType<PlayerInputScript>();
        Teleport(player, new Vector3(13.5f, 1.1f, 12.8f), 0f);
        yield return Walk(player, 1.6f);
        Debug.Log("[Smoke] L3 hall stairs end at " + player.transform.position);
        Assert.Greater(player.transform.position.y, 4.5f, "climbed to 2F");

        Teleport(player, new Vector3(-14.2f, 5.1f, 29.2f), 180f);
        yield return Walk(player, 1.6f);
        Debug.Log("[Smoke] L3 roof stairs end at " + player.transform.position);
        Assert.Greater(player.transform.position.y, 8.5f, "climbed to the roof");
        yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator Level3_BossGate()
    {
        OpenLevel("Level3");
        yield return new EnterPlayMode();
        yield return AfterEnter();

        var boss = Object.FindAnyObjectByType<BossEnemy>();
        Assert.IsNotNull(boss, "boss missing");
        foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            if (enemy != boss) enemy.gameObject.SetActive(false);
        yield return Wait(1f);

        var player = Object.FindAnyObjectByType<PlayerInputScript>();
        var exit = FindElevator(Elevator.Mode.Departure);
        Teleport(player, new Vector3(0f, 9.1f, 42.2f), 180f);
        yield return Wait(3f);
        Assert.AreEqual("Level3", SceneManager.GetActiveScene().name, "locked while boss lives");
        Assert.IsFalse(exit.IsUnlocked);

        DamageUtility.ApplyDamage(boss.gameObject, 999999f);
        Teleport(player, new Vector3(0f, 9.1f, 42.2f), 180f);
        yield return WaitForScene("MainMenu", 10f);
        Debug.Log("[Smoke] boss gate ok");
        yield return new ExitPlayMode();
    }

    static void OpenLevel(string level)
    {
        EditorSceneManager.OpenScene(ScenePath + level + ".unity");
        EditorApplication.isPaused = false;
    }

    static IEnumerator AfterEnter()
    {
        EditorApplication.isPaused = false;
        yield return Wait(1.5f);
        Assert.IsTrue(EditorApplication.isPlaying && !EditorApplication.isPaused, "play mode is not running");
    }

    static IEnumerator Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }

    static IEnumerator WaitForScene(string scene, float timeout)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (SceneManager.GetActiveScene().name != scene || SceneFader.IsFading)
        {
            if (Time.realtimeSinceStartup > end)
                Assert.Fail("Scene " + scene + " not reached, still in " + SceneManager.GetActiveScene().name);
            yield return null;
        }
    }

    static IEnumerator Walk(PlayerInputScript player, float seconds)
    {
        SetField(player, "moveState", 1f);
        yield return Wait(seconds);
        SetField(player, "moveState", 0f);
    }

    static void Teleport(PlayerInputScript player, Vector3 position, float yaw)
    {
        var body = player.GetComponent<Rigidbody>();
        body.linearVelocity = Vector3.zero;
        body.position = position;
        body.rotation = Quaternion.Euler(0, yaw, 0);
        player.transform.SetPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
        SetField(player, "yaw", yaw);
        Physics.SyncTransforms();
    }

    static void DisableEnemies()
    {
        foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
            enemy.gameObject.SetActive(false);
    }

    static Elevator FindElevator(Elevator.Mode mode)
    {
        foreach (var elevator in Object.FindObjectsByType<Elevator>(FindObjectsSortMode.None))
            if (elevator.mode == mode) return elevator;
        Assert.Fail(mode + " elevator missing");
        return null;
    }

    static void SetField(object target, string name, object value)
    {
        var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(field, "field " + name);
        field.SetValue(target, value);
    }

    static Vector3 OnNavMesh(Vector3 position, float radius, string label)
    {
        Assert.IsTrue(NavMesh.SamplePosition(position, out var hit, radius, NavMesh.AllAreas),
            label + " is not on the NavMesh at " + position);
        return hit.position;
    }

    static void AssertPath(Vector3 from, Vector3 to, string label)
    {
        var path = new NavMeshPath();
        NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path);
        Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, label + " path incomplete");
    }

    static bool EditorBuildSettingsContains(string scene)
    {
        foreach (var entry in EditorBuildSettings.scenes)
            if (entry.enabled && entry.path.EndsWith("/" + scene + ".unity")) return true;
        return false;
    }
}
