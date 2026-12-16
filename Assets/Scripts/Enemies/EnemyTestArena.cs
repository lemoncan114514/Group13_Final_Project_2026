using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 敵人測試場景 (Test_Enemies) 專用工具，正式關卡不需要放。
    /// 按鍵生成敵人，並在畫面左上角顯示敵人狀態和玩家受到的傷害。
    /// </summary>
    public class EnemyTestArena : MonoBehaviour
    {
        [Header("敵人 Prefab")]
        [SerializeField] private EnemyBase toxicPrefab;
        [SerializeField] private EnemyBase bossPrefab;
        [SerializeField] private EnemyBase gruntPrefab;
        [SerializeField] private EnemyBase brutePrefab;
        [SerializeField] private EnemyBase rangedPrefab;
        [SerializeField] private EnemyBase minionPrefab;

        [Header("設定")]
        [Tooltip("敵人生成的位置（留空 = 這個物件的位置）")]
        [SerializeField] private Transform spawnPoint;
        [Tooltip("無敵：傷害照算，但馬上補滿血（按 I 切換）")]
        [SerializeField] private bool invincible = true;

        private PlayerHealth player;
        private PlayerAttack playerAttack;
        private float lastHealth;
        private float lastDamage;
        private float totalDamage;
        private GUIStyle style;

        private void Start()
        {
            player = FindFirstObjectByType<PlayerHealth>();
            if (player == null)
            {
                Debug.LogWarning("[EnemyTestArena] 場景裡找不到玩家。", this);
                return;
            }
            playerAttack = player.GetComponent<PlayerAttack>();
            lastHealth = player.CurrentHealth;
            player.onHealthChanged.AddListener(OnPlayerHealthChanged);
        }

        private void OnDestroy()
        {
            if (player != null) player.onHealthChanged.RemoveListener(OnPlayerHealthChanged);
        }

        private void OnPlayerHealthChanged(float current, float max)
        {
            if (current < lastHealth)
            {
                lastDamage = lastHealth - current;
                totalDamage += lastDamage;
            }
            lastHealth = current;
        }

        private void Update()
        {
            if (invincible && player != null && !player.IsDead && player.CurrentHealth < player.MaxHealth)
                player.Heal(player.MaxHealth);

            Keyboard k = Keyboard.current;
            if (k == null) return;

            if (k.tKey.wasPressedThisFrame) Spawn(toxicPrefab);
            if (k.bKey.wasPressedThisFrame) Spawn(bossPrefab);
            if (k.gKey.wasPressedThisFrame) Spawn(gruntPrefab);
            if (k.hKey.wasPressedThisFrame) Spawn(brutePrefab);
            if (k.yKey.wasPressedThisFrame) Spawn(rangedPrefab);
            if (k.mKey.wasPressedThisFrame) Spawn(minionPrefab);

            if (k.pKey.wasPressedThisFrame) HalveHealth();
            if (k.kKey.wasPressedThisFrame) KillAll();
            if (k.cKey.wasPressedThisFrame) ClearAll();
            if (k.iKey.wasPressedThisFrame) invincible = !invincible;
            if (k.nKey.wasPressedThisFrame && playerAttack != null) playerAttack.rangedStorageAmmo = 999;
            if (k.lKey.wasPressedThisFrame) ReloadScene();
        }

        public EnemyBase Spawn(EnemyBase prefab)
        {
            if (prefab == null) return null;
            Vector3 p = spawnPoint != null ? spawnPoint.position : transform.position;
            Vector2 r = Random.insideUnitCircle * 2f;
            if (NavMesh.SamplePosition(p + new Vector3(r.x, 0f, r.y), out NavMeshHit hit, 4f, NavMesh.AllAreas))
                p = hit.position;
            return Instantiate(prefab, p, Quaternion.identity);
        }

        /// <summary>把所有敵人打到剩一半血（用來快速看魔王第二階段）。</summary>
        public void HalveHealth()
        {
            foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
                if (!e.IsDead) e.TakeDamage(e.CurrentHealth - e.MaxHealth * 0.5f);
        }

        /// <summary>殺掉所有敵人（會觸發死亡效果，例如死亡毒霧）。</summary>
        public void KillAll()
        {
            foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
                if (e != null && !e.IsDead) e.Kill();
        }

        /// <summary>直接清空場上的敵人、子彈和毒霧（不觸發死亡效果），並把傷害統計歸零。</summary>
        public void ClearAll()
        {
            foreach (EnemyBase e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)) Destroy(e.gameObject);
            foreach (PoisonZone z in FindObjectsByType<PoisonZone>(FindObjectsSortMode.None)) Destroy(z.gameObject);
            foreach (PoisonGlob g in FindObjectsByType<PoisonGlob>(FindObjectsSortMode.None)) Destroy(g.gameObject);
            foreach (EnemyProjectile b in FindObjectsByType<EnemyProjectile>(FindObjectsSortMode.None)) Destroy(b.gameObject);
            lastDamage = totalDamage = 0f;
        }

        private static void ReloadScene()
        {
#if UNITY_EDITOR
            // 測試場景沒有加進 Build Settings，所以用 Editor 的方式重新載入
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                SceneManager.GetActiveScene().path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
#endif
        }

        // =====================================================================
        private void OnGUI()
        {
            if (style == null)
                style = new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true, wordWrap = false };

            GUILayout.BeginArea(new Rect(10, 10, 560, Screen.height - 20));
            GUILayout.BeginVertical(GUI.skin.box);
            GUILayout.Label("<b>生成</b>  T 毒霧  B 魔王  G 雜魚  H 普通  Y 遠程  M 小蟲", style);
            GUILayout.Label("<b>工具</b>  P 打到半血  K 全部殺死  C 清空  I 無敵  N 補子彈  L 重來", style);
            if (player != null)
                GUILayout.Label($"<b>玩家</b>  無敵：{(invincible ? "開" : "關")}   上次受傷：{lastDamage:0.#}   累計受傷：{totalDamage:0.#}", style);
            GUILayout.EndVertical();

            EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
            if (enemies.Length > 0)
            {
                GUILayout.BeginVertical(GUI.skin.box);
                int shown = 0;
                foreach (EnemyBase e in enemies)
                {
                    if (++shown > 10) { GUILayout.Label($"…共 {enemies.Length} 隻", style); break; }
                    GUILayout.Label(Describe(e), style);
                }
                GUILayout.EndVertical();
            }
            GUILayout.EndArea();
        }

        private static readonly string[] AttackNames = { "近戰", "遠程", "範圍毒霧", "衝鋒", "召喚" };
        private static readonly string[] PhaseNames = { "", "蓄力", "出招", "後退", "收招" };

        private static string Describe(EnemyBase e)
        {
            string action;
            if (e.IsDead) action = "死亡";
            else if (e.IsAttacking)
                action = $"<color=orange>{AttackNames[Mathf.Clamp(e.CurrentAttackType, 0, 4)]} - {PhaseNames[(int)e.CurrentAttackPhase]}</color>";
            else action = e.State switch
            {
                EnemyBase.EnemyState.Chase => "追擊",
                EnemyBase.EnemyState.Attack => "等待出招",
                EnemyBase.EnemyState.Patrol => "巡邏",
                _ => "待機"
            };

            string extra = "";
            if (e is BossEnemy boss)
            {
                extra = $"  第 {boss.Phase} 階段";
                if (boss.IsStunned) extra += "  <color=yellow>暈眩！</color>";
            }
            return $"{e.name.Replace("(Clone)", "")}  {e.CurrentHealth:0}/{e.MaxHealth:0}  {action}{extra}";
        }
    }
}
