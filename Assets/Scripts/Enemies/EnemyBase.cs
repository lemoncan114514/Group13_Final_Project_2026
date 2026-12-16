using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 所有敵人的共同基底：血量、NavMesh 移動、索敵、跳躍 (Off-Mesh Link)、受擊、死亡、Animator 參數。
    /// 子類別 (MeleeEnemy / RangedEnemy) 只需要實作 TickBehaviour() 決定「看到玩家後要做什麼」。
    ///
    /// Animator 參數（名稱寫死在下方，Animator Controller 要用一樣的名字）：
    ///   Speed           float   目前移動速度 (m/s)
    ///   NormalizedSpeed float   目前速度 / moveSpeed (0~1)，適合拿來做 Blend Tree
    ///   MoveX / MoveY   float   移動方向（攝影機畫面座標，-1~1，X=右 Y=往畫面深處），做 4/8 方向走路動畫用
    ///   FaceX / FaceY   float   面向方向（攝影機畫面座標，-1~1），做 4/8 方向待機 / 攻擊動畫用
    ///   FacingRight     bool    是否面向畫面右邊（2D 圖左右翻面用）
    ///   IsGrounded      bool    是否在地面上
    ///   IsJumping       bool    是否正在跳躍 (穿越 Off-Mesh Link 中)
    ///   IsAttacking     bool    是否正在攻擊
    ///   IsDead          bool    是否死亡
    ///   AttackType      int     這次攻擊的種類：0 = 近戰 (咬 / 揮擊)、1 = 遠程 (射擊 / 吐毒彈)、
    ///                           2 = 範圍 (毒霧爆發 / 毒液雨)、3 = 衝鋒、4 = 召喚
    ///   AttackPhase     int     攻擊階段：0 無、1 蓄力、2 撲咬、3 後退、4 收招（遠程射擊：1 蓄力、4 收招）
    ///   Attack          trigger 開始一次攻擊（觸發前會先設好 AttackType）
    ///   Hit             trigger 受到傷害
    /// Controller 裡沒有的參數會自動略過，不會噴錯。
    ///
    /// 2.5D / 2D 角色：敵人本體 (root) 不會旋轉，畫面上的 2D 角色永遠保持原本朝向；
    /// 「面向」是邏輯上的 FacingDirection（攻擊判定也用它），再透過上面的動畫參數讓動畫決定要怎麼翻面。
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {

        [Header("Damage Flash")]
        [SerializeField] private bool enableHitFlash = true;
        [SerializeField] private Color hitFlashColor = Color.red;
        [SerializeField] private float hitFlashDuration = 0.15f;

        [SerializeField] private MeshRenderer hitFlashRenderer;

        private Material hitFlashMaterial;
        private Color originalColor;

        private float hitFlashEndTime;
        private bool isHitFlashing = false;

        public enum EnemyState { Idle, Chase, Attack, Dead, Patrol }

        // ---------- Animator 參數 ----------
        public static readonly int AnimSpeed = Animator.StringToHash("Speed");
        public static readonly int AnimNormalizedSpeed = Animator.StringToHash("NormalizedSpeed");
        public static readonly int AnimMoveX = Animator.StringToHash("MoveX");
        public static readonly int AnimMoveY = Animator.StringToHash("MoveY");
        public static readonly int AnimFaceX = Animator.StringToHash("FaceX");
        public static readonly int AnimFaceY = Animator.StringToHash("FaceY");
        public static readonly int AnimFacingRight = Animator.StringToHash("FacingRight");
        public static readonly int AnimIsGrounded = Animator.StringToHash("IsGrounded");
        public static readonly int AnimIsJumping = Animator.StringToHash("IsJumping");
        public static readonly int AnimIsAttacking = Animator.StringToHash("IsAttacking");
        public static readonly int AnimIsDead = Animator.StringToHash("IsDead");
        public static readonly int AnimAttackType = Animator.StringToHash("AttackType");
        public static readonly int AnimAttackPhase = Animator.StringToHash("AttackPhase");
        public static readonly int AnimAttack = Animator.StringToHash("Attack");

        public const int AttackTypeMelee = 0;
        public const int AttackTypeRanged = 1;
        /// <summary>範圍攻擊（毒霧爆發、毒液雨）</summary>
        public const int AttackTypeArea = 2;
        /// <summary>衝鋒（魔王）</summary>
        public const int AttackTypeCharge = 3;
        /// <summary>召喚 / 咆哮（魔王）</summary>
        public const int AttackTypeSummon = 4;

        public enum AttackPhase { None = 0, Windup = 1, Lunge = 2, Retreat = 3, Recovery = 4 }
        public static readonly int AnimHit = Animator.StringToHash("Hit");

        /// <summary>任何敵人死亡時觸發（給關卡 / 計分系統用）。</summary>
        public static event Action<EnemyBase> AnyEnemyDied;

        [Header("血量")]
        [SerializeField, Min(1f)] protected float maxHealth = 30f;
        [SerializeField] protected float currentHealth;

        [Header("移動")]
        [SerializeField, Min(0f)] protected float moveSpeed = 3.5f;
        [Tooltip("轉向速度 (度/秒)，影響面向方向改變的快慢")]
        [SerializeField] protected float turnSpeed = 540f;
        [Tooltip("一開始面向哪邊（世界座標，水平）")]
        [SerializeField] protected Vector3 initialFacing = Vector3.right;
        [Tooltip("用哪台攝影機換算 MoveX/MoveY/FaceX/FaceY/FacingRight（留空 = Camera.main）")]
        [SerializeField] protected Camera viewCamera;

        [Header("索敵")]
        [Tooltip("玩家進入此距離就開始追擊")]
        [SerializeField] protected float detectionRange = 15f;
        [Tooltip("已追擊時，玩家超出此距離才會放棄")]
        [SerializeField] protected float loseTargetRange = 25f;
        [Tooltip("玩家物件的 Tag（找不到時會再試 \"Player\"）")]
        [SerializeField] protected string targetTag = "Players";
        [Tooltip("可直接指定目標；留空則用 Tag 自動尋找")]
        [SerializeField] protected Transform target;

        [Header("巡邏（沒發現玩家時，在出生點附近隨機走）")]
        [Tooltip("關掉 = 沒發現玩家時原地站著")]
        [SerializeField] protected bool enablePatrol = true;
        [Tooltip("以出生點為中心，在這個半徑內隨機挑點走 (m)")]
        [SerializeField, Min(0.5f)] protected float patrolRadius = 6f;
        [Tooltip("巡邏速度 = moveSpeed × 這個倍率（追擊時恢復全速）")]
        [SerializeField, Range(0.1f, 1f)] protected float patrolSpeedMultiplier = 0.5f;
        [Tooltip("走到一個點後，停下來等待的秒數（最小, 最大）")]
        [SerializeField] protected Vector2 patrolWaitTime = new Vector2(1.5f, 3.5f);

        [Header("受擊 / 死亡")]
        [Tooltip("受傷時是否會硬直（會打斷攻擊）")]
        [SerializeField] protected bool staggerOnHit = true;
        [SerializeField, Min(0f)] protected float staggerDuration = 0.3f;
        [Tooltip("死亡後幾秒刪除物件（<0 = 不刪除）")]
        [SerializeField] protected float destroyDelay = 3f;

        [Header("跳躍 (NavMesh Off-Mesh Link)")]
        [SerializeField, Min(0f)] protected float jumpHeight = 1.5f;
        [SerializeField, Min(0.05f)] protected float jumpDuration = 0.6f;

        [Header("地面偵測")]
        [SerializeField, Min(0f)] protected float groundCheckDistance = 0.3f;
        [SerializeField] protected LayerMask groundMask = ~0;

        [Header("事件")]
        [Tooltip("(目前血量, 最大血量)")]
        public UnityEvent<float, float> onHealthChanged = new UnityEvent<float, float>();
        public UnityEvent onDamaged = new UnityEvent();
        public UnityEvent onDeath = new UnityEvent();

        // ---------- 執行期狀態 ----------
        protected NavMeshAgent agent;
        protected Animator animator;
        protected Collider[] ownColliders;
        protected Coroutine attackRoutine;
        protected AttackPhase attackPhase = AttackPhase.None;
        protected int currentAttackType = AttackTypeMelee;
        protected MeleeAttack currentMelee;
        protected bool hasAggro;
        protected bool isAttacking;
        protected bool isJumping;
        protected bool isStaggered;
        protected bool isGrounded = true;
        protected bool isDead;
        protected Vector3 facing = Vector3.right; // 水平、已正規化
        protected bool facingRight = true;

        private readonly HashSet<int> animatorParams = new HashSet<int>();
        private float nextTargetSearchTime;
        private bool warnedNoNavMesh;

        // 巡邏
        private Vector3 spawnPosition;
        private float chaseStoppingDistance;
        private bool patrolMode;
        private bool hasPatrolPoint;
        private float patrolWaitUntil;
        private float patrolGiveUpTime;

        // ---------- 公開屬性 ----------
        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float HealthPercent => maxHealth > 0f ? currentHealth / maxHealth : 0f;
        public bool IsDead => isDead;
        public bool IsAttacking => isAttacking;
        public AttackPhase CurrentAttackPhase => attackPhase;
        /// <summary>0 = 近戰、1 = 遠程</summary>
        public int CurrentAttackType => currentAttackType;
        public bool IsJumping => isJumping;
        public bool IsGrounded => isGrounded;
        /// <summary>邏輯上的面向（世界座標，水平）。攻擊判定用這個，不是 transform.forward。</summary>
        public Vector3 FacingDirection => facing;
        /// <summary>是否面向畫面右邊。</summary>
        public bool FacingRight => facingRight;
        public EnemyState State { get; protected set; } = EnemyState.Idle;
        public Transform Target { get => target; set => target = value; }
        public NavMeshAgent Agent => agent;

        // =====================================================================
        protected virtual void Awake()
        {
            if (hitFlashRenderer != null)
            {
                hitFlashMaterial = hitFlashRenderer.material;
                originalColor = hitFlashMaterial.color;
            }
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponentInChildren<Animator>();
            ownColliders = GetComponentsInChildren<Collider>();

            agent.speed = moveSpeed;
            agent.updateRotation = false;          // 2D 角色：本體不旋轉，面向改用 facing
            agent.autoTraverseOffMeshLink = false; // 自己處理跳躍，才能控制 IsJumping
            SetFacingImmediate(initialFacing);
            currentHealth = maxHealth;
            CacheAnimatorParameters();
        }

        protected virtual void Start()
        {
            if (target == null) TryFindTarget();
            onHealthChanged.Invoke(currentHealth, maxHealth);

            // 子類別在 Awake 設好 stoppingDistance 後才記錄，巡邏結束時還原
            spawnPosition = transform.position;
            chaseStoppingDistance = agent.stoppingDistance;
            // 一開始先站一下再出發，避免一群敵人同時起步
            patrolWaitUntil = Time.time + UnityEngine.Random.Range(0f, Mathf.Max(0f, patrolWaitTime.y));
        }

        protected virtual void Update()
        {

            UpdateHitFlash();
            if (isDead) return;
            

            if (target == null && Time.time >= nextTargetSearchTime) TryFindTarget();

            if (!agent.isOnNavMesh)
            {
                if (!warnedNoNavMesh)
                {
                    Debug.LogWarning($"[{name}] 不在 NavMesh 上，請確認場景已 Bake NavMesh。", this);
                    warnedNoNavMesh = true;
                }
                UpdateAnimator();
                return;
            }

            if (!isJumping && agent.isOnOffMeshLink)
                StartCoroutine(JumpAcrossLink());

            if (!isJumping && !isStaggered)
            {
                if (UpdateAggro())
                {
                    ExitPatrolMode();
                    TickBehaviour(DistanceToTarget());
                }
                else if (enablePatrol)
                    TickPatrol();
                else
                {
                    State = EnemyState.Idle;
                    StopMoving();
                }

                // 移動中且沒有在攻擊 / 瞄準時，面向移動方向
                if (!isAttacking && !faceTargetThisFrame)
                {
                    Vector3 v = agent.velocity;
                    v.y = 0f;
                    if (v.sqrMagnitude > 0.04f) TurnFacingTowards(v);
                }
            }
            faceTargetThisFrame = false;

            UpdateAnimator();
        }

        /// <summary>有目標且在追擊中時，每幀呼叫一次。distance 為水平距離。</summary>
        protected abstract void TickBehaviour(float distance);

        // =====================================================================
        #region 索敵 / 移動

        protected void TryFindTarget()
        {
            nextTargetSearchTime = Time.time + 1f;
            GameObject go = FindWithTagSafe(targetTag);
            if (go == null && targetTag != "Player") go = FindWithTagSafe("Player");
            if (go != null) target = go.transform;
        }

        private static GameObject FindWithTagSafe(string tag)
        {
            if (string.IsNullOrEmpty(tag)) return null;
            try { return GameObject.FindGameObjectWithTag(tag); }
            catch (UnityException) { return null; } // Tag 不存在
        }

        protected bool UpdateAggro()
        {
            if (target == null || !target.gameObject.activeInHierarchy)
            {
                hasAggro = false;
                return false;
            }

            float d = DistanceToTarget();
            if (!hasAggro && d <= detectionRange) hasAggro = true;
            else if (hasAggro && d > loseTargetRange) hasAggro = false;
            return hasAggro;
        }

        /// <summary>與目標的水平距離 (忽略高度差)。</summary>
        protected float DistanceToTarget()
        {
            if (target == null) return float.PositiveInfinity;
            Vector3 d = target.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        protected void MoveTo(Vector3 destination)
        {
            if (!agent.isOnNavMesh) return;
            agent.isStopped = false;
            agent.SetDestination(destination);
        }

        protected void StopMoving()
        {
            if (!agent.isOnNavMesh) return;
            if (!agent.isStopped)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
        }

        private bool faceTargetThisFrame;

        /// <summary>把面向轉向目標（本體不旋轉，只改 facing）。</summary>
        protected void FaceTarget()
        {
            if (target == null) return;
            faceTargetThisFrame = true;
            TurnFacingTowards(target.position - transform.position);
        }

        protected void TurnFacingTowards(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            facing = Vector3.RotateTowards(facing, dir.normalized, turnSpeed * Mathf.Deg2Rad * Time.deltaTime, 0f);
            facing.y = 0f;
            facing.Normalize();
        }

        protected void SetFacingImmediate(Vector3 dir)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            facing = dir.normalized;
        }

        protected float AngleToTarget()
        {
            if (target == null) return 180f;
            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            return Vector3.Angle(facing, dir);
        }

        /// <summary>把世界座標的水平方向換算成攝影機畫面座標 (x = 右, y = 往畫面深處)。</summary>
        protected Vector2 ToViewSpace(Vector3 worldDir)
        {
            Camera cam = viewCamera != null ? viewCamera : Camera.main;
            Vector3 right = Vector3.right, forward = Vector3.forward;
            if (cam != null)
            {
                right = cam.transform.right; right.y = 0f; right.Normalize();
                forward = Vector3.Cross(right, Vector3.up);
            }
            return new Vector2(Vector3.Dot(worldDir, right), Vector3.Dot(worldDir, forward));
        }

        #endregion

        // =====================================================================
        #region 巡邏

        /// <summary>
        /// 沒有發現玩家時每幀呼叫：在出生點 patrolRadius 內隨機挑點，慢慢走過去，到了停一下再挑下一個。
        /// 追丟玩家後也會走回出生點附近繼續巡邏。
        /// </summary>
        protected virtual void TickPatrol()
        {
            if (attackRoutine != null) return; // 攻擊動作還沒結束，先讓它做完
            EnterPatrolMode();

            // 停下來等待中
            if (Time.time < patrolWaitUntil)
            {
                State = EnemyState.Idle;
                StopMoving();
                return;
            }

            State = EnemyState.Patrol;

            if (!hasPatrolPoint)
            {
                if (TryPickPatrolPoint(out Vector3 point))
                {
                    MoveTo(point);
                    hasPatrolPoint = true;
                    float travelTime = Vector3.Distance(transform.position, point) / Mathf.Max(0.1f, agent.speed);
                    patrolGiveUpTime = Time.time + travelTime * 2f + 2f;
                }
                else
                {
                    patrolWaitUntil = Time.time + 0.5f; // 找不到可走的點，等一下再試
                }
                return;
            }

            bool arrived = !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
            bool stuck = Time.time > patrolGiveUpTime || agent.pathStatus == NavMeshPathStatus.PathInvalid;
            if (arrived || stuck)
            {
                hasPatrolPoint = false;
                StopMoving();
                float min = Mathf.Max(0f, Mathf.Min(patrolWaitTime.x, patrolWaitTime.y));
                float max = Mathf.Max(patrolWaitTime.x, patrolWaitTime.y);
                patrolWaitUntil = Time.time + UnityEngine.Random.Range(min, max);
            }
        }

        private bool TryPickPatrolPoint(out Vector3 point)
        {
            for (int i = 0; i < 6; i++)
            {
                Vector2 r = UnityEngine.Random.insideUnitCircle * patrolRadius;
                Vector3 candidate = spawnPosition + new Vector3(r.x, 0f, r.y);
                if (!NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2f, agent.areaMask)) continue;

                Vector3 d = hit.position - transform.position;
                d.y = 0f;
                if (d.sqrMagnitude < 1.5f * 1.5f) continue; // 太近，走起來像在原地抖

                NavMeshPath path = new NavMeshPath();
                if (!agent.CalculatePath(hit.position, path) || path.status != NavMeshPathStatus.PathComplete) continue;

                point = hit.position;
                return true;
            }
            point = transform.position;
            return false;
        }

        private void EnterPatrolMode()
        {
            if (patrolMode) return;
            patrolMode = true;
            hasPatrolPoint = false;
            agent.speed = moveSpeed * patrolSpeedMultiplier;
            agent.stoppingDistance = 0.3f;
        }

        private void ExitPatrolMode()
        {
            if (!patrolMode) return;
            patrolMode = false;
            hasPatrolPoint = false;
            agent.speed = moveSpeed;
            agent.stoppingDistance = chaseStoppingDistance;
        }

        #endregion

        // =====================================================================
        #region 跳躍 (Off-Mesh Link)

        /// <summary>
        /// 走到 Off-Mesh Link（或 NavMesh Bake 時自動生成的 Jump / Drop Link）時，
        /// 以拋物線跳到另一端，期間 IsJumping = true、IsGrounded = false。
        /// </summary>
        protected virtual IEnumerator JumpAcrossLink()
        {
            isJumping = true;
            CancelAttack();

            OffMeshLinkData data = agent.currentOffMeshLinkData;
            Vector3 start = transform.position;
            Vector3 end = data.endPos + Vector3.up * agent.baseOffset;

            SetFacingImmediate(end - start);

            float t = 0f;
            while (t < 1f)
            {
                if (isDead) yield break;
                t = Mathf.Min(1f, t + Time.deltaTime / jumpDuration);
                Vector3 pos = Vector3.Lerp(start, end, t);
                pos.y += jumpHeight * 4f * t * (1f - t); // 拋物線
                transform.position = pos;
                yield return null;
            }

            if (agent.isOnOffMeshLink) agent.CompleteOffMeshLink();
            isJumping = false;
        }

        #endregion

        // =====================================================================
        #region 攻擊共用

        protected bool CanStartAttack => attackRoutine == null && !isJumping && !isStaggered;

        /// <summary>開始一次攻擊：設定動畫參數。子類別的攻擊 Coroutine 開頭呼叫。</summary>
        protected void BeginAttack(int attackType)
        {
            isAttacking = true;
            currentAttackType = attackType;
            SetInt(AnimAttackType, attackType);
            SetTrigger(AnimAttack);
        }

        protected void EndAttack()
        {
            isAttacking = false;
            attackPhase = AttackPhase.None;
            currentMelee = null;
            attackRoutine = null;
        }

        /// <summary>開始一次近戰攻擊（MeleeEnemy 主攻擊、RangedEnemy 咬擊共用）。</summary>
        protected void StartMeleeAttack(MeleeAttack a)
        {
            attackRoutine = StartCoroutine(MeleeAttackRoutine(a));
        }

        private IEnumerator MeleeAttackRoutine(MeleeAttack a)
        {
            currentMelee = a;
            a.hitDealt = false;
            a.readyTime = Time.time + a.cooldown;
            StopMoving();
            BeginAttack(AttackTypeMelee);

            // 1. 蓄力：原地面向玩家
            attackPhase = AttackPhase.Windup;
            for (float t = 0f; t < a.windup; t += Time.deltaTime)
            {
                FaceTarget();
                yield return null;
            }

            if (a.style == MeleeAttack.Style.LungeAndRetreat)
            {
                // 2. 撲咬：沿著目前面向往前衝，途中碰到玩家就判定
                attackPhase = AttackPhase.Lunge;
                Vector3 dir = facing;
                yield return MoveOverTime(dir, a.lungeDistance, a.lungeDuration, a, true);
                if (!a.useAnimationEvent) TryMeleeHit(a);

                // 3. 後退：往反方向退開，面向不變
                attackPhase = AttackPhase.Retreat;
                yield return MoveOverTime(-dir, a.retreatDistance, a.retreatDuration, a, false);
            }
            else if (!a.useAnimationEvent)
            {
                TryMeleeHit(a);
            }

            // 4. 收招
            attackPhase = AttackPhase.Recovery;
            yield return new WaitForSeconds(a.recovery);
            EndAttack();
        }

        /// <summary>用 agent.Move 位移（會被 NavMesh 邊界擋住，不會衝出地圖）。</summary>
        private IEnumerator MoveOverTime(Vector3 dir, float distance, float duration, MeleeAttack a, bool isLunge)
        {
            if (distance <= 0f) yield break;
            float speed = distance / duration;
            float moved = 0f;
            while (moved < distance)
            {
                if (isLunge && target != null && DistanceToTarget() <= a.contactDistance) break;
                float step = Mathf.Min(speed * Time.deltaTime, distance - moved);
                if (agent.isOnNavMesh) agent.Move(dir * step);
                moved += step;
                if (isLunge && !a.useAnimationEvent) TryMeleeHit(a);
                yield return null;
            }
        }

        /// <summary>給攻擊動畫的 Animation Event 呼叫（useAnimationEvent 勾選時用）。</summary>
        public void AnimEvent_AttackHit()
        {
            if (isAttacking && currentMelee != null) TryMeleeHit(currentMelee);
        }

        /// <summary>判定一次近戰傷害；這次攻擊已經打中過就不再判定。</summary>
        protected bool TryMeleeHit(MeleeAttack a)
        {
            if (a.hitDealt || target == null || isDead) return false;
            if (DistanceToTarget() > a.hitReach) return false;
            if (AngleToTarget() > a.hitAngle * 0.5f) return false;

            a.hitDealt = true;
            DamageUtility.ApplyDamage(target.gameObject, a.damage);
            ApplyKnockback(a.knockbackForce);
            return true;
        }

        /// <summary>把目標往「遠離敵人」的方向推開（目標要有非 Kinematic 的 Rigidbody 才有效）。</summary>
        protected void ApplyKnockback(float force)
        {
            if (force <= 0f || target == null) return;
            Rigidbody rb = target.GetComponentInParent<Rigidbody>();
            if (rb == null || rb.isKinematic) return;

            Vector3 dir = target.position - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) dir = facing;
            rb.AddForce((dir.normalized + Vector3.up * 0.3f) * force, ForceMode.Impulse);
        }

        protected void DrawMeleeGizmos(MeleeAttack a, Color color)
        {
            if (a == null) return;
            Vector3 f = Application.isPlaying ? facing : initialFacing.normalized;
            Gizmos.color = color;
            Gizmos.DrawWireSphere(transform.position, a.range);
            Vector3 left = Quaternion.Euler(0f, -a.hitAngle * 0.5f, 0f) * f;
            Vector3 right = Quaternion.Euler(0f, a.hitAngle * 0.5f, 0f) * f;
            Vector3 origin = transform.position + (a.style == MeleeAttack.Style.LungeAndRetreat ? f * a.lungeDistance : Vector3.zero);
            Gizmos.DrawLine(origin, origin + left * a.hitReach);
            Gizmos.DrawLine(origin, origin + right * a.hitReach);
        }

        /// <summary>中斷目前的攻擊（受擊硬直、跳躍、死亡時呼叫）。</summary>
        protected virtual void CancelAttack()
        {
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
            }
            EndAttack();
        }

        #endregion

        // =====================================================================
        #region 血量 / 受擊 / 死亡

        public virtual void TakeDamage(float amount)
        {
            if (isDead || amount <= 0f) return;

            currentHealth = Mathf.Max(0f, currentHealth - amount);

            HitFlash();

            onHealthChanged.Invoke(currentHealth, maxHealth);
            onDamaged.Invoke();

            // 被打就進入追擊
            if (target == null) TryFindTarget();
            hasAggro = target != null;

            if (currentHealth <= 0f)
            {
                Die();
                return;
            }

            SetTrigger(AnimHit);
            if (staggerOnHit && !isJumping) StartCoroutine(StaggerRoutine());
        }

        public void Heal(float amount)
        {
            if (isDead || amount <= 0f) return;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            onHealthChanged.Invoke(currentHealth, maxHealth);
        }

        public void Kill()
        {
            if (!isDead) TakeDamage(currentHealth);
        }

        private IEnumerator StaggerRoutine()
        {
            isStaggered = true;
            CancelAttack();
            StopMoving();
            yield return new WaitForSeconds(staggerDuration);
            isStaggered = false;
        }

        protected virtual void Die()
        {
            isDead = true;

            if (hitFlashMaterial != null)
                hitFlashMaterial.color = hitFlashColor;

            isHitFlashing = false;

            State = EnemyState.Dead;
            StopAllCoroutines();
            EndAttack();
            isJumping = false;
            isStaggered = false;

            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }
            agent.enabled = false;
            foreach (Collider c in ownColliders)
                if (c != null) c.enabled = false;

            UpdateAnimator();
            onDeath.Invoke();
            AnyEnemyDied?.Invoke(this);

            if (destroyDelay >= 0f) Destroy(gameObject, destroyDelay);
        }

        #endregion

        // =====================================================================
        #region Animator

        private bool animatorParamsCached;

        /// <summary>
        /// 讀取 Animator Controller 有哪些參數。
        /// 子物件上的 Animator 在本體 Awake 時可能還沒初始化（parameters 會是空的），
        /// 所以讀不到時不標記完成，之後每次設定參數前再試一次。
        /// </summary>
        private void CacheAnimatorParameters()
        {
            if (animatorParamsCached) return;
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (animator == null || animator.runtimeAnimatorController == null || !animator.isActiveAndEnabled) return;

            AnimatorControllerParameter[] ps = animator.parameters;
            if (ps.Length == 0) return; // 還沒初始化，下次再試

            animatorParams.Clear();
            foreach (AnimatorControllerParameter p in ps)
                animatorParams.Add(p.nameHash);
            animatorParamsCached = true;
        }

        /// <summary>執行中換了模型 / Animator / Controller 時呼叫，重新抓 Animator 和參數。</summary>
        public void RefreshAnimator()
        {
            animator = GetComponentInChildren<Animator>();
            animatorParamsCached = false;
            animatorParams.Clear();
            CacheAnimatorParameters();
        }

        private bool HasParam(int id)
        {
            if (animator == null) return false;
            if (!animatorParamsCached) CacheAnimatorParameters();
            return animatorParams.Contains(id);
        }

        protected virtual void UpdateAnimator()
        {
            isGrounded = CheckGrounded();
            if (animator == null) return;

            Vector3 v = Vector3.zero;
            if (!isDead && agent.enabled)
            {
                v = agent.velocity;
                v.y = 0f;
            }
            float speed = v.magnitude;

            Vector2 move = moveSpeed > 0f ? Vector2.ClampMagnitude(ToViewSpace(v) / moveSpeed, 1f) : Vector2.zero;
            Vector2 face = ToViewSpace(facing);
            if (Mathf.Abs(face.x) > 0.1f) facingRight = face.x > 0f; // 幾乎正對 / 背對鏡頭時維持上一次，避免來回翻面

            SetFloat(AnimSpeed, speed, 0.1f);
            SetFloat(AnimNormalizedSpeed, moveSpeed > 0f ? Mathf.Clamp01(speed / moveSpeed) : 0f, 0.1f);
            SetFloat(AnimMoveX, move.x, 0.1f);
            SetFloat(AnimMoveY, move.y, 0.1f);
            SetFloat(AnimFaceX, face.x);
            SetFloat(AnimFaceY, face.y);
            SetBool(AnimFacingRight, facingRight);
            SetBool(AnimIsGrounded, isGrounded);
            SetBool(AnimIsJumping, isJumping);
            SetBool(AnimIsAttacking, isAttacking);
            SetInt(AnimAttackPhase, (int)attackPhase);
            SetBool(AnimIsDead, isDead);
        }

        protected virtual bool CheckGrounded()
        {
            if (isJumping) return false;
            if (agent.enabled && agent.isOnNavMesh && !agent.isOnOffMeshLink) return true;
            Vector3 origin = transform.position + Vector3.up * 0.1f;
            return Physics.Raycast(origin, Vector3.down, 0.1f + groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
        }

        protected void SetFloat(int id, float value, float damp = 0f)
        {
            if (!HasParam(id)) return;
            if (damp > 0f) animator.SetFloat(id, value, damp, Time.deltaTime);
            else animator.SetFloat(id, value);
        }

        protected void SetBool(int id, bool value)
        {
            if (HasParam(id)) animator.SetBool(id, value);
        }

        protected void SetInt(int id, int value)
        {
            if (HasParam(id)) animator.SetInteger(id, value);
        }

        protected void SetTrigger(int id)
        {
            if (HasParam(id)) animator.SetTrigger(id);
        }

        #endregion

        // =====================================================================
        protected virtual void OnValidate()
        {
            if (loseTargetRange < detectionRange) loseTargetRange = detectionRange;
            if (!Application.isPlaying) currentHealth = maxHealth;
        }

        protected virtual void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
            Gizmos.color = new Color(1f, 1f, 1f, 0.3f);
            Gizmos.DrawWireSphere(transform.position, loseTargetRange);
            if (enablePatrol)
            {
                Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.8f);
                Gizmos.DrawWireSphere(Application.isPlaying ? spawnPosition : transform.position, patrolRadius);
            }
            Gizmos.color = Color.green;
            Vector3 f = Application.isPlaying ? facing : initialFacing.normalized;
            Gizmos.DrawLine(transform.position + Vector3.up * 0.1f, transform.position + Vector3.up * 0.1f + f * 1.5f);
        }
        private void HitFlash()
        {
            if (!enableHitFlash || hitFlashMaterial == null)
                return;

            hitFlashMaterial.color = hitFlashColor;

            isHitFlashing = true;
            hitFlashEndTime = Time.time + hitFlashDuration;
        }
        private void UpdateHitFlash()
        {
            if (isDead) return;
            if (!isHitFlashing) return;

            if (Time.time >= hitFlashEndTime)
            {
                if (hitFlashMaterial != null)
                    hitFlashMaterial.color = originalColor;

                isHitFlashing = false;
            }
        }
        private void OnDestroy()
        {
            if (hitFlashMaterial != null)
                Destroy(hitFlashMaterial);
        }
    }
}
