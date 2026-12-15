using UnityEngine;

[CreateAssetMenu(fileName = "W_NewWeapon", menuName = "Bug Out/Weapon Definition")]
public class WeaponDefinition : ScriptableObject
{
    public const int SlotCount = 9;

    [Header("General")]
    public string displayName = "Weapon";
    [Range(1, SlotCount)] public int slot = 1;
    public PlayerAttack.WeaponType kind = PlayerAttack.WeaponType.Gun;
    [Min(0)] public int skin = 0;

    [Header("Melee")]
    [Min(0f)] public float meleeDamage = 20f;
    [Min(0.01f)] public float meleeRange = 2f;
    [Range(0f, 360f)] public float meleeAngle = 100f;
    [Min(0f)] public float meleeCooldown = 600f;
    [Min(0f)] public float meleeHeightTolerance = 1.5f;

    [Header("Ranged")]
    public AmmoType ammoType = AmmoType.Pistol;
    [Min(0f)] public float rangedDamage = 10f;
    [Min(0.01f)] public float rangedRange = 30f;
    public bool rangedIsAuto = false;
    [Min(0f)] public float rangedCooldown = 200f;
    [Min(1)] public int magazineSize = 12;
    [Min(0f)] public float reloadTime = 1500f;

    public bool IsMelee => kind == PlayerAttack.WeaponType.Melee;
    public bool UsesAmmo => !IsMelee && ammoType != AmmoType.None;
    public int SlotIndex => Mathf.Clamp(slot, 1, SlotCount) - 1;

    public static WeaponDefinition CreateRuntimeMelee(
        string name,
        int slot,
        float damage,
        float range,
        float angle,
        float cooldown,
        int skin,
        float heightTolerance)
    {
        WeaponDefinition def = CreateInstance<WeaponDefinition>();
        def.name = name;
        def.displayName = name;
        def.slot = slot;
        def.kind = PlayerAttack.WeaponType.Melee;
        def.skin = skin;
        def.meleeDamage = damage;
        def.meleeRange = range;
        def.meleeAngle = angle;
        def.meleeCooldown = cooldown;
        def.meleeHeightTolerance = heightTolerance;
        def.ammoType = AmmoType.None;
        return def;
    }

    public static WeaponDefinition CreateRuntimeRanged(
        string name,
        int slot,
        AmmoType ammoType,
        float damage,
        float range,
        bool isAuto,
        float cooldown,
        int magazineSize,
        float reloadTime,
        int skin)
    {
        WeaponDefinition def = CreateInstance<WeaponDefinition>();
        def.name = name;
        def.displayName = name;
        def.slot = slot;
        def.kind = PlayerAttack.WeaponType.Gun;
        def.skin = skin;
        def.ammoType = ammoType;
        def.rangedDamage = damage;
        def.rangedRange = range;
        def.rangedIsAuto = isAuto;
        def.rangedCooldown = cooldown;
        def.magazineSize = Mathf.Max(1, magazineSize);
        def.reloadTime = reloadTime;
        return def;
    }
}
