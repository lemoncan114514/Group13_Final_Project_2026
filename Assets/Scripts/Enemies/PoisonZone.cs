using System.Collections.Generic;
using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 地上的毒霧區域（毒霧敵人、魔王毒液雨共用）。
    ///
    /// 流程：
    ///   [預警 Warning]  地上出現淡淡的圈圈（會閃），這段時間不會造成傷害 → 給玩家時間躲開
    ///   [生效 Active]   毒霧變濃，每 tickInterval 秒對範圍內的玩家造成 damagePerTick 傷害
    ///   [消散 Fade]     慢慢變淡後刪除
    ///
    /// 不會傷害敵人；本身沒有 Collider、Tag 也不是 Enemies，所以不會擋子彈，也不會影響「清完敵人開門」。
    /// 用 PoisonZone.Spawn(...) 生成，數值由呼叫的敵人決定（Prefab 上的數值只是預設）。
    /// </summary>
    public class PoisonZone : MonoBehaviour
    {
        [Header("範圍 / 傷害（Spawn 時會被覆寫）")]
        [SerializeField, Min(0.1f)] private float radius = 2.5f;
        [Tooltip("毒霧的高度：玩家在這個高度內都算在毒霧裡")]
        [SerializeField, Min(0.1f)] private float height = 2.5f;
        [SerializeField, Min(0f)] private float warningTime = 0.8f;
        [SerializeField, Min(0f)] private float duration = 4f;
        [SerializeField, Min(0.05f)] private float tickInterval = 0.5f;
        [SerializeField, Min(0f)] private float damagePerTick = 4f;
        [SerializeField, Min(0f)] private float fadeTime = 0.5f;
        [Tooltip("要判定哪些 Layer（之後組長設定 Layer 後可以只勾玩家）")]
        [SerializeField] private LayerMask hitMask = ~0;

        [Header("外觀")]
        [Tooltip("地上的圓盤 (Cylinder)，會自動縮放成 radius 大小。留空就沒有外觀")]
        [SerializeField] private Renderer visual;
        [Tooltip("圓盤的厚度 (m)")]
        [SerializeField, Min(0.01f)] private float visualThickness = 0.15f;
        [SerializeField] private Color warningColor = new Color(0.6f, 1f, 0.2f, 0.25f);
        [SerializeField] private Color activeColor = new Color(0.35f, 0.85f, 0.1f, 0.55f);
        [Tooltip("預警時閃爍的速度 (次/秒)")]
        [SerializeField, Min(0f)] private float warningBlinkRate = 4f;
        [Tooltip("生效時要播放的粒子特效（可留空）")]
        [SerializeField] private ParticleSystem activeEffect;

        public enum Phase { Warning, Active, Fade }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static bool warnedNoPrefab;

        private readonly HashSet<GameObject> hitThisTick = new HashSet<GameObject>();
        private MaterialPropertyBlock block;
        private GameObject owner;
        private float phaseStart;
        private float nextTick;
        private bool begun;

        public Phase CurrentPhase { get; private set; } = Phase.Warning;
        public float Radius => radius;

        // =====================================================================
        /// <summary>
        /// 在 position 生成一個毒霧。prefab 留空時會生成沒有外觀的毒霧（仍然有傷害），並在 Console 提醒。
        /// </summary>
        public static PoisonZone Spawn(PoisonZone prefab, Vector3 position, float radius, float warningTime,
            float duration, float damagePerTick, GameObject owner = null)
        {
            PoisonZone zone;
            if (prefab != null)
            {
                zone = Instantiate(prefab, position, Quaternion.identity);
            }
            else
            {
                if (!warnedNoPrefab)
                {
                    Debug.LogWarning("[PoisonZone] 沒有設定毒霧 Prefab，生成的毒霧會看不到。", owner);
                    warnedNoPrefab = true;
                }
                zone = new GameObject("PoisonZone").AddComponent<PoisonZone>();
                zone.transform.position = position;
            }

            zone.radius = Mathf.Max(0.1f, radius);
            zone.warningTime = Mathf.Max(0f, warningTime);
            zone.duration = Mathf.Max(0f, duration);
            zone.damagePerTick = Mathf.Max(0f, damagePerTick);
            zone.owner = owner;
            zone.Begin();
            return zone;
        }

        /// <summary>還在預警階段就取消（例如敵人蓄力被打斷）。已經生效的毒霧不受影響。</summary>
        public void CancelIfWarning()
        {
            if (CurrentPhase == Phase.Warning) Destroy(gameObject);
        }

        // =====================================================================
        private void Begin()
        {
            begun = true;
            CurrentPhase = Phase.Warning;
            phaseStart = Time.time;
            if (activeEffect != null) activeEffect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (visual != null)
            {
                // Cylinder 原始大小：直徑 1、高 2
                visual.transform.localScale = new Vector3(radius * 2f, visualThickness * 0.5f, radius * 2f);
                visual.transform.localPosition = new Vector3(0f, visualThickness * 0.5f, 0f);
            }
            UpdateVisual();
        }

        private void Start()
        {
            // 用 Instantiate 放在場景裡（沒有經過 Spawn）時也能運作
            if (!begun) Begin();
        }

        private void Update()
        {
            float t = Time.time - phaseStart;
            switch (CurrentPhase)
            {
                case Phase.Warning:
                    if (t >= warningTime) Activate();
                    break;

                case Phase.Active:
                    if (Time.time >= nextTick)
                    {
                        nextTick = Time.time + tickInterval;
                        DealDamage();
                    }
                    if (t >= duration)
                    {
                        CurrentPhase = Phase.Fade;
                        phaseStart = Time.time;
                        if (activeEffect != null) activeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                    }
                    break;

                case Phase.Fade:
                    if (t >= fadeTime) Destroy(gameObject);
                    break;
            }
            UpdateVisual();
        }

        private void Activate()
        {
            CurrentPhase = Phase.Active;
            phaseStart = Time.time;
            nextTick = Time.time; // 一生效就先判定一次
            if (activeEffect != null) activeEffect.Play(true);
        }

        private void DealDamage()
        {
            if (damagePerTick <= 0f) return;

            Vector3 bottom = transform.position;
            Vector3 top = bottom + Vector3.up * height;
            Collider[] hits = Physics.OverlapCapsule(bottom, top, radius, hitMask, QueryTriggerInteraction.Ignore);

            hitThisTick.Clear();
            foreach (Collider c in hits)
            {
                if (c == null || DamageUtility.IsEnemy(c)) continue;
                if (owner != null && c.transform.IsChildOf(owner.transform)) continue;

                // 水平距離要在半徑內（膠囊的上下兩端是圓的，這裡補成圓柱）
                Vector3 p = c.ClosestPoint(transform.position + Vector3.up * Mathf.Min(1f, height * 0.5f));
                Vector3 d = p - transform.position;
                if (d.y < -0.5f || d.y > height) continue;
                d.y = 0f;
                if (d.sqrMagnitude > radius * radius) continue;

                // 同一個角色有多個 Collider 時只算一次
                Component receiver = c.GetComponentInParent<IDamageable>() as Component;
                GameObject key = receiver != null ? receiver.gameObject
                    : (c.attachedRigidbody != null ? c.attachedRigidbody.gameObject : c.gameObject);
                if (!hitThisTick.Add(key)) continue;

                DamageUtility.ApplyDamage(c.gameObject, damagePerTick);
            }
        }

        private void UpdateVisual()
        {
            if (visual == null) return;
            if (block == null) block = new MaterialPropertyBlock();

            Color c;
            float t = Time.time - phaseStart;
            switch (CurrentPhase)
            {
                case Phase.Warning:
                    // 越接近生效閃得越明顯
                    float k = warningTime > 0f ? Mathf.Clamp01(t / warningTime) : 1f;
                    float blink = 0.5f + 0.5f * Mathf.Sin(t * warningBlinkRate * Mathf.PI * 2f);
                    c = warningColor;
                    c.a *= Mathf.Lerp(0.6f, 1f, k) * Mathf.Lerp(0.5f, 1f, blink);
                    break;
                case Phase.Active:
                    c = activeColor;
                    break;
                default:
                    c = activeColor;
                    c.a *= fadeTime > 0f ? 1f - Mathf.Clamp01(t / fadeTime) : 0f;
                    break;
            }

            visual.GetPropertyBlock(block);
            block.SetColor(ColorId, c);
            visual.SetPropertyBlock(block);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.4f, 1f, 0.2f, 0.8f);
            const int seg = 32;
            Vector3 prev = transform.position + new Vector3(radius, 0.05f, 0f);
            for (int i = 1; i <= seg; i++)
            {
                float a = i * Mathf.PI * 2f / seg;
                Vector3 p = transform.position + new Vector3(Mathf.Cos(a) * radius, 0.05f, Mathf.Sin(a) * radius);
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
    }
}
