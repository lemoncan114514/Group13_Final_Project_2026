using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 大範圍毒霧敵人 (Enemy_Toxic，放屁蟲，又稱投彈甲蟲)。
    /// 自己不太會打人，而是在地上製造毒霧區域，逼玩家走位。
    ///
    /// 依玩家距離切換行為：
    ///   距離 > spitRange                → 靠近
    ///   keepAwayDistance ~ spitRange    → 停下，對玩家「目前位置」吐毒彈 (AttackType = 1)
    ///                                     地上先出現預警圈，毒彈落地後變成毒霧
    ///   距離 ≤ keepAwayDistance         → 邊退邊吐；如果玩家貼到 burstTriggerDistance 以內，
    ///                                     而且毒霧爆發冷卻好了 → 原地蓄力，然後以自己為中心噴出大範圍毒霧 (AttackType = 2)
    ///   死亡時                          → 原地留下一團毒霧（deathCloud）
    /// </summary>
    public class ToxicEnemy : EnemyBase
    {
        [Header("毒霧外觀")]
        [Tooltip("毒霧 Prefab（PoisonZone）")]
        [SerializeField] private PoisonZone poisonZonePrefab;
        [Tooltip("毒彈 Prefab（只是外觀，可留空）")]
        [SerializeField] private PoisonGlob poisonGlobPrefab;

        [Header("吐毒彈（中距離，AttackType = 1）")]
        [Tooltip("在這個距離內就會停下來吐毒彈")]
        [SerializeField, Min(0f)] private float spitRange = 9f;
        [SerializeField, Min(0f)] private float spitCooldown = 3.5f;
        [Tooltip("蓄力時間 (秒)")]
        [SerializeField, Min(0f)] private float spitWindup = 0.6f;
        [SerializeField, Min(0f)] private float spitRecovery = 0.4f;
        [Tooltip("毒彈飛行時間 = 地上預警圈的時間 (秒)")]
        [SerializeField, Min(0.1f)] private float spitFlightTime = 0.9f;
        [SerializeField, Min(0f)] private float spitArcHeight = 3f;
        [Tooltip("落點會在玩家位置附近隨機偏移多少 (m)")]
        [SerializeField, Min(0f)] private float spitInaccuracy = 0.8f;
        [SerializeField, Min(0.1f)] private float spitCloudRadius = 2.5f;
        [SerializeField, Min(0f)] private float spitCloudDuration = 4f;
        [Tooltip("每 0.5 秒的傷害")]
        [SerializeField, Min(0f)] private float spitCloudDamage = 4f;

        [Header("毒霧爆發（近身，AttackType = 2）")]
        [SerializeField] private bool enableBurst = true;
        [Tooltip("玩家比這個距離近，就會使用毒霧爆發")]
        [SerializeField, Min(0f)] private float burstTriggerDistance = 3f;
        [SerializeField, Min(0f)] private float burstCooldown = 7f;
        [Tooltip("蓄力時間 (秒)：地上會先出現預警圈，玩家要在這段時間跑出去")]
        [SerializeField, Min(0f)] private float burstWindup = 1.1f;
        [SerializeField, Min(0f)] private float burstRecovery = 0.6f;
        [SerializeField, Min(0.1f)] private float burstRadius = 4.5f;
        [SerializeField, Min(0f)] private float burstDuration = 3f;
        [Tooltip("每 0.5 秒的傷害")]
        [SerializeField, Min(0f)] private float burstDamage = 6f;

        [Header("走位")]
        [Tooltip("玩家比這個距離近就往後退（0 = 不後退）")]
        [SerializeField, Min(0f)] private float keepAwayDistance = 5f;
        [Tooltip("已經停下來吐毒時，玩家要超過 spitRange × 這個倍率才會重新靠近（避免在邊界抖動）")]
        [SerializeField, Min(1f)] private float disengageMultiplier = 1.15f;

        [Header("死亡毒霧")]
        [SerializeField] private bool deathCloud = true;
        [SerializeField, Min(0.1f)] private float deathCloudRadius = 3f;
        [SerializeField, Min(0f)] private float deathCloudWarning = 0.4f;
        [SerializeField, Min(0f)] private float deathCloudDuration = 3f;
        [SerializeField, Min(0f)] private float deathCloudDamage = 4f;

        private float spitReadyTime;
        private float burstReadyTime;
        private bool engaged;
        private PoisonZone pendingBurst;

        protected override void Awake()
        {
            base.Awake();
            agent.stoppingDistance = 0.5f;
        }

        protected override void Start()
        {
            base.Start();
            // 剛發現玩家時不要馬上丟
            spitReadyTime = Time.time + Random.Range(0.3f, 1.2f);
        }

        protected override void TickBehaviour(float distance)
        {
            if (attackRoutine != null)
            {
                State = EnemyState.Attack;
                FaceTarget();
                return;
            }

            // ---- 貼身：毒霧爆發
            if (enableBurst && distance <= burstTriggerDistance && Time.time >= burstReadyTime && CanStartAttack)
            {
                State = EnemyState.Attack;
                attackRoutine = StartCoroutine(BurstRoutine());
                return;
            }

            // ---- 太遠：靠近
            float engageRange = engaged ? spitRange * disengageMultiplier : spitRange;
            if (distance > engageRange)
            {
                engaged = false;
                State = EnemyState.Chase;
                MoveTo(target.position);
                return;
            }

            // ---- 中距離：停下吐毒（太近就邊退邊吐）
            engaged = true;
            State = EnemyState.Attack;
            if (keepAwayDistance > 0f && distance < keepAwayDistance) Retreat();
            else StopMoving();
            FaceTarget();

            if (CanStartAttack && Time.time >= spitReadyTime && AngleToTarget() < 30f)
                attackRoutine = StartCoroutine(SpitRoutine());
        }

        private void Retreat()
        {
            Vector3 away = transform.position - target.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.0001f) away = -FacingDirection;
            Vector3 candidate = transform.position + away.normalized * 3f;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, agent.areaMask))
                MoveTo(hit.position);
            else
                StopMoving(); // 背後沒路就站著打
        }

        // =====================================================================
        private IEnumerator SpitRoutine()
        {
            spitReadyTime = Time.time + spitCooldown;
            StopMoving();
            BeginAttack(AttackTypeRanged);

            attackPhase = AttackPhase.Windup;
            yield return new WaitForSeconds(spitWindup);

            if (target != null && !isDead)
            {
                Vector3 landing = target.position;
                if (spitInaccuracy > 0f)
                {
                    Vector2 r = Random.insideUnitCircle * spitInaccuracy;
                    landing += new Vector3(r.x, 0f, r.y);
                }
                landing = SnapToGround(landing);

                PoisonZone.Spawn(poisonZonePrefab, landing, spitCloudRadius, spitFlightTime,
                    spitCloudDuration, spitCloudDamage, gameObject);
                Vector3 mouth = transform.position + Vector3.up * 1f + FacingDirection * 0.5f;
                PoisonGlob.Launch(poisonGlobPrefab, mouth, landing, spitFlightTime, spitArcHeight);
            }

            attackPhase = AttackPhase.Recovery;
            yield return new WaitForSeconds(spitRecovery);
            EndAttack();
        }

        private IEnumerator BurstRoutine()
        {
            burstReadyTime = Time.time + burstCooldown;
            spitReadyTime = Mathf.Max(spitReadyTime, Time.time + burstWindup + burstRecovery + 0.5f);
            StopMoving();
            BeginAttack(AttackTypeArea);

            // 蓄力：預警圈和蓄力同時開始，蓄力結束剛好生效
            attackPhase = AttackPhase.Windup;
            pendingBurst = PoisonZone.Spawn(poisonZonePrefab, SnapToGround(transform.position), burstRadius,
                burstWindup, burstDuration, burstDamage, gameObject);
            yield return new WaitForSeconds(burstWindup);
            pendingBurst = null; // 已經生效，之後被打斷也不會取消

            attackPhase = AttackPhase.Recovery;
            yield return new WaitForSeconds(burstRecovery);
            EndAttack();
        }

        /// <summary>被打斷（硬直、跳躍）時，還沒生效的毒霧爆發一起取消。</summary>
        protected override void CancelAttack()
        {
            if (pendingBurst != null)
            {
                pendingBurst.CancelIfWarning();
                pendingBurst = null;
            }
            base.CancelAttack();
        }

        protected override void Die()
        {
            if (pendingBurst != null)
            {
                pendingBurst.CancelIfWarning();
                pendingBurst = null;
            }
            base.Die();

            if (deathCloud)
                PoisonZone.Spawn(poisonZonePrefab, SnapToGround(transform.position), deathCloudRadius,
                    deathCloudWarning, deathCloudDuration, deathCloudDamage, gameObject);
        }

        /// <summary>把位置貼到 NavMesh / 地面上（玩家跳起來時毒霧不要生在半空中）。</summary>
        private Vector3 SnapToGround(Vector3 p)
        {
            if (NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) return hit.position;
            if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit rh, 10f, groundMask, QueryTriggerInteraction.Ignore))
                return rh.point;
            return p;
        }

        // =====================================================================
        protected override void OnValidate()
        {
            base.OnValidate();
            if (keepAwayDistance > spitRange) keepAwayDistance = spitRange;
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(0.5f, 1f, 0.2f);
            Gizmos.DrawWireSphere(transform.position, spitRange);
            if (keepAwayDistance > 0f)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(transform.position, keepAwayDistance);
            }
            if (enableBurst)
            {
                Gizmos.color = new Color(0.3f, 0.8f, 0.1f, 0.8f);
                Gizmos.DrawWireSphere(transform.position, burstRadius);
                Gizmos.color = Color.red;
                Gizmos.DrawWireSphere(transform.position, burstTriggerDistance);
            }
        }
    }
}
