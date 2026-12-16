using UnityEngine;

// Configuration asset; each equipped weapon has its own runtime ammo in WeaponInventory.
[CreateAssetMenu(menuName = "BugOutbreak/Weapon Data", fileName = "WeaponData")]
public class WeaponData : ScriptableObject
{
  public enum AmmoKind { Light, Bullet, Fire, Chemical }
  public enum AttackMode { Hitscan, Shotgun, FlameCone, ChemicalProjectile }

  [Header("Identification")]
  [Range(1, 9)] public int fixedSlot = 1;
  public string weaponId = "pistol";
  public string displayName = "Pistol";
  public PlayerAttack.WeaponType weaponType = PlayerAttack.WeaponType.Gun;
  [Min(0)] public int animationSkin;

  [Header("Ranged settings (time in milliseconds)")]
  [Min(0)] public float damage = 10f;
  [Min(0.01f)] public float range = 30f;
  public bool automatic;
  [Min(0)] public float cooldownMs = 200f;
  [Min(1)] public int magazineCapacity = 12;
  [Min(0)] public int startingReserve = 48;
  [Min(0)] public float reloadMs = 1500f;
  public AmmoKind ammoKind = AmmoKind.Light;

  [Header("Unique ranged behavior")]
  public AttackMode attackMode = AttackMode.Hitscan;
  [Range(1, 20)] public int shotgunPellets = 6;
  [Range(0f, 25f)] public float shotgunSpreadDegrees = 10f;
  [Range(1f, 150f)] public float coneAngle = 65f;
  [Min(0.1f)] public float projectileSpeed = 18f;
  [Min(0.1f)] public float explosionRadius = 3f;
  public GameObject projectilePrefab;

  [Header("Melee settings")]
  [Range(0, 360)] public float meleeAngle = 100f;
  [Min(0)] public float meleeHeightTolerance = 1.5f;

  [Header("Optional first-person weapon model")]
  public GameObject viewPrefab;
}
