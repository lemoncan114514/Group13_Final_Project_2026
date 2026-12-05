using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 遠程敵人的子彈。
    /// 使用 Trigger Collider + Kinematic Rigidbody，用 OnTriggerEnter 判定命中，
    /// 所以之後組長設定的 Collision Layer 矩陣可以直接控制子彈會撞到什麼。
    /// 會穿過其他敵人（不會誤傷隊友），也會忽略其他 Trigger（例如拾取物範圍）。
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(Collider))]
    public class EnemyProjectile : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damage = 10f;
        [SerializeField, Min(0.1f)] private float speed = 18f;
        [Tooltip("幾秒後自動消失")]
        [SerializeField, Min(0.1f)] private float lifetime = 5f;
        [Tooltip("命中時生成的特效（可留空）")]
        [SerializeField] private GameObject hitEffectPrefab;

        private Rigidbody rb;
        private GameObject owner;
        private bool consumed;

        public float Damage => damage;
        public GameObject Owner => owner;

        /// <summary>由 RangedEnemy 在生成後呼叫。</summary>
        public void Init(float damageAmount, float moveSpeed, GameObject shooter)
        {
            damage = damageAmount;
            speed = moveSpeed;
            owner = shooter;
        }

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            GetComponent<Collider>().isTrigger = true;
        }

        private void Start()
        {
            Destroy(gameObject, lifetime);
        }

        private void FixedUpdate()
        {
            rb.MovePosition(rb.position + transform.forward * (speed * Time.fixedDeltaTime));
        }

        private void OnTriggerEnter(Collider other)
        {
            if (consumed || other.isTrigger) return;
            if (owner != null && other.transform.IsChildOf(owner.transform)) return;
            if (DamageUtility.IsEnemy(other)) return;
            if (other.GetComponentInParent<EnemyProjectile>() != null) return;

            consumed = true;
            DamageUtility.ApplyDamage(other.gameObject, damage);

            if (hitEffectPrefab != null)
                Instantiate(hitEffectPrefab, transform.position, Quaternion.LookRotation(-transform.forward));

            Destroy(gameObject);
        }
    }
}
