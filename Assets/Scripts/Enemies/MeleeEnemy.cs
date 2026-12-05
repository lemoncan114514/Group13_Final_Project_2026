using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 近戰敵人。雜魚 (Enemy_Grunt) 與普通敵人 (Enemy_Brute) 共用這個腳本，只是 Prefab 上的數值不同。
    ///
    /// 流程：追擊玩家 → 進入 attack.range → 停下 → 蓄力 → 往前撲咬 → 往後退開 → 收招 → 再次追擊
    /// （attack.style 改成 Stationary 就是原地攻擊）
    /// 攻擊細節請看 MeleeAttack。
    /// </summary>
    public class MeleeEnemy : EnemyBase
    {
        [Header("近戰攻擊")]
        [SerializeField] private MeleeAttack attack = new MeleeAttack();

        public MeleeAttack Attack => attack;

        protected override void Awake()
        {
            base.Awake();
            agent.stoppingDistance = attack.range * 0.8f;
        }

        protected override void TickBehaviour(float distance)
        {
            State = EnemyState.Attack;

            // 攻擊中：移動由攻擊 Coroutine 控制
            if (attackRoutine != null) return;

            if (distance <= attack.range)
            {
                StopMoving();
                FaceTarget();
                if (CanStartAttack && attack.IsReady && AngleToTarget() < 45f)
                    StartMeleeAttack(attack);
            }
            else
            {
                State = EnemyState.Chase;
                MoveTo(target.position);
            }
        }

        protected override void OnDrawGizmosSelected()
        {
            base.OnDrawGizmosSelected();
            DrawMeleeGizmos(attack, Color.red);
        }
    }
}
