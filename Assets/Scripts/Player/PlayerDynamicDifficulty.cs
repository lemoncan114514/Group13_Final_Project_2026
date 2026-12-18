using UnityEngine;

/// <summary>
/// Dynamic combat scaling based on the player's current health and magazine ammo.
/// Does not change PlayerAttack's saved/base weapon damage fields.
/// Attach to the same GameObject as PlayerHealth and PlayerAttack.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(PlayerHealth), typeof(PlayerAttack))]
public class PlayerDynamicDifficulty : MonoBehaviour
{
    [Header("Incoming Damage (Low Health Protection)")]
    [Tooltip("Flat part of received-damage multiplier. Default: 0.3")]
    [Min(0f)] public float BaseDamageAmplifier = 0.3f;

    [Tooltip("Additional received-damage multiplier times current HP percentage. Default: 0.7")]
    [Min(0f)] public float DynamicDamageAmplifier = 0.7f;

    [Header("Outgoing Damage (Keep Weapon Base Stats Intact)")]
    [Tooltip("Bonus ranged damage coefficient: 1 + coefficient / shots remaining BEFORE firing.")]
    [Min(0f)] public float RangedAttackLowAmmoAmplifier = 2f;

    [Tooltip("Bonus melee damage coefficient: 1 + coefficient * missing-HP percentage.")]
    [Min(0f)] public float MeleeAttackLowHealthAmplifier = 5f;

    [Header("Kill Reward")]
    [Tooltip("Fraction of missing health restored on a kill made by the player's weapon.")]
    [Range(0f, 1f)] public float HealthRewardAmplifier = 0.03f;

    private PlayerHealth playerHealth;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
    }

    /// <summary>Calculate actual damage received using health BEFORE this hit.</summary>
    public float CalculateIncomingDamage(float originalDamage)
    {
        if (originalDamage <= 0f) return 0f;
        float healthPercentage = GetHealthPercentage();
        return originalDamage * Mathf.Max(0f,
            BaseDamageAmplifier + DynamicDamageAmplifier * healthPercentage);
    }

    /// <summary>Calculate shot damage using ammunition BEFORE the bullet was consumed.
    /// No shot can occur at 0 ammo; defensive clamp ensures no division by zero.
    /// </summary>
    public float CalculateRangedDamage(float originalDamage, int remainingAmmoBeforeShot)
    {
        if (originalDamage <= 0f) return 0f;
        int remainingAmmo = Mathf.Max(1, remainingAmmoBeforeShot);
        return originalDamage * (1f + RangedAttackLowAmmoAmplifier / remainingAmmo);
    }

    /// <summary>Calculate melee hit damage using current missing-HP ratio.</summary>
    public float CalculateMeleeDamage(float originalDamage)
    {
        if (originalDamage <= 0f) return 0f;
        return originalDamage *
            (1f + MeleeAttackLowHealthAmplifier * (1f - GetHealthPercentage()));
    }

    /// <summary>Call exactly once for each enemy actually killed by the player's weapon.</summary>
    public void RewardEnemyKill()
    {
        if (playerHealth == null || playerHealth.IsDead) return;

        float missingHealth = Mathf.Max(0f,
            playerHealth.MaxHealth - playerHealth.CurrentHealth);
        float heal = missingHealth * HealthRewardAmplifier;
        if (heal > 0f) playerHealth.Heal(heal);
    }

    private float GetHealthPercentage()
    {
        if (playerHealth == null || playerHealth.MaxHealth <= 0f) return 0f;
        return Mathf.Clamp01(playerHealth.CurrentHealth / playerHealth.MaxHealth);
    }

    private void OnValidate()
    {
        BaseDamageAmplifier = Mathf.Max(0f, BaseDamageAmplifier);
        DynamicDamageAmplifier = Mathf.Max(0f, DynamicDamageAmplifier);
        RangedAttackLowAmmoAmplifier = Mathf.Max(0f, RangedAttackLowAmmoAmplifier);
        MeleeAttackLowHealthAmplifier = Mathf.Max(0f, MeleeAttackLowHealthAmplifier);
        HealthRewardAmplifier = Mathf.Clamp01(HealthRewardAmplifier);
    }
}
