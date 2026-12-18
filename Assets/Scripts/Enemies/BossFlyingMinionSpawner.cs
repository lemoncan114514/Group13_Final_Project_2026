using System.Collections.Generic;
using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 掛在魔王身上就能週期性召喚 FlyingMinionEnemy。
    /// 也可由魔王攻擊程式 / Animator Animation Event / UnityEvent 呼叫 SummonFlyingMinions()。
    /// 不需要修改現有 EnemyBase、PlayerAttack 或原先 Prefab。
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BossFlyingMinionSpawner : MonoBehaviour
    {
        [Header("Prefab / 魔王")]
        [SerializeField] private FlyingMinionEnemy flyingMinionPrefab;
        [Tooltip("魔王若繼承 EnemyBase，可指定該元件；留空會尋找同物件的 EnemyBase")]
        [SerializeField] private EnemyBase bossEnemy;
        [Tooltip("魔王死亡時是否將已召喚的雜魚一併移除")]
        [SerializeField] private bool clearMinionsOnBossDeath = false;

        [Header("自動召喚")]
        [SerializeField] private bool autoSummon = true;
        [SerializeField, Min(0f)] private float initialDelay = 4f;
        [SerializeField, Min(0.2f)] private float summonInterval = 12f;
        [SerializeField, Min(1)] private int minionsPerWave = 3;
        [SerializeField, Min(1)] private int maxAliveMinions = 8;

        [Header("生成位置")]
        [Tooltip("有設定的話優先從這些 Transform 出生；不設定則環繞魔王隨機出生")]
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Min(0f)] private float spawnRadiusMin = 2f;
        [SerializeField, Min(0f)] private float spawnRadiusMax = 4f;
        [SerializeField] private float spawnHeight = 1.8f;
        [Tooltip("檢查生成點附近是否被牆/天花板/其他物件擋住")]
        [SerializeField, Min(0.05f)] private float spawnClearance = 0.4f;
        [SerializeField] private LayerMask spawnBlockingMask = ~0;

        private readonly List<FlyingMinionEnemy> activeMinions = new List<FlyingMinionEnemy>();
        private readonly Collider[] clearanceHits = new Collider[32];
        private float nextSummonTime;
        private bool bossDeathHandled;

        public int AliveMinionCount
        {
            get { PurgeInactive(); return activeMinions.Count; }
        }

        private void Awake()
        {
            if (bossEnemy == null) bossEnemy = GetComponent<EnemyBase>();
        }

        private void OnEnable()
        {
            nextSummonTime = Time.time + initialDelay;
        }

        private void Update()
        {
            if (bossEnemy != null && bossEnemy.IsDead)
            {
                if (!bossDeathHandled)
                {
                    bossDeathHandled = true;
                    if (clearMinionsOnBossDeath) ClearAllMinions();
                }
                return;
            }

            if (!autoSummon || Time.time < nextSummonTime) return;
            nextSummonTime = Time.time + summonInterval;
            SummonFlyingMinions();
        }

        /// <summary>供 Animator、UnityEvent 或魔王攻擊程式直接呼叫，召喚一波。</summary>
        public void SummonFlyingMinions()
        {
            SummonCount(minionsPerWave);
        }

        /// <summary>供程式使用，召喚指定數量（受 maxAliveMinions 限制）。</summary>
        public int SummonCount(int count)
        {
            if (flyingMinionPrefab == null)
            {
                Debug.LogWarning($"[{name}] 尚未指定 Flying Minion Prefab。", this);
                return 0;
            }
            if (bossEnemy != null && bossEnemy.IsDead) return 0;

            PurgeInactive();
            int remaining = Mathf.Max(0, maxAliveMinions - activeMinions.Count);
            int spawnCount = Mathf.Min(Mathf.Max(0, count), remaining);
            int spawned = 0;

            for (int i = 0; i < spawnCount; i++)
            {
                if (!TrySpawnPosition(i, out Vector3 position)) continue;
                FlyingMinionEnemy minion = Instantiate(
                    flyingMinionPrefab, position, Quaternion.identity);
                minion.name = "Enemy_FlyingMinion_Summoned";

                if (bossEnemy != null && bossEnemy.Target != null)
                    minion.Target = bossEnemy.Target;

                activeMinions.Add(minion);
                spawned++;
            }
            return spawned;
        }

        /// <summary>關閉自動生成（手動 SummonFlyingMinions 仍可使用）。</summary>
        public void StopAutoSummon() => autoSummon = false;

        public void StartAutoSummon()
        {
            autoSummon = true;
            nextSummonTime = Time.time + summonInterval;
        }

        /// <summary>立即清除本元件生成的所有雜魚。</summary>
        public void ClearAllMinions()
        {
            foreach (FlyingMinionEnemy minion in activeMinions)
                if (minion != null) Destroy(minion.gameObject);
            activeMinions.Clear();
        }

        private void PurgeInactive()
        {
            activeMinions.RemoveAll(m => m == null || m.IsDead);
        }

        private bool TrySpawnPosition(int index, out Vector3 position)
        {
            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
                {
                    Transform point = spawnPoints[(index + attempt) % spawnPoints.Length];
                    if (point == null || !IsSpawnClear(point.position)) continue;
                    position = point.position;
                    return true;
                }
            }
            else
            {
                for (int attempt = 0; attempt < 12; attempt++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float radius = Random.Range(spawnRadiusMin, spawnRadiusMax);
                    Vector3 sample = transform.position +
                        new Vector3(Mathf.Cos(angle) * radius, spawnHeight,
                                    Mathf.Sin(angle) * radius);
                    if (!IsSpawnClear(sample)) continue;
                    position = sample;
                    return true;
                }
            }
            position = default(Vector3);
            return false;
        }

        private bool IsSpawnClear(Vector3 location)
        {
            int count = Physics.OverlapSphereNonAlloc(
                location, spawnClearance, clearanceHits,
                spawnBlockingMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = clearanceHits[i];
                clearanceHits[i] = null;
                if (collider == null || collider.transform.IsChildOf(transform)) continue;
                return false;
            }
            return true;
        }

        private void OnValidate()
        {
            spawnRadiusMax = Mathf.Max(spawnRadiusMin, spawnRadiusMax);
            maxAliveMinions = Mathf.Max(1, maxAliveMinions);
            minionsPerWave = Mathf.Max(1, minionsPerWave);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 1f, 1f, 0.7f);
            Vector3 center = transform.position + Vector3.up * spawnHeight;
            Gizmos.DrawWireSphere(center, spawnRadiusMin);
            Gizmos.DrawWireSphere(center, spawnRadiusMax);
        }
    }
}
