using UnityEngine;

public class AmmoPickup : PickupBase
{
    [Header("Ammo")]
    public AmmoType ammoType = AmmoType.Pistol;
    [Min(1)] public int amount = 24;
    [Tooltip("Off: stays on the floor while that ammo is full. On: a partial pickup leaves the rest behind.")]
    public bool keepRemainder = false;

    protected override bool Give(WeaponInventory inventory)
    {
        int accepted = inventory.AddAmmo(ammoType, amount);

        if (accepted <= 0)
            return false;

        if (keepRemainder && accepted < amount)
        {
            amount -= accepted;
            return false;
        }

        return true;
    }
}
