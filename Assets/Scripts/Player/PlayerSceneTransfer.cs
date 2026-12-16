using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth), typeof(PlayerAttack))]
public class PlayerSceneTransfer : MonoBehaviour
{
    private PlayerHealth playerHealth;
    private PlayerAttack playerAttack;
    private WeaponInventory weaponInventory;

    private class PlayerData
    {
        public float health;
        public WeaponInventory.InventorySave inventory;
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
    }

    private static PlayerData savedData;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        playerAttack = GetComponent<PlayerAttack>();
        weaponInventory = GetComponent<WeaponInventory>();
    }

    private void Start()
    {
        RestorePlayerData();
    }

    public void SavePlayerData()
    {
        savedData = new PlayerData
        {
            health = playerHealth.CurrentHealth,
            inventory = weaponInventory != null ? weaponInventory.ExportState() : null,
            currentWeapon = playerAttack.currentWeapon,

            // Save melee weapon
            meleeDamage = playerAttack.meleeDamage,
            meleeRange = playerAttack.meleeRange,
            meleeAngle = playerAttack.meleeAngle,
            meleeCooldown = playerAttack.meleeCooldown,
            meleeWeaponSkin = playerAttack.meleeWeaponSkin,
            meleeHeightTolerance =
                playerAttack.meleeHeightTolerance,

            // Save ranged weapon
            rangedDamage = playerAttack.rangedDamage,
            rangedRange = playerAttack.rangedRange,
            rangedIsAuto = playerAttack.rangedIsAuto,
            rangedCooldown = playerAttack.rangedCooldown,
            rangedTotalAmmo = playerAttack.rangedTotalAmmo,
            rangedCurrentAmmo = playerAttack.rangedCurrentAmmo,
            rangedStorageAmmo = playerAttack.rangedStorageAmmo,
            rangedReloadTime = playerAttack.rangedReloadTime,
            rangedWeaponSkin = playerAttack.rangedWeaponSkin
        };
    }

    private void RestorePlayerData()
    {
        if (savedData == null) return;

        PlayerData data = savedData;

        // Restore health
        playerHealth.SetHealthForScene(data.health);

        // The new nine-slot format takes precedence over the old single-weapon save.
        if (weaponInventory != null && data.inventory != null)
        {
            weaponInventory.ImportState(data.inventory);
            savedData = null;
            return;
        }

        // Legacy restore (for scenes without WeaponInventory).
        // Restore melee weapon
        playerAttack.meleeWeaponChange(
            data.meleeDamage,
            data.meleeRange,
            data.meleeAngle,
            data.meleeCooldown,
            data.meleeWeaponSkin,
            data.meleeHeightTolerance
        );

        // Restore ranged weapon
        playerAttack.rangedWeaponChange(
            data.rangedDamage,
            data.rangedRange,
            data.rangedIsAuto,
            data.rangedCooldown,
            data.rangedTotalAmmo,
            data.rangedReloadTime,
            data.rangedWeaponSkin,
            data.rangedCurrentAmmo,
            data.rangedStorageAmmo
        );

        // Restore selected weapon
        playerAttack.SetWeapon(data.currentWeapon);

        savedData = null;
    }

    public void LoadNextScene(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError(
                "Scene is not available: " + sceneName, this
            );
            return;
        }

        SavePlayerData();

        SceneManager.LoadScene(sceneName);
    }

    public static void ClearSavedData()
    {
        savedData = null;
    }

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticData()
    {
        savedData = null;
    }
}