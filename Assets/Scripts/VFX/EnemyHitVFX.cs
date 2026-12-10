using FinalDemo.Enemies;
using UnityEngine;

namespace FinalDemo.VFX
{
    [RequireComponent(typeof(EnemyBase))]
    public class EnemyHitVFX : MonoBehaviour
    {
        [SerializeField] private ParticleSystem hitEffectPrefab;
        [SerializeField] private ParticleSystem deathEffectPrefab;
        [SerializeField] private bool useColliderCenter = true;
        [SerializeField] private Vector3 spawnOffset = new Vector3(0f, 1f, 0f);

        private EnemyBase enemy;
        private Vector3 localCenter;

        private void Awake()
        {
            enemy = GetComponent<EnemyBase>();
            localCenter = spawnOffset;

            if (!useColliderCenter)
                return;

            Collider col = GetComponentInChildren<Collider>();
            if (col != null && col.enabled)
                localCenter = col.bounds.center - transform.position;
        }

        private void OnEnable()
        {
            enemy.onDamaged.AddListener(PlayHit);
            enemy.onDeath.AddListener(PlayDeath);
        }

        private void OnDisable()
        {
            enemy.onDamaged.RemoveListener(PlayHit);
            enemy.onDeath.RemoveListener(PlayDeath);
        }

        private void PlayHit()
        {
            Spawn(hitEffectPrefab);
        }

        private void PlayDeath()
        {
            Spawn(deathEffectPrefab);
        }

        private void Spawn(ParticleSystem prefab)
        {
            if (prefab == null)
                return;

            Instantiate(prefab, transform.position + localCenter, Quaternion.identity);
        }
    }
}
