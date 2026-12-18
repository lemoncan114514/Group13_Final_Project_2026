using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 為飛行雜魚增加受擊與死亡粒子特效。
    /// 不修改既有血量、戰鬥、死亡邏輯；直接監聽 EnemyBase 已有的事件。
    /// 粒子在世界座標獨立建立，敵人被 Destroy 後仍會播完。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(FlyingMinionEnemy))]
    public sealed class FlyingEnemyVFX : MonoBehaviour
    {
        [Header("粒子特效 Prefab（拖曳 Particle System 預製物件）")]
        [SerializeField] private ParticleSystem hitEffectPrefab;
        [SerializeField] private ParticleSystem deathEffectPrefab;

        [Header("生成位置")]
        [Tooltip("可指定敵人身上的空物件（例如 VFX_Point）；不指定則使用下方偏移量。")]
        [SerializeField] private Transform effectPoint;
        [Tooltip("在未指定 Effect Point 時，以敵人的本地座標計算特效生成位置。")]
        [SerializeField] private Vector3 localEffectOffset = new Vector3(0f, 0.8f, 0f);

        [Header("自動清除（秒）")]
        [SerializeField, Min(0.1f)] private float hitEffectLifetime = 3f;
        [SerializeField, Min(0.1f)] private float deathEffectLifetime = 5f;

        [Header("受擊設定")]
        [Tooltip("勾選後，致命一擊會同時播放受擊與死亡特效。")]
        [SerializeField] private bool hitEffectOnFatalDamage = false;

        private FlyingMinionEnemy enemy;

        private void Awake()
        {
            enemy = GetComponent<FlyingMinionEnemy>();
        }

        private void OnEnable()
        {
            if (enemy == null) enemy = GetComponent<FlyingMinionEnemy>();
            if (enemy == null) return;

            enemy.onDamaged.AddListener(OnDamaged);
            enemy.onDeath.AddListener(OnDied);
        }

        private void OnDisable()
        {
            if (enemy == null) return;
            enemy.onDamaged.RemoveListener(OnDamaged);
            enemy.onDeath.RemoveListener(OnDied);
        }

        private void OnDamaged()
        {
            // EnemyBase 會先觸發 onDamaged，再觸發 onDeath；避免致命一擊重複噴兩種特效。
            if (!hitEffectOnFatalDamage && enemy.CurrentHealth <= 0f) return;
            SpawnEffect(hitEffectPrefab, hitEffectLifetime);
        }

        private void OnDied()
        {
            SpawnEffect(deathEffectPrefab, deathEffectLifetime);
        }

        private void SpawnEffect(ParticleSystem prefab, float lifetime)
        {
            if (prefab == null) return;

            Vector3 position = effectPoint != null
                ? effectPoint.position
                : transform.TransformPoint(localEffectOffset);

            // 不掛在敵人物件下，才不會隨敵人一起被刪掉。
            ParticleSystem instance = Instantiate(prefab, position, Quaternion.identity);
            instance.Play(true);
            Destroy(instance.gameObject, lifetime);
        }
    }
}
