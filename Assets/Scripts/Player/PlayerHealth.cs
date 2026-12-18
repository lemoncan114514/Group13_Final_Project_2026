using UnityEngine;
using UnityEngine.Events;
using FinalDemo.Enemies;

public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    private bool isDead = false;
    private PlayerDynamicDifficulty dynamicDifficulty;

    public float MaxHealth => maxHealth;
    public float CurrentHealth => currentHealth;
    public bool IsDead => isDead;

    public float HealthPercent =>
        currentHealth / maxHealth;

    [Header("Events")]
    public UnityEvent<float, float> onHealthChanged
        = new UnityEvent<float, float>();

    public UnityEvent onDamaged = new UnityEvent();
    public UnityEvent onDeath = new UnityEvent();

    private void Awake()
    {
        currentHealth = maxHealth;
        dynamicDifficulty = GetComponent<PlayerDynamicDifficulty>();
    }

    private void Start()
    {
        onHealthChanged.Invoke(currentHealth, maxHealth);
    }

    // 接收傷害
    public void TakeDamage(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        // Scale damage at the moment of impact (never alter incoming attacker data).
        float actualDamage = dynamicDifficulty != null && dynamicDifficulty.isActiveAndEnabled
            ? dynamicDifficulty.CalculateIncomingDamage(amount)
            : amount;

        currentHealth = Mathf.Max(
            0f, currentHealth - actualDamage
        );

        Debug.Log("Player took " + actualDamage + " damage");
        Debug.Log("Current HP: " + currentHealth);

        onHealthChanged.Invoke(currentHealth, maxHealth);
        onDamaged.Invoke();

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    // 恢復血量
    public void Heal(float amount)
    {
        if (isDead || amount <= 0f)
            return;

        currentHealth = Mathf.Min(
            maxHealth, currentHealth + amount
        );

        onHealthChanged.Invoke(currentHealth, maxHealth);
    }

    // 玩家死亡
    private void Die()
    {
        isDead = true;

        Debug.Log("Player is dead");

        onDeath.Invoke();

        // 在這裡加入玩家死亡後的邏輯
        // 例如停止移動、播放死亡動畫、
        // 顯示 Game Over 畫面等
    }
    
    public void SetHealthForScene(float health)
    {
        currentHealth = Mathf.Clamp(health, 0f, maxHealth);
    }
}