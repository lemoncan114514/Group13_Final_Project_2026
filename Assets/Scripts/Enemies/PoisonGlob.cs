using UnityEngine;

namespace FinalDemo.Enemies
{
    /// <summary>
    /// 拋物線飛行的毒液球（只負責外觀）。
    /// 落點的毒霧在丟出去的當下就已經生成（預警圈 = 飛行時間），球落地時毒霧剛好生效，
    /// 所以球本身沒有 Collider，不會被牆擋、也不會打到人。
    /// </summary>
    public class PoisonGlob : MonoBehaviour
    {
        [Tooltip("落地時生成的特效（可留空）")]
        [SerializeField] private GameObject landEffectPrefab;

        private Vector3 start;
        private Vector3 end;
        private float flightTime = 1f;
        private float arcHeight = 3f;
        private float t;
        private bool launched;

        public static PoisonGlob Launch(PoisonGlob prefab, Vector3 from, Vector3 to, float flightTime, float arcHeight)
        {
            if (prefab == null) return null;
            PoisonGlob g = Instantiate(prefab, from, Quaternion.identity);
            g.start = from;
            g.end = to;
            g.flightTime = Mathf.Max(0.05f, flightTime);
            g.arcHeight = arcHeight;
            g.launched = true;
            return g;
        }

        private void Update()
        {
            if (!launched) return;
            t = Mathf.Min(1f, t + Time.deltaTime / flightTime);
            Vector3 p = Vector3.Lerp(start, end, t);
            p.y += arcHeight * 4f * t * (1f - t);
            transform.position = p;

            if (t >= 1f)
            {
                if (landEffectPrefab != null) Instantiate(landEffectPrefab, end, Quaternion.identity);
                Destroy(gameObject);
            }
        }
    }
}
