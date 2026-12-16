using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    public static float fadeDuration = 0.6f;
    public static bool IsFading => instance != null && instance.fading;

    static SceneFader instance;
    CanvasGroup group;
    bool fading;

    static SceneFader Instance
    {
        get
        {
            if (instance == null) Create();
            return instance;
        }
    }

    // -------- Player Data --------

    private sealed class PlayerData
    {
        public float health;
        public PlayerAttack.WeaponType currentWeapon;

        // Melee weapon
        public float meleeDamage;
        public float meleeRange;
        public float meleeAngle;
        public float meleeCooldown;
        public float meleeHeightTolerance;
        public int meleeWeaponSkin;

        // Ranged weapon
        public float rangedDamage;
        public float rangedRange;
        public float rangedCooldown;
        public float rangedReloadTime;
        public bool rangedIsAuto;
        public int rangedTotalAmmo;
        public int rangedCurrentAmmo;
        public int rangedStorageAmmo;
        public int rangedWeaponSkin;

        public WeaponInventory.State inventory;

        // Save player properties.
        public PlayerData(PlayerHealth playerHealth, PlayerAttack attack)
        {
            health = playerHealth.CurrentHealth;
            currentWeapon = attack.currentWeapon;

            meleeDamage = attack.meleeDamage;
            meleeRange = attack.meleeRange;
            meleeAngle = attack.meleeAngle;
            meleeCooldown = attack.meleeCooldown;
            meleeHeightTolerance = attack.meleeHeightTolerance;
            meleeWeaponSkin = attack.meleeWeaponSkin;

            rangedDamage = attack.rangedDamage;
            rangedRange = attack.rangedRange;
            rangedCooldown = attack.rangedCooldown;
            rangedReloadTime = attack.rangedReloadTime;
            rangedIsAuto = attack.rangedIsAuto;
            rangedTotalAmmo = attack.rangedTotalAmmo;
            rangedCurrentAmmo = attack.rangedCurrentAmmo;
            rangedStorageAmmo = attack.rangedStorageAmmo;
            rangedWeaponSkin = attack.rangedWeaponSkin;

            WeaponInventory weapons = attack.GetComponent<WeaponInventory>();
            if (weapons != null)
                inventory = weapons.CaptureState();
        }

        // Restore player properties.
        public void Apply(PlayerHealth playerHealth, PlayerAttack attack)
        {
            playerHealth.SetHealthForScene(health);

            attack.meleeWeaponChange(
                meleeDamage,
                meleeRange,
                meleeAngle,
                meleeCooldown,
                meleeWeaponSkin,
                meleeHeightTolerance
            );

            attack.rangedWeaponChange(
                rangedDamage,
                rangedRange,
                rangedIsAuto,
                rangedCooldown,
                rangedTotalAmmo,
                rangedReloadTime,
                rangedWeaponSkin,
                rangedCurrentAmmo,
                rangedStorageAmmo
            );

            attack.SetWeapon(currentWeapon);

            WeaponInventory weapons = attack.GetComponent<WeaponInventory>();
            if (weapons != null && inventory != null)
                weapons.ApplyState(inventory);
        }
    }

    // -------- Find Player --------

    private static bool TryFindPlayer(
        Scene scene,
        out PlayerHealth health,
        out PlayerAttack attack)
    {
        health = null;
        attack = null;

        if (!scene.IsValid() || !scene.isLoaded)
            return false;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (PlayerAttack candidate in
                root.GetComponentsInChildren<PlayerAttack>())
            {
                if (!candidate.gameObject.activeInHierarchy)
                    continue;

                PlayerHealth candidateHealth =
                    candidate.GetComponent<PlayerHealth>();

                if (candidateHealth == null)
                    continue;

                if (attack != null)
                {
                    Debug.LogWarning(
                        "SceneFader: Multiple players in " +
                        scene.name +
                        "; player data transfer skipped."
                    );

                    health = null;
                    attack = null;

                    return false;
                }

                health = candidateHealth;
                attack = candidate;
            }
        }

        return attack != null;
    }

    // -------- Scene Loading --------

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad)]
    static void FadeInFirstScene()
    {
        SceneFader fader = Instance;
        fader.StartCoroutine(fader.InitialFadeIn());
    }

    IEnumerator InitialFadeIn()
    {
        fading = true;

        yield return Fade(1f, 0f);

        fading = false;
    }

    // Load scene and inherit player properties.
    public static void Load(string sceneName)
    {
        Load(sceneName, true);
    }

    // Load scene without inheriting player properties.
    public static void LoadFresh(string sceneName)
    {
        Load(sceneName, false);
    }

    public static void Load(
        string sceneName,
        bool inheritPlayerData)
    {
        if (IsFading) return;

        if (string.IsNullOrEmpty(sceneName) ||
            !Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "SceneFader: Scene is not available: " +
                sceneName
            );

            return;
        }

        SceneFader fader = Instance;

        fader.StartCoroutine(
            fader.FadeAndLoad(sceneName, inheritPlayerData)
        );
    }

    // -------- Create Fade Canvas --------

    static void Create()
    {
        var go = new GameObject("SceneFader");

        DontDestroyOnLoad(go);

        instance = go.AddComponent<SceneFader>();

        var canvas = go.AddComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;

        go.AddComponent<GraphicRaycaster>();

        var image = new GameObject("Black")
            .AddComponent<Image>();

        image.transform.SetParent(go.transform, false);
        image.color = Color.black;

        var rt = image.rectTransform;

        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        instance.group = go.AddComponent<CanvasGroup>();
        instance.group.alpha = 1f;
    }

    // -------- Fade and Transfer Player Data --------

    IEnumerator FadeAndLoad(
        string sceneName,
        bool inheritPlayerData)
    {
        fading = true;

        // Fade to black.
        yield return Fade(group.alpha, 1f);

        // Save player properties before unloading.
        PlayerData data = null;

        if (inheritPlayerData &&
            TryFindPlayer(
                SceneManager.GetActiveScene(),
                out PlayerHealth oldHealth,
                out PlayerAttack oldAttack))
        {
            data = new PlayerData(oldHealth, oldAttack);
        }

        // Load the next scene.
        Time.timeScale = 1f;

        yield return SceneManager.LoadSceneAsync(
            sceneName,
            LoadSceneMode.Single
        );

        // Wait for the new player's initialization.
        yield return null;

        // Restore player properties.
        if (data != null)
        {
            if (TryFindPlayer(
                SceneManager.GetActiveScene(),
                out PlayerHealth newHealth,
                out PlayerAttack newAttack))
            {
                data.Apply(newHealth, newAttack);
            }
            else
            {
                Debug.LogWarning(
                    "SceneFader: No unique active player " +
                    "in destination scene; player data " +
                    "was not restored."
                );
            }
        }

        // Fade back into gameplay.
        yield return Fade(1f, 0f);

        fading = false;
    }

    // -------- Fade Animation --------

    IEnumerator Fade(float from, float to)
    {
        group.blocksRaycasts = true;

        for (float t = 0f;
             t < fadeDuration;
             t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(
                from,
                to,
                t / fadeDuration
            );

            yield return null;
        }

        group.alpha = to;
        group.blocksRaycasts = to > 0f;
    }

    public static float Alpha =>
        instance != null ? instance.group.alpha : 0f;
}