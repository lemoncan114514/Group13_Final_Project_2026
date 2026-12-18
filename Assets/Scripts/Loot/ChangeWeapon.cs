using UnityEngine;

[DisallowMultipleComponent]
public class ChangeWeapon : MonoBehaviour
{
    [Header("Pickup Settings")]
    [Tooltip("0 = Melee, 1 = Ranged")]
    [Range(0, 1)] public int weaponType = 0;
    public bool equipImmediately = true;

    [Header("Melee Weapon")]
    [Min(0f)] public float meleeDamage = 20f;
    [Min(0.01f)] public float meleeRange = 2f;
    [Range(0f, 360f)] public float meleeAngle = 100f;
    [Min(0f)] public float meleeCooldown = 600f;
    [Min(0)] public int meleeWeaponSkin = 0;
    [Min(0f)] public float meleeHeightTolerance = 1.5f;

    [Header("Ranged Weapon")]
    [Min(0f)] public float rangedDamage = 10f;
    [Min(0.01f)] public float rangedRange = 30f;
    public bool rangedIsAuto = false;
    [Min(0f)] public float rangedCooldown = 200f;
    [Min(1)] public int rangedTotalAmmo = 12;
    [Min(0f)] public float rangedReloadTime = 1500f;
    [Tooltip("Camera kick per shot in degrees. Defaults to 5; 0 means none.")]
    [Min(0f)] public float rangedRecoilAngle = 5f;
    [Min(0)] public int rangedWeaponSkin = 0;
    [Min(-1)] public int rangedCurrentAmmo = -1;
    [Min(-1)] public int rangedStorageAmmo = 48;

    private bool pickedUp;

    private void OnTriggerEnter(Collider other)
    {
        if (pickedUp || !isActiveAndEnabled) return;
        if (weaponType != 0 && weaponType != 1) return;

        PlayerAttack playerAttack =
            other.GetComponentInParent<PlayerAttack>();

        if (playerAttack == null ||
            !playerAttack.isActiveAndEnabled)
        {
            return;
        }

        // Prevent duplicate pickups.
        pickedUp = true;

        if (weaponType == 0)
        {
            playerAttack.meleeWeaponChange(
                meleeDamage,
                meleeRange,
                meleeAngle,
                meleeCooldown,
                meleeWeaponSkin,
                meleeHeightTolerance
            );

            if (equipImmediately)
                playerAttack.SetWeapon(
                    PlayerAttack.WeaponType.Melee
                );
        }
        else
        {
            playerAttack.rangedWeaponChange(
                rangedDamage,
                rangedRange,
                rangedIsAuto,
                rangedCooldown,
                rangedTotalAmmo,
                rangedReloadTime,
                rangedWeaponSkin,
                rangedCurrentAmmo,
                rangedStorageAmmo,
                rangedRecoilAngle
            );

            if (equipImmediately)
                playerAttack.SetWeapon(
                    PlayerAttack.WeaponType.Gun
                );
        }

        Destroy(gameObject);
    }
}