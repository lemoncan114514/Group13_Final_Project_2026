using System;
using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 一種近戰攻擊的設定（MeleeEnemy 的主攻擊、RangedEnemy 的近距離咬擊都用這個）。
    ///
    /// 動作流程 (style = LungeAndRetreat，像螞蟻往前咬)：
    ///   [Windup 蓄力] 原地面向玩家 windup 秒
    ///   [Lunge 撲咬] 在 lungeDuration 秒內往前衝 lungeDistance 公尺，途中碰到玩家就造成傷害（一次）
    ///   [Retreat 後退] 在 retreatDuration 秒內往後退 retreatDistance 公尺（持續面向玩家）
    ///   [Recovery 收招] 停 recovery 秒後恢復行動
    /// style = Stationary 時不移動，蓄力結束當下判定一次傷害。
    /// </summary>
    [Serializable]
    public class MeleeAttack
    {
        public enum Style
        {
            [Tooltip("原地攻擊")] Stationary,
            [Tooltip("往前撲咬再後退")] LungeAndRetreat
        }

        [Tooltip("攻擊方式")]
        public Style style = Style.LungeAndRetreat;

        [Header("傷害")]
        [Min(0f)] public float damage = 5f;
        [Tooltip("玩家在這個距離內就會開始攻擊（撲咬型要比 hitReach 大，靠撲的補足距離）")]
        [Min(0f)] public float range = 2.5f;
        [Tooltip("判定距離：玩家中心離敵人中心多近算打到")]
        [Min(0f)] public float hitReach = 1.2f;
        [Tooltip("判定扇形角度 (度)")]
        [Range(0f, 360f)] public float hitAngle = 100f;
        [Tooltip("攻擊開始到可以再次攻擊的時間 (秒)")]
        [Min(0f)] public float cooldown = 1.2f;
        [Tooltip("對有 Rigidbody 的目標施加的擊退力（0 = 不擊退）")]
        [Min(0f)] public float knockbackForce = 0f;

        [Header("時間")]
        [Tooltip("蓄力時間 (秒)：看到動作到真正出手")]
        [Min(0f)] public float windup = 0.3f;
        [Tooltip("收招時間 (秒)：攻擊結束後的破綻")]
        [Min(0f)] public float recovery = 0.3f;

        [Header("撲咬 / 後退 (LungeAndRetreat)")]
        [Min(0f)] public float lungeDistance = 1.5f;
        [Min(0.01f)] public float lungeDuration = 0.15f;
        [Tooltip("撲的途中離玩家這麼近就停下（避免穿過玩家）")]
        [Min(0f)] public float contactDistance = 0.9f;
        [Min(0f)] public float retreatDistance = 1.5f;
        [Min(0.01f)] public float retreatDuration = 0.35f;

        [Header("動畫")]
        [Tooltip("勾選後，傷害改由動畫事件 AnimEvent_AttackHit() 觸發（撲咬型仍會移動）")]
        public bool useAnimationEvent = false;

        [NonSerialized] public float readyTime;
        [NonSerialized] public bool hitDealt;

        public bool IsReady => Time.time >= readyTime;
    }
}
