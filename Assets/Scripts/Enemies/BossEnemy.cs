using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 魔王：巨角蟲后 (Enemy_Boss，獨角仙 × 白蟻蟻后)。
    ///
    /// 招式（每招有自己的冷卻，另外每兩招之間至少隔 attackGap 秒）：
    ///   重擊 Slam      AttackType 0  玩家在身邊時：蓄力 → 大範圍扇形重擊 + 擊退
    ///   衝鋒 Charge    AttackType 3  中距離時：蓄力瞄準 → 鎖定方向直線衝刺，撞到玩家造成傷害 + 擊退；
    ///                                撞到牆（NavMesh 邊緣）會暈眩 chargeWallStun 秒 → 玩家的輸出時機
    ///   召喚 Summon    AttackType 4  咆哮後在身邊生出小蟲（場上數量有上限）
    ///   毒液雨 Rain    AttackType 2  （第二階段才有）在玩家附近降下好幾個毒霧，有預警圈
    ///
    /// 第二階段：血量低於 phase2Threshold 時進入狂暴 → 立刻咆哮召喚、移速 / 冷卻變快、開始使用毒液雨。
    /// 死亡時會把自己召喚的小蟲一起殺掉（讓「清完敵人開門」可以正常運作）。
    ///
    /// 額外的 Animator 參數：Phase (int) 1 / 2。
    /// </summary>
    public class BossEnemy : EnemyBase
    {
        public static readonly int AnimPhase = Animator.StringToHash("Phase");

        [Header("招式間隔")]
        [Tooltip("兩招之間至少隔幾秒")]
        [SerializeField, Min(0f)] private float attackGap = 0.8f;

        [Header("重擊（近身，AttackType = 0）")]
        [SerializeField] private MeleeAttack slam = new MeleeAttack
        {
            style = MeleeAttack.Style.Stationary,
            damage = 30f, range = 4f, hitReach = 4f, hitAngle = 160f,
            cooldown = 2.5f, knockbackForce = 12f, windup = 0.8f, recovery = 0.8f
        };

        [Header("衝鋒（中距離，AttackType = 3）")]
        [SerializeField] private bool enableCharge = true;
        [Tooltip("玩家距離在這個範圍內才會衝鋒 (最小, 最大)")]
        [SerializeField] private Vector2 chargeDistanceRange = new Vector2(5f, 16f);
        [SerializeField, Min(0f)] private float chargeCooldown = 6f;
        [Tooltip("蓄力時間 (秒)：這段時間會一直轉向玩家")]
        [SerializeField, Min(0f)] private float chargeWindup = 1f;
        [Tooltip("蓄力的最後幾秒鎖定方向不再轉（給玩家閃躲的時間）")]
        [SerializeField, Min(0f)] private float chargeAimLock = 0.3f;
        [SerializeField, Min(0.1f)] private float chargeSpeed = 18f;
        [Tooltip("最多衝多遠 (m)；會衝過玩家位置一點")]
        [SerializeField, Min(0f)] private float chargeMaxDistance = 18f;
        [Tooltip("衝到玩家原本位置後再多衝幾公尺")]
        [SerializeField, Min(0f)] private float chargeOvershoot = 3f;
        [Tooltip("衝鋒途中玩家離中心多近算撞到")]
        [SerializeField, Min(0f)] private float chargeHitRadius = 1.8f;
        [SerializeField, Min(0f)] private float chargeDamage = 25f;
        [SerializeField, Min(0f)] private float chargeKnockback = 14f;
        [SerializeField, Min(0f)] private float chargeRecovery = 0.7f;
        [Tooltip("撞到牆（被 NavMesh 邊緣擋住）時暈眩幾秒")]
        [SerializeField, Min(0f)] private float chargeWallStun = 2f;

        [Header("召喚小蟲（AttackType = 4）")]
        [SerializeField] private bool enableSummon = true;
        [Tooltip("召喚出來的敵人 Prefab（預設 Enemy_Minion）")]
        [SerializeField] private EnemyBase summonPrefab;
        [SerializeField, Min(0)] private int summonCount = 3;
        [Tooltip("自己召喚的小蟲，場上最多同時幾隻")]
        [SerializeField, Min(0)] private int maxSummons = 6;
        [SerializeField, Min(0f)] private float summonCooldown = 14f;
        [Tooltip("咆哮（蓄力）時間 (秒)")]
        [SerializeField, Min(0f)] private float summonWindup = 1f;
        [SerializeField, Min(0f)] private float summonRecovery = 0.5f;
        [Tooltip("小蟲生在自己身邊多遠的範圍內")]
        [SerializeField, Min(0.5f)] private float summonRadius = 3.5f;
        [Tooltip("第一次發現玩家後幾秒才可以召喚")]
        [SerializeField, Min(0f)] private float firstSummonDelay = 6f;

        [Header("毒液雨（第二階段，AttackType = 2）")]
        [SerializeField] private PoisonZone poisonZonePrefab;
        [SerializeField] private PoisonGlob poisonGlobPrefab;
        [SerializeField, Min(1)] private int rainCount = 5;
        [Tooltip("第一個毒霧落在玩家腳下，其他的落在玩家周圍這個半徑內")]
        [SerializeField, Min(0f)] private float rainSpread = 6f;
        [SerializeField, Min(0f)] private float rainCooldown = 9f;
        [SerializeField, Min(0f)] private float rainWindup = 0.8f;
        [SerializeField, Min(0f)] private float rainRecovery = 0.6f;
        [Tooltip("預警時間 (最短, 最長)；每個毒霧隨機，所以會一個一個落下")]
        [SerializeField] private Vector2 rainWarning = new Vector2(1f, 1.8f);
        [SerializeField, Min(0.1f)] private float rainRadius = 2.2f;
        [SerializeField, Min(0f)] private float rainDuration = 4f;
        [Tooltip("每 0.5 秒的傷害")]
        [SerializeField, Min(0f)] private float rainDamage = 5f;
        [Tooltip("第一階段也用毒液雨")]
        [SerializeField] private bool rainInPhase1 = false;

        [Header("第二階段（狂暴）")]
        [SerializeField, Range(0f, 1f)] private float phase2Threshold = 0.5f;
        [Tooltip("第二階段移速倍率")]
        [SerializeField, Min(0.1f)] private float phase2SpeedMultiplier = 1.3f;
        [Tooltip("第二階段所有冷卻的倍率（0.7 = 冷卻少 30%）")]
        [SerializeField, Min(0.1f)] private float phase2CooldownMultiplier = 0.7f;
        [Tooltip("第二階段每次召喚多幾隻")]
        [SerializeField, Min(0)] private int phase2ExtraSummons = 1;

        [Header("死亡")]
        [Tooltip("魔王死亡時，把自己召喚的小蟲一起殺掉")]
        [SerializeField] private bool killSummonsOnDeath = true;

        [Header("魔王事件")]
        [Tooltip("進入新階段時觸發（參數 = 階段 1 / 2），可以接 UI 或音樂")]
        public UnityEvent<int> onPhaseChanged = new UnityEvent<int>();
        [Tooltip("第一次發現玩家時觸發，可以用來顯示魔王血條 / 換 BGM")]
        public UnityEvent onBossEngaged = new UnityEvent();

        private readonly List<EnemyBase> summons = new List<EnemyBase>();
        private int phase = 1;
        private bool engagedOnce;
        private bool forceSummon;
        private bool isStunned;
        private float nextAttackTime;
        private float chargeReadyTime;
        private float summonReadyTime;
        private float rainReadyTime;

        public int Phase => phase;
        /// <summary>衝鋒撞牆暈眩中。</summary>
        public bool IsStunned => isStunned;
        public int AliveSummons { get { CleanSummons(); return summons.Count; } }

        private float CooldownMul => phase >= 2 ? phase2CooldownMultiplier : 1f;

        protected override void Awake()
        {
            base.Awake();
            agent.stoppingDistance = slam.range * 0.7f;
        }

        protected override void Start()
        {
            base.Start();
            SetInt(AnimPhase, phase);
        }

        // =====================================================================
        protected override void TickBehaviour(float distance)
        {
            if (!engagedOnce)
            {
                engagedOnce = true;
                summonReadyTime = Time.time + firstSummonDelay;
                chargeReadyTime = Time.time + 1.5f;
                onBossEngaged.Invoke();
            }

            State = EnemyState.Attack;
            if (attackRoutine != null) return;

            bool canAct = CanStartAttack && Time.time >= nextAttackTime;
            bool inSlamRange = distance <= slam.range;

            if (canAct)
            {
                // 1. 狂暴時的咆哮召喚優先
                if (forceSummon && enableSummon)
                {
                    forceSummon = false;
                    attackRoutine = StartCoroutine(SummonRoutine());
                    return;
                }

                // 2. 近身：重擊
                if (inSlamRange && slam.IsReady && AngleToTarget() < 60f)
                {
                    StartMeleeAttack(slam); // 冷卻由 slam.cooldown 決定（第二階段會縮短）
                    nextAttackTime = Time.time + attackGap;
                    return;
                }

                // 3. 召喚
                if (enableSummon && summonPrefab != null && Time.time >= summonReadyTime && AliveSummons < maxSummons)
                {
                    attackRoutine = StartCoroutine(SummonRoutine());
                    return;
                }

                // 4. 毒液雨
                if ((phase >= 2 || rainInPhase1) && Time.time >= rainReadyTime)
                {
                    attackRoutine = StartCoroutine(RainRoutine());
                    return;
                }

                // 5. 衝鋒
                if (enableCharge && Time.time >= chargeReadyTime
                    && distance >= chargeDistanceRange.x && distance <= chargeDistanceRange.y)
                {
                    attackRoutine = StartCoroutine(ChargeRoutine());
                    return;
                }
            }

            if (inSlamRange)
            {
                // 在身邊但重擊還在冷卻：站著面向玩家
                StopMoving();
                FaceTarget();
            }
            else
            {
                State = EnemyState.Chase;
                MoveTo(target.position);
            }
        }

        /// <summary>一招結束時呼叫：下一招至少要等 attackGap 秒。</summary>
        private void FinishAttack()
        {
            nextAttackTime = Time.time + attackGap;
        }

        // =====================================================================
        #region 衝鋒

        private IEnumerator ChargeRoutine()
        {
            chargeReadyTime = Time.time + chargeCooldown * CooldownMul;
            StopMoving();
            BeginAttack(AttackTypeCharge);

            // 1. 蓄力瞄準（最後 chargeAimLock 秒不再轉向）
            attackPhase = AttackPhase.Windup;
            float aimTime = Mathf.Max(0f, chargeWindup - chargeAimLock);
            for (float t = 0f; t < chargeWindup; t += Time.deltaTime)
            {
                if (t < aimTime)
                {
                    // 直接把面向設成玩家方向，衝鋒才會準
                    if (target != null) SetFacingImmediate(target.position - transform.position);
                }
                yield return null;
            }

            // 2. 衝刺
            attackPhase = AttackPhase.Lunge;
            Vector3 dir = facing;
            float dist = chargeMaxDistance;
            if (target != null)
            {
                Vector3 toTarget = target.position - transform.position;
                toTarget.y = 0f;
                dist = Mathf.Min(chargeMaxDistance, Vector3.Dot(toTarget, dir) + chargeOvershoot);
                dist = Mathf.Max(dist, 2f);
            }

            bool hitPlayer = false;
            bool hitWall = false;
            float moved = 0f;
            while (moved < dist)
            {
                float step = Mathf.Min(chargeSpeed * Time.deltaTime, dist - moved);
                Vector3 before = transform.position;
                if (agent.isOnNavMesh) agent.Move(dir * step);
                Vector3 delta = transform.position - before;
                delta.y = 0f;
                moved += step;

                if (!hitPlayer && target != null && DistanceToTarget() <= chargeHitRadius)
                {
                    hitPlayer = true;
                    DamageUtility.ApplyDamage(target.gameObject, chargeDamage);
                    ApplyKnockback(chargeKnockback);
                }

                // 往衝鋒方向的前進量明顯不足 → 撞牆（斜著撞、沿牆滑行也算；只是輕輕擦過牆邊不算）
                if (step > 0.01f && Vector3.Dot(delta, dir) < step * 0.7f)
                {
                    hitWall = true;
                    break;
                }
                yield return null;
            }

            // 3. 撞牆暈眩 / 收招
            attackPhase = AttackPhase.Recovery;
            if (hitWall && !hitPlayer && chargeWallStun > 0f)
            {
                isStunned = true;
                yield return new WaitForSeconds(chargeWallStun);
                isStunned = false;
            }
            else
            {
                yield return new WaitForSeconds(chargeRecovery);
            }
            FinishAttack();
            EndAttack();
        }

        #endregion

        // =====================================================================
        #region 召喚

        private IEnumerator SummonRoutine()
        {
            summonReadyTime = Time.time + summonCooldown * CooldownMul;
            StopMoving();
            BeginAttack(AttackTypeSummon);

            attackPhase = AttackPhase.Windup;
            for (float t = 0f; t < summonWindup; t += Time.deltaTime)
            {
                FaceTarget();
                yield return null;
            }

            int count = summonCount + (phase >= 2 ? phase2ExtraSummons : 0);
            count = Mathf.Min(count, Mathf.Max(0, maxSummons - AliveSummons));
            for (int i = 0; i < count; i++) SpawnSummon(i, count);

            attackPhase = AttackPhase.Recovery;
            yield return new WaitForSeconds(summonRecovery);
            FinishAttack();
            EndAttack();
        }

        private void SpawnSummon(int index, int total)
        {
            if (summonPrefab == null) return;

            // 平均分佈在身邊一圈，找不到 NavMesh 就換個角度再試
            for (int attempt = 0; attempt < 4; attempt++)
            {
                float angle = (index + attempt * 0.37f) / Mathf.Max(1, total) * Mathf.PI * 2f;
                float r = summonRadius * Random.Range(0.6f, 1f);
                Vector3 candidate = transform.position + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * r;
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, agent.areaMask)) continue;

                EnemyBase e = Instantiate(summonPrefab, hit.position, Quaternion.identity);
                e.Target = target;
                summons.Add(e);
                return;
            }
        }

        private void CleanSummons()
        {
            summons.RemoveAll(e => e == null || e.IsDead);
        }

        #endregion

        // =====================================================================
        #region 毒液雨

        private IEnumerator RainRoutine()
        {
            rainReadyTime = Time.time + rainCooldown * CooldownMul;
            StopMoving();
            BeginAttack(AttackTypeArea);

            attackPhase = AttackPhase.Windup;
            for (float t = 0f; t < rainWindup; t += Time.deltaTime)
            {
                FaceTarget();
                yield return null;
            }

            if (target != null)
            {
                Vector3 center = target.position;
                Vector3 mouth = transform.position + Vector3.up * 2.5f;
                for (int i = 0; i < rainCount; i++)
                {
                    Vector3 p = center;
                    if (i > 0)
                    {
                        Vector2 r = Random.insideUnitCircle * rainSpread;
                        p += new Vector3(r.x, 0f, r.y);
                    }
                    if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 3f, NavMesh.AllAreas)) continue;

                    float warn = Random.Range(Mathf.Min(rainWarning.x, rainWarning.y), Mathf.Max(rainWarning.x, rainWarning.y));
                    PoisonZone.Spawn(poisonZonePrefab, hit.position, rainRadius, warn, rainDuration, rainDamage, gameObject);
                    PoisonGlob.Launch(poisonGlobPrefab, mouth, hit.position, warn, 5f);
                }
            }

            attackPhase = AttackPhase.Recovery;
            yield return new WaitForSeconds(rainRecovery);
            FinishAttack();
            EndAttack();
        }

        #endregion

        // =====================================================================
        #region 階段 / 受傷 / 死亡

        public override void TakeDamage(float amount)
        {
            base.TakeDamage(amount);
            if (!isDead && phase == 1 && HealthPercent <= phase2Threshold)
                EnterPhase2();
        }

        private void EnterPhase2()
        {
            phase = 2;
            moveSpeed *= phase2SpeedMultiplier;
            agent.speed = moveSpeed;
            slam.cooldown *= phase2CooldownMultiplier;

            // 狂暴咆哮：下一招一定是召喚；毒液雨稍後就能用
            forceSummon = true;
            rainReadyTime = Time.time + 3f;
            chargeReadyTime = Mathf.Min(chargeReadyTime, Time.time + 2f);

            SetInt(AnimPhase, phase);
            onPhaseChanged.Invoke(phase);
        }

        protected override void CancelAttack()
        {
            isStunned = false;
            base.CancelAttack();
        }

        protected override void Die()
        {
            isStunned = false;
            base.Die();

            if (killSummonsOnDeath)
            {
                CleanSummons();
                foreach (EnemyBase e in summons.ToArray())
                    if (e != null) e.Kill();
                summons.Clear();
            }
        }

        protected override void UpdateAnimator()
        {
            base.UpdateAnimator();
            SetInt(AnimPhase, phase);
        }

        #endregion

        // =====================================================================
        protected override void OnValidate()
        {
            base.OnValidate();
            if (chargeDistanceRange.y < chargeDistanceRange.x) chargeDistanceRange.y = chargeDistanceRange.x;
            if (chargeAimLock > chargeWindup) chargeAimLock = chargeWindup;
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            DrawMeleeGizmos(slam, Color.red);
            if (enableCharge)
            {
                Gizmos.color = new Color(1f, 0.5f, 0f);
                Gizmos.DrawWireSphere(transform.position, chargeDistanceRange.x);
                Gizmos.DrawWireSphere(transform.position, chargeDistanceRange.y);
            }
            if (enableSummon)
            {
                Gizmos.color = new Color(0.8f, 0.3f, 1f);
                Gizmos.DrawWireSphere(transform.position, summonRadius);
            }
        }
    }
}
