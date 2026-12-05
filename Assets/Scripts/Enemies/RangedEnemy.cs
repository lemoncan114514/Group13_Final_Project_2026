using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 遠程敵人 (Enemy_Ranged，預計做成蜘蛛)。
    ///
    /// 依玩家距離切換行為：
    ///   距離 > shootRange，或看不到玩家      → 靠近
    ///   meleeSwitchDistance ~ shootRange     → 停下來射擊 (AttackType = 1)
    ///   距離 ≤ meleeSwitchDistance           → 改用近距離咬擊 (AttackType = 0)：靠近到 bite.range 後撲咬再後退
    /// 關掉 enableMelee 則是純遠程：玩家太近 (＜ retreatDistance) 時往後退。
    /// </summary>
    public class RangedEnemy : EnemyBase
    {
        [Header("遠程射擊")]
        [SerializeField, Min(0f)] private float shootDamage = 8f;
        [Tooltip("停止靠近並開始射擊的距離")]
        [SerializeField, Min(0f)] private float shootRange = 10f;
        [Tooltip("射擊開始到可以再次射擊的時間 (秒)")]
        [SerializeField, Min(0f)] private float shootCooldown = 1.5f;
        [SerializeField] private EnemyProjectile projectilePrefab;
        [Tooltip("子彈生成位置；留空則從 aimHeight 高度、往面向方向 muzzleForward 公尺的位置發射（會自動跟著左右面向）")]
        [SerializeField] private Transform firePoint;
        [SerializeField, Min(0f)] private float muzzleForward = 0.6f;
        [SerializeField, Min(0.1f)] private float projectileSpeed = 18f;
        [Tooltip("開始射擊動作到子彈發射的時間 (秒)")]
        [SerializeField, Min(0f)] private float shootWindup = 0.25f;
        [Tooltip("發射後的硬直時間 (秒)")]
        [SerializeField, Min(0f)] private float shootRecovery = 0.2f;
        [Tooltip("瞄準玩家腳底往上多高的位置")]
        [SerializeField] private float aimHeight = 1f;
        [Tooltip("隨機散布角度 (度)")]
        [SerializeField, Min(0f)] private float spreadAngle = 2f;
        [Tooltip("已在射擊狀態時，玩家要超過 shootRange × 這個倍率才會重新靠近（避免在邊界抖動）")]
        [SerializeField, Min(1f)] private float disengageMultiplier = 1.15f;

        [Header("近距離咬擊")]
        [SerializeField] private bool enableMelee = true;
        [Tooltip("玩家比這個距離近，就從射擊改成咬擊")]
        [SerializeField, Min(0f)] private float meleeSwitchDistance = 3.5f;
        [Tooltip("已在咬擊模式時，玩家要超過 meleeSwitchDistance × 這個倍率才會切回射擊")]
        [SerializeField, Min(1f)] private float meleeExitMultiplier = 1.3f;
        [SerializeField] private MeleeAttack bite = new MeleeAttack();

        [Header("純遠程時的後退（enableMelee 關閉才有效）")]
        [Tooltip("玩家比這個距離還近就後退（0 = 不後退）")]
        [SerializeField, Min(0f)] private float retreatDistance = 4f;

        [Header("視線")]
        [SerializeField] private bool requireLineOfSight = true;
        [SerializeField] private LayerMask sightMask = ~0;

        private bool engaged;
        private bool meleeMode;
        private float shootReadyTime;

        /// <summary>目前是否處於近距離咬擊模式。</summary>
        public bool InMeleeMode => meleeMode;

        protected override void Awake()
        {
            base.Awake();
            agent.stoppingDistance = 0.5f;
        }

        protected override void TickBehaviour(float distance)
        {
            // 攻擊中：射擊時持續瞄準；咬擊時移動由攻擊 Coroutine 控制
            if (attackRoutine != null)
            {
                State = EnemyState.Attack;
                if (currentAttackType == AttackTypeRanged) FaceTarget();
                return;
            }

            // ---- 近距離：咬擊
            if (enableMelee)
            {
                float exit = meleeMode ? meleeSwitchDistance * meleeExitMultiplier : meleeSwitchDistance;
                meleeMode = distance <= exit;
                if (meleeMode)
                {
                    engaged = false;
                    if (distance <= bite.range)
                    {
                        State = EnemyState.Attack;
                        StopMoving();
                        FaceTarget();
                        if (CanStartAttack && bite.IsReady && AngleToTarget() < 45f)
                            StartMeleeAttack(bite);
                    }
                    else
                    {
                        State = EnemyState.Chase;
                        MoveTo(target.position);
                    }
                    return;
                }
            }

            // ---- 中距離：射擊
            float engageRange = engaged ? shootRange * disengageMultiplier : shootRange;
            bool canShoot = distance <= engageRange && (!requireLineOfSight || HasLineOfSight());

            if (!canShoot)
            {
                engaged = false;
                State = EnemyState.Chase;
                MoveTo(target.position);
                return;
            }

            engaged = true;
            State = EnemyState.Attack;

            if (!enableMelee && retreatDistance > 0f && distance < retreatDistance)
                Retreat();
            else
                StopMoving();

            FaceTarget();

            if (CanStartAttack && Time.time >= shootReadyTime && AngleToTarget() < 20f)
                attackRoutine = StartCoroutine(ShootRoutine());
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

        private Vector3 MuzzlePosition =>
            firePoint != null ? firePoint.position
                : transform.position + Vector3.up * aimHeight
                  + (Application.isPlaying ? FacingDirection : initialFacing.normalized) * muzzleForward;

        private Vector3 AimPoint => target.position + Vector3.up * aimHeight;

        private bool HasLineOfSight()
        {
            if (target == null) return false;
            Vector3 origin = MuzzlePosition;
            Vector3 dir = AimPoint - origin;
            float dist = dir.magnitude;
            if (dist < 0.01f) return true;

            RaycastHit[] hits = Physics.RaycastAll(origin, dir / dist, dist, sightMask, QueryTriggerInteraction.Ignore);
            float nearest = float.PositiveInfinity;
            Transform nearestT = null;
            foreach (RaycastHit h in hits)
            {
                if (h.collider.transform.IsChildOf(transform)) continue; // 自己
                if (h.distance < nearest) { nearest = h.distance; nearestT = h.collider.transform; }
            }
            return nearestT == null || nearestT.IsChildOf(target) || target.IsChildOf(nearestT);
        }

        private IEnumerator ShootRoutine()
        {
            shootReadyTime = Time.time + shootCooldown;
            StopMoving();
            BeginAttack(AttackTypeRanged);

            attackPhase = AttackPhase.Windup;
            yield return new WaitForSeconds(shootWindup);
            Fire();

            attackPhase = AttackPhase.Recovery;
            yield return new WaitForSeconds(shootRecovery);
            EndAttack();
        }

        private void Fire()
        {
            if (target == null || isDead) return;
            if (projectilePrefab == null)
            {
                Debug.LogWarning($"[{name}] 沒有設定 projectilePrefab。", this);
                return;
            }

            Vector3 origin = MuzzlePosition;
            Vector3 dir = (AimPoint - origin).normalized;
            if (spreadAngle > 0f)
                dir = Quaternion.Euler(Random.Range(-spreadAngle, spreadAngle), Random.Range(-spreadAngle, spreadAngle), 0f) * dir;

            EnemyProjectile p = Instantiate(projectilePrefab, origin, Quaternion.LookRotation(dir));
            p.Init(shootDamage, projectileSpeed, gameObject);
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            if (meleeSwitchDistance > shootRange) meleeSwitchDistance = shootRange;
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = new Color(1f, 0.5f, 0f);
            Gizmos.DrawWireSphere(transform.position, shootRange);
            if (enableMelee)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(transform.position, meleeSwitchDistance);
                DrawMeleeGizmos(bite, Color.red);
            }
            else if (retreatDistance > 0f)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(transform.position, retreatDistance);
            }
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(MuzzlePosition, 0.1f);
        }
    }
}
