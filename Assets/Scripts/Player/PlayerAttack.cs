using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using FinalDemo.Enemies;

[DisallowMultipleComponent]
public class PlayerAttack : MonoBehaviour
{

    [Header("Weapon Sound Effects")]
    public PlayerWeaponSFXManager weaponSFXManager;

    [Min(0f)] public float attackTimer = 0f;

    private static readonly int AnimUiWeaponType =
    Animator.StringToHash("weaponType");

    private static readonly int AnimUiMeleeSkin =
        Animator.StringToHash("meleeSkin");

    private static readonly int AnimUiRangedSkin =
        Animator.StringToHash("rangedSkin");

    private static readonly int AnimUiAttackTimer =
        Animator.StringToHash("attackTimer");

    private static readonly int AnimUiIsAttack =
        Animator.StringToHash("isAttack");

    private static readonly int AnimUiIsReload =
        Animator.StringToHash("isReload");

    private bool attackAnimationActive;

    public enum WeaponType
    {
        Gun = 0,
        Melee = 1
    }

    [Header("Weapon")]
    public WeaponType currentWeapon = WeaponType.Gun;
    [Min(0)] public int meleeWeaponSkin = 0;
    [Min(0)] public int rangedWeaponSkin = 0;

    [Header("Ranged")]
    [SerializeField] private Camera aimCamera;
    [Tooltip("Optional muzzle. If empty, use player position + muzzleHeight.")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private float muzzleHeight = 1f;
    [FormerlySerializedAs("gunDamage"), Min(0f)] public float rangedDamage = 10f;
    [FormerlySerializedAs("gunRange"), Min(0.01f)] public float rangedRange = 30f;
    public bool rangedIsAuto = false;
    [Tooltip("Time between shots, in milliseconds.")]
    [Min(0f)] public float rangedCooldown = 200f;
    [Tooltip("Magazine capacity, not reserve ammunition.")]
    [Min(1)] public int rangedTotalAmmo = 12;
    [Min(0)] public int rangedCurrentAmmo = 12;
    [Tooltip("Reserve rounds outside the magazine, available for reloading.")]
    [Min(0)] public int rangedStorageAmmo = 48;
    [Tooltip("Reload duration, in milliseconds.")]
    [Min(0f)] public float rangedReloadTime = 1500f;
    [SerializeField, Min(0.01f)] private float cameraRayDistance = 200f;
    [Tooltip("Include enemies, ground and obstacles; exclude player and attack hitboxes if possible.")]
    [FormerlySerializedAs("gunHitMask")]
    [SerializeField] private LayerMask rangedHitMask = ~0;

    [Header("Melee")]
    [Tooltip("Optional world-space facing reference. SetFacingDirection overrides this.")]
    [SerializeField] private Transform facingReference;
    [Min(0f)] public float meleeDamage = 20f;
    [Min(0.01f)] public float meleeRange = 2f;
    [Range(0f, 360f)] public float meleeAngle = 100f;
    [Min(0f)] public float meleeHeightTolerance = 1.5f;
    [Tooltip("Time between swings, in milliseconds (old version used seconds).")]
    [Min(0f)] public float meleeCooldown = 600f;
    [Tooltip("Include enemy body collider layers.")]
    [SerializeField] private LayerMask meleeHitMask = ~0;

    [Header("Canvas weapon animation")]
    [SerializeField] private Animator weaponAnimator;
    private static readonly int AnimWeaponType = Animator.StringToHash("WeaponType");
    private static readonly int AnimMeleeSkin = Animator.StringToHash("MeleeWeaponSkin");
    private static readonly int AnimRangedSkin = Animator.StringToHash("RangedWeaponSkin");
    private static readonly int AnimMeleeAttack = Animator.StringToHash("MeleeAttack");
    private static readonly int AnimRangedAttack = Animator.StringToHash("RangedAttack");
    private static readonly int AnimGunAttack = Animator.StringToHash("GunAttack"); // legacy fallback
    private static readonly int AnimRangedReload = Animator.StringToHash("RangedReload");
    private static readonly int AnimRangedIsReloading = Animator.StringToHash("RangedIsReloading");

    private float nextAttackTime;
    private int lastAttackFrame = -1;
    private bool attackHeld;
    private bool isReloading;
    private float reloadFinishTime;
    private WeaponType observedWeapon;
    private Vector3 facingOverride;
    private readonly HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();
    private readonly Dictionary<int, AnimatorControllerParameterType> animatorParams =
        new Dictionary<int, AnimatorControllerParameterType>();
    private Animator cachedAnimator;
    private RuntimeAnimatorController cachedController;

    private WeaponData equippedData;
    private PlayerHealth cachedHealth;
    private bool IsPlayerDead => cachedHealth != null && cachedHealth.IsDead;

    // Exposed to WeaponInventory: cancel reload, held fire and animation triggers
    // before changing weapons, even when switching Gun -> Gun.
    public void CancelActionsForWeaponSwitch()
    {
        attackHeld = false;
        CancelReload();
        ResetAttackAnimations();
        ResetAnimTrigger(AnimRangedReload);
    }

    public void SetEquippedWeaponData(WeaponData data)
    {
        equippedData = data;
    }

    public bool IsReloading => isReloading;
    public float ReloadRemainingMs => isReloading
        ? Mathf.Max(0f, reloadFinishTime - Time.time) * 1000f : 0f;

    private void Awake()
    {
        ClampAmmo();
        cachedHealth = GetComponent<PlayerHealth>();
        observedWeapon = currentWeapon;

        if (weaponSFXManager == null)
        {
            weaponSFXManager =
                GetComponent<PlayerWeaponSFXManager>();
        }
    }

    private void Start()
    {
        SyncWeaponAnimation();
    }

    private void Update()
    {
        if (IsPlayerDead) { CancelActionsForWeaponSwitch(); return; }
        ObserveWeaponChange();
        ClampAmmo();
        if (isReloading && Time.time >= reloadFinishTime)
            FinishReload();

        // Input events set/clear attackHeld. Update only schedules automatic fire.
        // It does not poll mouse buttons or keyboard keys.
        if (attackHeld && currentWeapon == WeaponType.Gun && rangedIsAuto)
            Attack();

        SyncWeaponAnimation();
    }

    private void OnDisable()
    {
        attackHeld = false;
        CancelReload();
        ResetAttackAnimations();
        ResetAnimTrigger(AnimRangedReload);
    }

    private void OnValidate()
    {
        ClampAmmo();
    }

    private void ClampAmmo()
    {
        rangedTotalAmmo = Mathf.Max(1, rangedTotalAmmo);
        rangedCurrentAmmo = Mathf.Clamp(rangedCurrentAmmo, 0, rangedTotalAmmo);
        rangedStorageAmmo = Mathf.Max(0, rangedStorageAmmo);
    }

    // -------- Player Input: Behavior = Invoke Unity Events --------
    // Attack: Button, <Mouse>/leftButton, default Press Only.
    public void OnAttack(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            attackHeld = false;
            return;
        }
        if (!context.performed || !isActiveAndEnabled || IsPlayerDead) return;
        ObserveWeaponChange();
        if (attackHeld) return;
        attackHeld = true;
        Attack();
    }

    // Legacy input callbacks: kept for existing PlayerInput event references.
    // When WeaponInventory exists, IT owns all weapon switching. These old
    // callbacks intentionally do nothing to avoid fighting the 1-9 bindings.
    public void OnSelectRanged(InputAction.CallbackContext context)
    {
        if (!context.performed || !isActiveAndEnabled) return;
        if (GetComponent<WeaponInventory>() != null) return;
        SetWeapon(WeaponType.Gun);
    }

    public void OnSelectMelee(InputAction.CallbackContext context)
    {
        if (!context.performed || !isActiveAndEnabled) return;
        if (GetComponent<WeaponInventory>() != null) return;
        SetWeapon(WeaponType.Melee);
    }

    // Reload: Button, <Keyboard>/r.
    public void OnReload(InputAction.CallbackContext context)
    {
        if (context.performed && isActiveAndEnabled) Reload();
    }

    // -------- Public API for other scripts --------
    // Change the equipped melee weapon's data without selecting its slot.
    public void meleeWeaponChange(float damage, float range, float angle,
        float cooldown, int skin, float heightTolerance = 1.5f)
    {
        meleeDamage = Mathf.Max(0f, damage);
        meleeRange = Mathf.Max(0.01f, range);
        meleeAngle = Mathf.Clamp(angle, 0f, 360f);
        meleeCooldown = Mathf.Max(0f, cooldown); // ms
        meleeWeaponSkin = Mathf.Max(0, skin);
        meleeHeightTolerance = Mathf.Max(0f, heightTolerance);
        if (currentWeapon == WeaponType.Melee)
        {
            attackHeld = false;
            ResetAttackAnimations();
        }
        SyncWeaponAnimation();
    }

    // Change ranged weapon data without selecting its slot.
    // currentAmmo = -1 loads the new magazine fully; otherwise preserve supplied ammo.
    // storageAmmo = -1 keeps the existing reserve; otherwise replaces it.
    public void rangedWeaponChange(float damage, float range, bool isAuto,
        float cooldown, int totalAmmo, float reloadTime, int skin,
        int currentAmmo = -1, int storageAmmo = -1)
    {
        CancelReload();
        if (currentWeapon == WeaponType.Gun)
        {
            attackHeld = false;
            ResetAttackAnimations();
        }
        rangedDamage = Mathf.Max(0f, damage);
        rangedRange = Mathf.Max(0.01f, range);
        rangedIsAuto = isAuto;
        rangedCooldown = Mathf.Max(0f, cooldown); // ms
        rangedTotalAmmo = Mathf.Max(1, totalAmmo);
        rangedCurrentAmmo = currentAmmo < 0 ? rangedTotalAmmo : currentAmmo;
        if (storageAmmo >= 0) rangedStorageAmmo = storageAmmo;
        rangedReloadTime = Mathf.Max(0f, reloadTime); // ms
        rangedWeaponSkin = Mathf.Max(0, skin);
        ClampAmmo();
        SyncWeaponAnimation();
    }

    public void SetWeapon(WeaponType weapon)
    {
        currentWeapon = weapon;
        ObserveWeaponChange();
        SyncWeaponAnimation();
    }

    private void ObserveWeaponChange()
    {
        // Also handles other scripts writing the public currentWeapon directly.
        if (observedWeapon == currentWeapon) return;
        observedWeapon = currentWeapon;
        attackHeld = false; // require a fresh press when switching slots
        CancelReload(); // interrupted reload does not grant ammo
        ResetAttackAnimations();
        ResetAnimTrigger(AnimRangedReload);
        // Keep the existing attack deadline so switching cannot bypass cooldown.
    }

    public void SetFacingDirection(Vector3 direction)
    {
        direction.y = 0f;
        if (direction.sqrMagnitude > 0.0001f)
            facingOverride = direction.normalized;
    }

    public void Attack()
    {
        if (currentWeapon == WeaponType.Melee)
        {
            TryAttack(Vector2.zero);
            return;
        }
        if (Mouse.current != null)
            TryAttack(Mouse.current.position.ReadValue());
    }

    // True means an attack was performed, even if it did not hit an enemy.
    public bool TryAttack(Vector2 screenPosition)
    {
        if (!isActiveAndEnabled || IsPlayerDead) return false;
        ObserveWeaponChange();
        if (Time.time < nextAttackTime || lastAttackFrame == Time.frameCount)
            return false;

        switch (currentWeapon)
        {
            case WeaponType.Gun:
                ClampAmmo();
                if (isReloading || rangedCurrentAmmo <= 0) return false;
                Camera cam = aimCamera != null ? aimCamera : Camera.main;
                if (cam == null)
                {
                    Debug.LogWarning("PlayerAttack: No aiming camera assigned.", this);
                    return false;
                }
                rangedCurrentAmmo--;
                RegisterAttack(rangedCooldown);
                PlayRangedAttackAnimation();

                if (weaponSFXManager != null)
                {
                    weaponSFXManager.PlayWeaponSFX(
                        0, rangedWeaponSkin
                    );
                }

                if (equippedData != null)
                {
                    switch (equippedData.attackMode)
                    {
                        case WeaponData.AttackMode.Shotgun:
                            ShotgunAttack(cam, equippedData); break;
                        case WeaponData.AttackMode.FlameCone:
                            FlameAttack(cam, equippedData); break;
                        case WeaponData.AttackMode.ChemicalProjectile:
                            ChemicalAttack(cam, equippedData); break;
                        default:
                            GunAttack(cam, screenPosition); break;
                    }
                }
                else GunAttack(cam, screenPosition);
                return true;

            case WeaponType.Melee:
                RegisterAttack(meleeCooldown);
                PlayMeleeAttackAnimation();

                if (weaponSFXManager != null)
                {
                    weaponSFXManager.PlayWeaponSFX(
                        1, meleeWeaponSkin
                    );
                }

                MeleeAttack();
                return true;

            default:
                return false;
        }
    }

    private void RegisterAttack(float cooldownMs)
    {
        attackTimer = Mathf.Max(0f, cooldownMs);
        nextAttackTime = Time.time + Mathf.Max(0f, cooldownMs) / 1000f;
        lastAttackFrame = Time.frameCount;
        SyncWeaponAnimation();
    }

    // -------- Reload --------
    public void Reload()
    {
        TryReload();
    }

    public bool TryReload()
    {
        if (!isActiveAndEnabled || IsPlayerDead) return false;
        ObserveWeaponChange();
        ClampAmmo();
        if (currentWeapon != WeaponType.Gun || isReloading ||
            rangedCurrentAmmo >= rangedTotalAmmo || rangedStorageAmmo <= 0) return false;

        isReloading = true;
        reloadFinishTime = Time.time + Mathf.Max(0f, rangedReloadTime) / 1000f;
        ResetAttackAnimations();
        SyncWeaponAnimation();
        SetAnimTrigger(AnimRangedReload);

        if (weaponSFXManager != null)
        {
            weaponSFXManager.PlayWeaponSFX(
                2, rangedWeaponSkin
            );
        }

        if (rangedReloadTime <= 0f) FinishReload();
        return true;
    }

    private void FinishReload()
    {
        if (!isReloading) return;
        ClampAmmo();

        // Transfer only the available reserve rounds needed by the magazine.
        int missingAmmo = rangedTotalAmmo - rangedCurrentAmmo;
        int ammoToLoad = Mathf.Min(missingAmmo, rangedStorageAmmo);
        rangedCurrentAmmo += ammoToLoad;
        rangedStorageAmmo -= ammoToLoad;
        isReloading = false;
        reloadFinishTime = 0f;
        SyncWeaponAnimation();
    }

    private void CancelReload()
    {
        if (!isReloading) return;
        isReloading = false;
        reloadFinishTime = 0f;
        ResetAnimTrigger(AnimRangedReload);
        SyncWeaponAnimation();
    }

    // -------- Damage detection: original two-ray gun and melee sector --------
    private void GunAttack(Camera cam, Vector2 screenPosition)
    {
        // FPS has locked cursor: crosshair is always the viewport center.
        Ray crosshairRay = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 target = crosshairRay.origin + crosshairRay.direction *
                         Mathf.Min(cameraRayDistance, rangedRange);
        if (FirstHit(crosshairRay, cameraRayDistance, rangedHitMask, out RaycastHit aimHit))
            target = aimHit.point;

        // Preserve the existing muzzle-aware two-ray shooting model.
        Vector3 origin = firePoint != null ? firePoint.position :
                         transform.position + Vector3.up * muzzleHeight;
        Vector3 direction = target - origin;
        if (direction.sqrMagnitude < 0.000001f) direction = cam.transform.forward;
        Ray shotRay = new Ray(origin, direction.normalized);
        if (FirstHit(shotRay, rangedRange, rangedHitMask, out RaycastHit shotHit)
            && DamageUtility.IsEnemy(shotHit.collider))
            DamageUtility.ApplyDamage(shotHit.collider.gameObject, rangedDamage);
    }

    private void ShotgunAttack(Camera cam, WeaponData data)
    {
        Vector3 origin = firePoint != null ? firePoint.position : cam.transform.position;
        Vector3 forward = cam.transform.forward;
        for (int i = 0; i < data.shotgunPellets; i++)
        {
            Vector2 spread = Random.insideUnitCircle * Mathf.Tan(data.shotgunSpreadDegrees * Mathf.Deg2Rad);
            Vector3 direction = (forward + cam.transform.right * spread.x + cam.transform.up * spread.y).normalized;
            if (FirstHit(new Ray(origin, direction), rangedRange, rangedHitMask, out RaycastHit hit))
            {
                EnemyBase enemy = hit.collider.GetComponentInParent<EnemyBase>();
                if (enemy != null && !enemy.IsDead)
                {
                    // Distinct pellets can damage the same enemy, as in a shotgun.
                    DamageUtility.ApplyDamage(enemy.gameObject, rangedDamage / data.shotgunPellets);
                }
            }
        }
    }

    private void FlameAttack(Camera cam, WeaponData data)
    {
        Vector3 origin = cam.transform.position;
        Vector3 forward = cam.transform.forward;
        Collider[] hits = Physics.OverlapSphere(origin, rangedRange, rangedHitMask,
            QueryTriggerInteraction.Ignore);
        HashSet<EnemyBase> damaged = new HashSet<EnemyBase>();
        foreach (Collider hit in hits)
        {
            EnemyBase enemy = hit.GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy.IsDead || !damaged.Add(enemy)) continue;
            Vector3 toEnemy = hit.bounds.center - origin;
            if (Vector3.Angle(forward, toEnemy) > data.coneAngle * 0.5f) continue;
            if (FirstHit(new Ray(origin, toEnemy.normalized), toEnemy.magnitude,
                rangedHitMask, out RaycastHit blockage) &&
                blockage.collider.GetComponentInParent<EnemyBase>() != enemy) continue;
            DamageUtility.ApplyDamage(enemy.gameObject, rangedDamage);
        }
    }

    private void ChemicalAttack(Camera cam, WeaponData data)
    {
        Vector3 origin = firePoint != null ? firePoint.position :
            cam.transform.position + cam.transform.forward * 0.65f;
        Vector3 direction = cam.transform.forward;
        GameObject projectile = data.projectilePrefab != null ?
            Instantiate(data.projectilePrefab, origin, Quaternion.LookRotation(direction)) :
            GameObject.CreatePrimitive(PrimitiveType.Sphere);
        if (data.projectilePrefab == null)
        {
            projectile.name = "ChemicalProjectile_Runtime";
            projectile.transform.position = origin;
            projectile.transform.localScale = Vector3.one * 0.25f;
        }
        Collider projectileCollider = projectile.GetComponent<Collider>();
        if (projectileCollider == null) projectileCollider = projectile.AddComponent<SphereCollider>();
        projectileCollider.isTrigger = true;
        ChemicalProjectile behavior = projectile.GetComponent<ChemicalProjectile>();
        if (behavior == null) behavior = projectile.AddComponent<ChemicalProjectile>();
        behavior.Launch(direction, data.projectileSpeed, rangedDamage, data.explosionRadius,
            rangedRange, rangedHitMask, transform);
    }

    private bool FirstHit(Ray ray, float distance, LayerMask mask, out RaycastHit closest)
    {
        closest = default(RaycastHit);
        float best = float.PositiveInfinity;
        foreach (RaycastHit hit in Physics.RaycastAll(ray, distance, mask,
                     QueryTriggerInteraction.Ignore))
        {
            if (hit.collider.transform.IsChildOf(transform)) continue;
            if (hit.distance >= best) continue;
            best = hit.distance;
            closest = hit;
        }
        return closest.collider != null;
    }

    private Vector3 FacingDirection()
    {
        Vector3 dir = facingOverride.sqrMagnitude > 0.0001f ? facingOverride
            : (facingReference != null ? facingReference.forward : transform.forward);
        dir.y = 0f;
        return dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector3.forward;
    }

    private void MeleeAttack()
    {
        Vector3 origin = transform.position;
        Vector3 facing = FacingDirection();
        hitEnemies.Clear();

        Vector3 bottom = origin - Vector3.up * meleeHeightTolerance;
        Vector3 top = origin + Vector3.up * meleeHeightTolerance;
        Collider[] hits = Physics.OverlapCapsule(bottom, top, meleeRange,
            meleeHitMask, QueryTriggerInteraction.Ignore);

        foreach (Collider hit in hits)
        {
            EnemyBase enemy = hit.GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy.IsDead || hitEnemies.Contains(enemy)) continue;

            Vector3 offset = enemy.transform.position - origin;
            if (Mathf.Abs(offset.y) > meleeHeightTolerance) continue;
            offset.y = 0f;
            if (offset.sqrMagnitude > meleeRange * meleeRange) continue;
            if (offset.sqrMagnitude > 0.0001f &&
                Vector3.Angle(facing, offset) > meleeAngle * 0.5f) continue;

            hitEnemies.Add(enemy);
            DamageUtility.ApplyDamage(enemy.gameObject, meleeDamage);
        }
    }

    // -------- Canvas Animator --------
    private bool HasAnimParam(int id, AnimatorControllerParameterType type)
    {
        if (weaponAnimator == null || weaponAnimator.runtimeAnimatorController == null ||
            !weaponAnimator.isActiveAndEnabled) return false;
        if (cachedAnimator != weaponAnimator ||
            cachedController != weaponAnimator.runtimeAnimatorController || animatorParams.Count == 0)
        {
            cachedAnimator = weaponAnimator;
            cachedController = weaponAnimator.runtimeAnimatorController;
            animatorParams.Clear();
            foreach (AnimatorControllerParameter p in weaponAnimator.parameters)
                animatorParams[p.nameHash] = p.type;
        }
        return animatorParams.TryGetValue(id, out AnimatorControllerParameterType actual) && actual == type;
    }

    private void SetAnimInt(int id, int value)
    {
        if (HasAnimParam(id, AnimatorControllerParameterType.Int))
            weaponAnimator.SetInteger(id, value);
    }

    private void SetAnimFloat(int id, float value)
    {
        if (HasAnimParam(id, AnimatorControllerParameterType.Float))
        {
            weaponAnimator.SetFloat(id, value);
        }
    }

    private void SetAnimBool(int id, bool value)
    {
        if (HasAnimParam(id, AnimatorControllerParameterType.Bool))
            weaponAnimator.SetBool(id, value);
    }

    private void SetAnimTrigger(int id)
    {
        if (HasAnimParam(id, AnimatorControllerParameterType.Trigger))
            weaponAnimator.SetTrigger(id);
    }

    private void ResetAnimTrigger(int id)
    {
        if (HasAnimParam(id, AnimatorControllerParameterType.Trigger))
            weaponAnimator.ResetTrigger(id);
    }

    private void SyncWeaponAnimation()
    {
        if (isReloading)
        {
            attackTimer = 0f;
        }
        else if (attackTimer > 0f &&
                lastAttackFrame != Time.frameCount)
        {
            attackTimer = Mathf.Max(
                0f, nextAttackTime - Time.time
            ) * 1000f;
        }

        SetAnimInt(AnimUiWeaponType, (int)currentWeapon);
        SetAnimInt(AnimUiMeleeSkin, meleeWeaponSkin);
        SetAnimInt(AnimUiRangedSkin, rangedWeaponSkin);

        SetAnimFloat(AnimUiAttackTimer, attackTimer);

        SetAnimBool(
            AnimUiIsAttack,
            attackTimer > 0f && !isReloading
        );

        SetAnimBool(
            AnimUiIsReload,
            isReloading && currentWeapon == WeaponType.Gun
        );

        // 其餘舊版動畫相容邏輯保留
    }

    private void ResetAttackAnimations()
    {
        ResetAnimTrigger(AnimMeleeAttack);
        ResetAnimTrigger(AnimRangedAttack);
        ResetAnimTrigger(AnimGunAttack);
    }

    private void PlayRangedAttackAnimation()
    {
        ResetAttackAnimations();
        ResetAnimTrigger(AnimRangedReload);
        // Prefer new RangedAttack; keep existing GunAttack controllers compatible.
        if (HasAnimParam(AnimRangedAttack, AnimatorControllerParameterType.Trigger))
            SetAnimTrigger(AnimRangedAttack);
        else
            SetAnimTrigger(AnimGunAttack);
    }

    private void PlayMeleeAttackAnimation()
    {
        ResetAttackAnimations();
        ResetAnimTrigger(AnimRangedReload);
        SetAnimTrigger(AnimMeleeAttack);
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 origin = transform.position;
        Vector3 facing = FacingDirection();
        Gizmos.color = Color.red;
        const int segments = 32;
        Vector3 first = origin + Quaternion.AngleAxis(-meleeAngle * 0.5f,
            Vector3.up) * facing * meleeRange;
        Vector3 previous = first;
        Gizmos.DrawLine(origin, first);
        for (int i = 1; i <= segments; i++)
        {
            float angle = -meleeAngle * 0.5f + meleeAngle * i / segments;
            Vector3 point = origin + Quaternion.AngleAxis(angle, Vector3.up) * facing * meleeRange;
            Gizmos.DrawLine(previous, point);
            previous = point;
        }
        Gizmos.DrawLine(previous, origin);
    }
}
