namespace FinalDemo.Enemies
{
    /// <summary>
    /// 可受傷害的物件介面。
    /// 敵人已實作此介面；玩家組若讓 Player 也實作它，敵人的攻擊就會直接呼叫 TakeDamage。
    /// （沒有實作也沒關係，DamageUtility 會改用 SendMessage("TakeDamage", float)）
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }
}
