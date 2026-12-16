using UnityEngine;
using TMPro;

public class PlayerUI : MonoBehaviour
{
    [Header("Player Components")]
    public PlayerHealth playerHealth;
    public PlayerAttack playerAttack;

    [Header("UI Text")]
    public TMP_Text UIHealthText;
    public TMP_Text UIAmmoText;
    public TMP_Text UIWeaponText;

    private WeaponInventory weaponInventory;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerAttack == null)
            playerAttack = GetComponent<PlayerAttack>();

        if (playerAttack != null)
            weaponInventory = playerAttack.GetComponent<WeaponInventory>();
    }

    private void LateUpdate()
    {
        // 更新血量
        if (playerHealth != null && UIHealthText != null)
        {
            UIHealthText.text = Mathf.CeilToInt(
                Mathf.Max(0f, playerHealth.CurrentHealth)
            ).ToString();
        }

        if (playerAttack != null && UIAmmoText != null)
        {
            UIAmmoText.text =
                playerAttack.currentWeapon == PlayerAttack.WeaponType.Melee
                    ? "--"
                    : playerAttack.rangedCurrentAmmo + " / " +
                      playerAttack.rangedStorageAmmo;
        }

        if (UIWeaponText != null)
        {
            WeaponDefinition weapon =
                weaponInventory != null ? weaponInventory.CurrentWeapon : null;

            UIWeaponText.text = weapon != null
                ? "[" + weaponInventory.CurrentSlotNumber + "] " + weapon.displayName
                : string.Empty;
        }
    }
}