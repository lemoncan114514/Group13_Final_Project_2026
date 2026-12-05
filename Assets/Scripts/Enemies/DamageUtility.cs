using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 統一處理「對某個物件造成傷害」。
    /// 1. 先找 IDamageable（往父物件找）
    /// 2. 找不到就用 SendMessageUpwards("TakeDamage", amount)，
    ///    所以玩家腳本只要有 public void TakeDamage(float amount) 就能收到傷害。
    /// </summary>
    public static class DamageUtility
    {
        public static void ApplyDamage(GameObject target, float amount)
        {
            if (target == null || amount <= 0f) return;

            IDamageable damageable = target.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                damageable.TakeDamage(amount);
                return;
            }

            target.SendMessageUpwards("TakeDamage", amount, SendMessageOptions.DontRequireReceiver);
        }

        /// <summary>這個 Collider 是不是屬於某個敵人（用來避免敵人互相傷害）。</summary>
        public static bool IsEnemy(Component c)
        {
            return c != null && c.GetComponentInParent<EnemyBase>() != null;
        }
    }
}
