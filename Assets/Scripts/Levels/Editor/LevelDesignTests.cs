using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using FinalDemo.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

// Level-design rules for Level1-3 (Test Runner > EditMode). They answer the TA feedback "the game is too hard":
// the elevator arrival is a safe beat, difficulty rises level by level, and enemy types are introduced gradually.
// They check structure only; whether the levels actually feel fair is decided by playtests.
public class LevelDesignTests
{
    const string ScenePath = "Assets/Scenes/";

    // Types allowed in each level: Level 1 teaches the basics, Level 2 adds brute + toxic, Level 3 adds the boss.
    static readonly Dictionary<string, string[]> AllowedTypes = new Dictionary<string, string[]>
    {
        { "Level1", new[] { "Enemy_Grunt", "Enemy_Minion", "Enemy_Ranged" } },
        { "Level2", new[] { "Enemy_Grunt", "Enemy_Minion", "Enemy_Ranged", "Enemy_Brute", "Enemy_Toxic" } },
        { "Level3", new[] { "Enemy_Grunt", "Enemy_Minion", "Enemy_Ranged", "Enemy_Brute", "Enemy_Toxic", "Enemy_Boss" } },
    };

    // Enemies aggro on horizontal distance only (EnemyBase.DistanceToTarget ignores walls and floors),
    // so nobody may start within detection range (+1 m) of the arrival elevator.
    [TestCase("Level1")]
    [TestCase("Level2")]
    [TestCase("Level3")]
    public void Arrival_IsOutsideEveryDetectionRange(string level)
    {
        EditorSceneManager.OpenScene(ScenePath + level + ".unity");
        Vector3 spawn = Object.FindAnyObjectByType<PlayerSpawn>().transform.position;

        var tooClose = new List<string>();
        foreach (var enemy in Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            float range = new SerializedObject(enemy).FindProperty("detectionRange").floatValue;
            Vector3 d = enemy.transform.position - spawn;
            d.y = 0f;
            if (d.magnitude < range + 1f)
                tooClose.Add($"{enemy.name} at {d.magnitude:0.0} m (detects at {range} m)");
        }

        Assert.IsEmpty(tooClose, level + ": enemies that notice the player inside the arrival elevator");
    }

    [Test]
    public void Difficulty_RisesLevelByLevel()
    {
        float previous = 0f;
        foreach (string level in new[] { "Level1", "Level2", "Level3" })
        {
            EditorSceneManager.OpenScene(ScenePath + level + ".unity");
            var enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            float hp = enemies.Sum(e => new SerializedObject(e).FindProperty("maxHealth").floatValue);
            int medkits = Object.FindObjectsByType<Medkit>(FindObjectsSortMode.None).Length;
            Debug.Log($"{level}: {enemies.Length} enemies, {hp} total HP, {medkits} medkits");

            Assert.Greater(hp, previous, level + " should have more total enemy HP than the level before");
            Assert.GreaterOrEqual(medkits, 1, level + " needs at least one medkit");
            previous = hp;
        }
    }

    [Test]
    public void EnemyTypes_AreIntroducedGradually()
    {
        foreach (var entry in AllowedTypes)
        {
            EditorSceneManager.OpenScene(ScenePath + entry.Key + ".unity");
            var types = Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)
                .Select(e => PrefabUtility.GetCorrespondingObjectFromSource(e.gameObject))
                .Where(p => p != null).Select(p => p.name).Distinct().ToList();

            CollectionAssert.IsSubsetOf(types, entry.Value, entry.Key + " uses an enemy type that belongs to a later level");
        }

        EditorSceneManager.OpenScene(ScenePath + "Level3.unity");
        Assert.IsTrue(Object.FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)
            .Any(e => PrefabUtility.GetCorrespondingObjectFromSource(e.gameObject)?.name == "Enemy_Boss"), "Level3 needs the boss");
    }

    // The real player path: menu Start button -> controllable player in Level1 -> victory screen back in the menu.
    // The smoke tests start inside a level, so they never press Start or reach the victory screen.
    [UnityTest]
    public IEnumerator Menu_StartReachesPlayableLevel1_ThenVictoryShows()
    {
        const string BestKey = "BugOut_BestTime";
        bool hadBest = PlayerPrefs.HasKey(BestKey);
        float best = PlayerPrefs.GetFloat(BestKey);
        try
        {
            EditorSceneManager.OpenScene(ScenePath + "MainMenu.unity");
            yield return new EnterPlayMode();
            EditorApplication.isPaused = false;
            yield return WaitFor(() => !SceneFader.IsFading, 5f, "menu fade-in never finished");

            var menu = Object.FindAnyObjectByType<MainMenu>();
            Assert.IsNotNull(menu.MusicPlayer, "MainMenu.MusicPlayer is not wired (victory screen would throw)");
            Assert.IsNotNull(menu.VictoryMusic, "MainMenu.VictoryMusic is not wired");

            var start = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.isActiveAndEnabled &&
                Enumerable.Range(0, b.onClick.GetPersistentEventCount()).Any(i => b.onClick.GetPersistentMethodName(i) == "StartGame"));
            start.onClick.Invoke();
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "Level1" && !SceneFader.IsFading, 8f, "Start did not reach Level1");

            var player = Object.FindAnyObjectByType<PlayerInputScript>();
            Assert.IsTrue(player != null && player.isActiveAndEnabled, "no active player in Level1");
            var input = player.GetComponentInChildren<PlayerInput>();
            Assert.IsTrue(input != null && input.enabled && input.currentActionMap != null && input.currentActionMap.enabled, "player input is off");
            Assert.IsTrue(Camera.main != null && Camera.main.transform.IsChildOf(player.transform), "the view is not the player's camera");
            Assert.AreEqual(1f, Time.timeScale, "game is paused");

            MainMenu.FinishRun();
            SceneFader.Load("MainMenu");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "MainMenu" && !SceneFader.IsFading, 8f, "did not return to the menu");
            Assert.IsTrue(Object.FindAnyObjectByType<MainMenu>().victoryPanel.activeSelf, "victory screen not shown");
            yield return new ExitPlayMode();
        }
        finally
        {
            // Do not leave a test run's time as the player's best time.
            if (hadBest) PlayerPrefs.SetFloat(BestKey, best);
            else PlayerPrefs.DeleteKey(BestKey);
        }
    }

    static IEnumerator WaitFor(Func<bool> done, float timeout, string failure)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!done())
        {
            if (Time.realtimeSinceStartup > end) Assert.Fail(failure);
            yield return null;
        }
    }
}
