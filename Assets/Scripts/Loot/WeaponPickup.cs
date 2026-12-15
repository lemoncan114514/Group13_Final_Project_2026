using UnityEngine;

public class WeaponPickup : PickupBase
{
    [Header("Weapon")]
    public WeaponDefinition weapon;
    [Tooltip("-1 = full magazine.")]
    [Min(-1)] public int magazineAmmo = -1;
    [Tooltip("Extra reserve rounds given with a new weapon.")]
    [Min(0)] public int bonusReserveAmmo = 30;
    [Tooltip("Reserve rounds given instead when the weapon is already owned. -1 = one magazine.")]
    [Min(-1)] public int duplicateAmmo = -1;
    public bool equipOnPickup = true;

    protected override bool Give(WeaponInventory inventory)
    {
        if (weapon == null)
            return false;

        bool isNew = inventory.AddWeapon(weapon, magazineAmmo, equipOnPickup);

        if (!weapon.UsesAmmo)
            return isNew;

        int ammo = isNew ? bonusReserveAmmo : (duplicateAmmo < 0 ? weapon.magazineSize : duplicateAmmo);
        int accepted = ammo > 0 ? inventory.AddAmmo(weapon.ammoType, ammo) : 0;

        return isNew || accepted > 0;
    }
}
