using UnityEngine;
using UnityEngine.AI;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 飛行雜魚：繼承 EnemyBase，以相容目前 PlayerAttack 的槍械/近戰命中、
    /// EnemyBase 生命/死亡事件與 LevelClearDoor 的 Enemies Tag 計數。
    /// 移動不用地面 NavMesh；由 Kinematic Rigidbody 進行 3D 追擊、盤旋與俯衝咬擊。
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class FlyingMinionEnemy : EnemyBase
    {
        protected override void TickBehaviour(float distance)
        {
            // 飛行敵人的 AI 已經由 FixedUpdate() 處理。
        }
        private enum FlightAction { Roam, Chase, Windup, Dive, Recover }

        [Header("飛行與追擊")]
        [Tooltip("平常飛在玩家原點上方的高度（公尺）")]
        [SerializeField, Min(0.2f)] private float hoverHeight = 1.65f;
        [Tooltip("保持在玩家周圍的水平距離")]
        [SerializeField, Min(0.4f)] private float preferredDistance = 2.6f;
        [SerializeField, Min(0f)] private float acceleration = 20f;
        [SerializeField, Min(0.1f)] private float obstacleRadius = 0.28f;
        [SerializeField] private LayerMask obstacleMask = ~0;
        [Tooltip("巡邏時在出生點上下浮動的幅度")]
        [SerializeField, Min(0f)] private float patrolAltitudeVariation = 0.5f;
        [SerializeField, Min(0f)] private float orbitSpeed = 0.8f;

        [Header("俯衝咬擊")]
        [SerializeField, Min(0f)] private float biteDamage = 4f;
        [SerializeField, Min(0.1f)] private float attackStartDistance = 3.5f;
        [Tooltip("敵人到玩家上半身附近的 3D 距離小於此數值時造成一次傷害")]
        [SerializeField, Min(0.1f)] private float biteHitDistance = 1.15f;
        [SerializeField] private float playerHitHeight = 0.85f;
        [SerializeField, Min(0f)] private float attackWindup = 0.35f;
        [SerializeField, Min(0.05f)] private float diveDuration = 0.4f;
        [SerializeField, Min(0.1f)] private float diveSpeed = 12f;
        [SerializeField, Min(0f)] private float recoveryDuration = 0.55f;
        [SerializeField, Min(0.05f)] private float attackCooldown = 1.8f;
        [SerializeField, Min(0f)] private float retreatDistance = 2f;

        [Header("外觀（Prefab 已連好；可自行換模型）")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform leftWing;
        [SerializeField] private Transform rightWing;
        [SerializeField, Min(0f)] private float hoverBobAmplitude = 0.13f;
        [SerializeField, Min(0f)] private float hoverBobFrequency = 3.2f;
        [SerializeField, Min(0f)] private float wingFlapFrequency = 15f;
        [SerializeField, Range(0f, 85f)] private float wingFlapAngle = 50f;

        private Rigidbody body;
        private FlightAction flightAction;
        private Vector3 homePosition;
        private Vector3 patrolPoint;
        private Vector3 retreatPoint;
        private Vector3 flightVelocity;
        private Vector3 visualBasePosition;
        private Quaternion leftWingBaseRotation;
        private Quaternion rightWingBaseRotation;
        private float nextPatrolTime;
        private float nextSearchTime;
        private float attackReadyTime;
        private float phaseEndTime;
        private float orbitDirection;
        private bool attackHasHit;

        protected override void Awake()
        {
            base.Awake();

            // EnemyBase 為了其他敵人仍要求 NavMeshAgent；飛行敵人主動關閉它。
            // Prefab 上也已設為 Disabled，不需要 Bake 空中的 NavMesh。
            if (agent != null) agent.enabled = false;

            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;

            homePosition = transform.position;
            patrolPoint = homePosition;
            orbitDirection = Random.value < 0.5f ? -1f : 1f;
            flightAction = FlightAction.Roam;
            nextPatrolTime = Time.time + Random.Range(0.2f, 1.3f);

            if (visualRoot != null) visualBasePosition = visualRoot.localPosition;
            if (leftWing != null) leftWingBaseRotation = leftWing.localRotation;
            if (rightWing != null) rightWingBaseRotation = rightWing.localRotation;
        }

        protected override void Start()
        {
            base.Start();
            homePosition = transform.position;
            patrolPoint = homePosition;
        }

        // base.Update 需要地面 NavMesh，因此飛行敵人自行更新索敵、外觀和動畫。
        protected override void Update()
        {
            if (isDead) return;

            if (target == null && Time.time >= nextSearchTime)
            {
                nextSearchTime = Time.time + 1f;
                TryFindTarget();
            }

            if (target != null && hasAggro) FaceTarget();
            else if (flightVelocity.sqrMagnitude > 0.1f) TurnFacingTowards(flightVelocity);

            UpdateVisual();
            UpdateAnimator();
        }

        private void FixedUpdate()
        {
            if (isDead || body == null) return;

            float dt = Time.fixedDeltaTime;
            Vector3 destination = body.position;
            float speed = moveSpeed;

            // 玩家死亡後停止攻擊，不再繼續造成傷害。
            bool targetAlive = target != null && target.gameObject.activeInHierarchy;
            if (targetAlive)
            {
                PlayerHealth playerHealth = target.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null && playerHealth.IsDead) targetAlive = false;
            }

            bool aggro = targetAlive && UpdateAggro();
            if (!aggro) hasAggro = false;

            if (!aggro && (flightAction == FlightAction.Windup ||
                           flightAction == FlightAction.Dive ||
                           flightAction == FlightAction.Recover))
                CancelAttack();

            if (isStaggered)
            {
                State = EnemyState.Idle;
                MoveFlight(body.position, speed, dt);
                return;
            }

            if (aggro)
            {
                switch (flightAction)
                {
                    case FlightAction.Windup:
                        State = EnemyState.Attack;
                        destination = body.position;
                        if (Time.time >= phaseEndTime)
                        {
                            flightAction = FlightAction.Dive;
                            attackPhase = AttackPhase.Lunge;
                            phaseEndTime = Time.time + diveDuration;
                        }
                        break;

                    case FlightAction.Dive:
                        State = EnemyState.Attack;
                        destination = PlayerHitPoint();
                        speed = diveSpeed;
                        TryBite();
                        if (attackHasHit || Time.time >= phaseEndTime)
                            BeginRecovery();
                        break;

                    case FlightAction.Recover:
                        State = EnemyState.Attack;
                        destination = retreatPoint;
                        if (Time.time >= phaseEndTime)
                        {
                            EndAttack();
                            flightAction = FlightAction.Chase;
                        }
                        break;

                    default:
                        flightAction = FlightAction.Chase;
                        State = EnemyState.Chase;
                        destination = ChasePoint();
                        if (Time.time >= attackReadyTime &&
                            DistanceToTarget() <= attackStartDistance &&
                            CanStartAttack)
                        {
                            StartBite();
                            destination = body.position;
                        }
                        break;
                }
            }
            else
            {
                flightAction = FlightAction.Roam;
                if (enablePatrol)
                {
                    State = EnemyState.Patrol;
                    destination = PatrolPoint();
                    speed = moveSpeed * patrolSpeedMultiplier;
                }
                else
                {
                    State = EnemyState.Idle;
                    destination = homePosition;
                }
            }

            MoveFlight(destination, speed, dt);

            // 撲咬移動完成後再判定一次，避免高速掠過造成漏判。
            if (flightAction == FlightAction.Dive) TryBite();
        }

        private Vector3 ChasePoint()
        {
            Vector3 away = body.position - target.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.right;
            away.Normalize();

            Vector3 tangent = new Vector3(-away.z, 0f, away.x) * orbitDirection;
            Vector3 center = target.position + Vector3.up * hoverHeight;
            return center + away * preferredDistance + tangent * Mathf.Sin(Time.time * orbitSpeed) * 0.85f;
        }

        private Vector3 PatrolPoint()
        {
            if (Time.time >= nextPatrolTime || Vector3.Distance(body.position, patrolPoint) < 0.4f)
            {
                Vector2 circle = Random.insideUnitCircle * patrolRadius;
                patrolPoint = homePosition + new Vector3(
                    circle.x,
                    Random.Range(-patrolAltitudeVariation, patrolAltitudeVariation),
                    circle.y);
                nextPatrolTime = Time.time + Random.Range(2.5f, 5f);
            }
            return patrolPoint;
        }

        private Vector3 PlayerHitPoint() => target.position + Vector3.up * playerHitHeight;

        private void StartBite()
        {
            attackReadyTime = Time.time + attackCooldown;
            attackHasHit = false;
            flightAction = FlightAction.Windup;
            phaseEndTime = Time.time + attackWindup;
            BeginAttack(AttackTypeMelee);
            attackPhase = AttackPhase.Windup;
        }

        private void TryBite()
        {
            if (attackHasHit || isDead || target == null) return;
            if (Vector3.Distance(body.position, PlayerHitPoint()) > biteHitDistance) return;

            attackHasHit = true;
            DamageUtility.ApplyDamage(target.gameObject, biteDamage);
        }

        private void BeginRecovery()
        {
            attackPhase = AttackPhase.Recovery;
            flightAction = FlightAction.Recover;
            phaseEndTime = Time.time + recoveryDuration;
            Vector3 away = body.position - target.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = -facing;
            retreatPoint = target.position + away.normalized *
                (preferredDistance + retreatDistance) + Vector3.up * hoverHeight;
        }

        // 用 Rigidbody.MovePosition 移動，並以 SphereCast 避開牆壁/天花板。
        // 忽略自己的碰撞體與玩家碰撞體（俯衝需要靠近玩家來判定傷害）。
        private void MoveFlight(Vector3 goal, float maxSpeed, float dt)
        {
            Vector3 diff = goal - body.position;
            Vector3 wishedVelocity = diff.sqrMagnitude > 0.0025f
                ? diff.normalized * Mathf.Min(maxSpeed, diff.magnitude / dt)
                : Vector3.zero;

            float currentAcceleration = flightAction == FlightAction.Dive
                ? Mathf.Max(acceleration, diveSpeed * 5f) : acceleration;
            flightVelocity = Vector3.MoveTowards(
                flightVelocity, wishedVelocity, currentAcceleration * dt);
            Vector3 step = flightVelocity * dt;
            if (step.sqrMagnitude <= 0.0000001f) return;

            float distance = step.magnitude;
            Vector3 direction = step / distance;
            float allowedDistance = distance;
            RaycastHit[] hits = Physics.SphereCastAll(
                body.position, obstacleRadius, direction, distance + 0.05f,
                obstacleMask, QueryTriggerInteraction.Ignore);

            foreach (RaycastHit hit in hits)
            {
                if (hit.collider == null || hit.collider.transform.IsChildOf(transform)) continue;
                if (target != null &&
                    (hit.collider.transform.IsChildOf(target) || target.IsChildOf(hit.collider.transform)))
                    continue;
                if (hit.distance < allowedDistance + 0.05f)
                    allowedDistance = Mathf.Min(allowedDistance, Mathf.Max(0f, hit.distance - 0.05f));
            }

            if (allowedDistance < distance * 0.2f)
                flightVelocity = Vector3.zero;
            body.MovePosition(body.position + direction * allowedDistance);
        }

        private void UpdateVisual()
        {
            float t = Time.time;
            if (visualRoot != null)
            {
                visualRoot.localPosition = visualBasePosition +
                    Vector3.up * (Mathf.Sin(t * hoverBobFrequency * Mathf.PI * 2f) * hoverBobAmplitude);
                Camera cam = viewCamera != null ? viewCamera : Camera.main;
                if (cam != null)
                    visualRoot.LookAt(cam.transform.position); // Quad 面向玩家（與現有 Billboard 一致）
            }

            float flap = Mathf.Sin(t * wingFlapFrequency * Mathf.PI * 2f) * wingFlapAngle;
            if (leftWing != null)
                leftWing.localRotation = leftWingBaseRotation * Quaternion.Euler(0f, flap, 0f);
            if (rightWing != null)
                rightWing.localRotation = rightWingBaseRotation * Quaternion.Euler(0f, -flap, 0f);
        }

        protected override bool CheckGrounded() => false;

        protected override void UpdateAnimator()
        {
            base.UpdateAnimator();
            float speed = flightVelocity.magnitude;
            Vector2 screenMove = ToViewSpace(flightVelocity);
            SetFloat(AnimSpeed, speed, 0.1f);
            SetFloat(AnimNormalizedSpeed, moveSpeed > 0f ? Mathf.Clamp01(speed / moveSpeed) : 0f, 0.1f);
            SetFloat(AnimMoveX, moveSpeed > 0f ? screenMove.x / moveSpeed : 0f, 0.1f);
            SetFloat(AnimMoveY, moveSpeed > 0f ? screenMove.y / moveSpeed : 0f, 0.1f);
            SetBool(AnimIsGrounded, false);
        }

        protected override void CancelAttack()
        {
            base.CancelAttack();
            flightAction = FlightAction.Chase;
            attackHasHit = false;
        }

        protected override void OnValidate()
        {
            base.OnValidate();
            obstacleRadius = Mathf.Max(0.1f, obstacleRadius);
            attackStartDistance = Mathf.Max(attackStartDistance, biteHitDistance);
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, obstacleRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackStartDistance);
        }
    }
}
