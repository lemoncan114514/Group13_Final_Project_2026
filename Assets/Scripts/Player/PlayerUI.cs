using UnityEngine;
using TMPro;

[DefaultExecutionOrder(200)]
public class PlayerUI : MonoBehaviour
{
    [Header("Player Components")]
    public PlayerHealth playerHealth;
    public PlayerAttack playerAttack;
    public WeaponInventory weaponInventory;

    [Header("UI Text")]
    public TMP_Text UIHealthText;
    public TMP_Text UIAmmoText;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>() ?? GetComponentInParent<PlayerHealth>();

        if (playerAttack == null)
            playerAttack = GetComponent<PlayerAttack>() ?? GetComponentInParent<PlayerAttack>();
        if (weaponInventory == null)
            weaponInventory = GetComponent<WeaponInventory>() ?? GetComponentInParent<WeaponInventory>();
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

        // 更新彈藥
        if (UIAmmoText != null)
        {
            if (weaponInventory != null && weaponInventory.EquippedWeapon != null)
            {
                UIAmmoText.text = weaponInventory.EquippedWeapon.weaponType == PlayerAttack.WeaponType.Melee
                    ? "-- / --"
                    : weaponInventory.Equipped.magazine + " / " + weaponInventory.Equipped.reserve;
            }
            else if (playerAttack != null)
                UIAmmoText.text = playerAttack.currentWeapon == PlayerAttack.WeaponType.Melee
                    ? "-- / --" : playerAttack.rangedCurrentAmmo + " / " + playerAttack.rangedStorageAmmo;
            else UIAmmoText.text = "-- / --";
        }
    }
}