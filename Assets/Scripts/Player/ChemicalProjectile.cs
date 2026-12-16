using System.Collections.Generic;
using UnityEngine;
using FinalDemo.Enemies;

[DisallowMultipleComponent]
public class ChemicalProjectile : MonoBehaviour
{
  private Vector3 direction;
  private float speed;
  private float damage;
  private float radius;
  private float distanceLeft;
  private LayerMask hitMask;
  private Transform owner;
  private bool exploded;

  public void Launch(Vector3 heading, float velocity, float hitDamage, float blastRadius,
    float maxDistance, LayerMask mask, Transform player)
  {
    direction = heading.normalized;
    speed = Mathf.Max(0.1f, velocity);
    damage = Mathf.Max(0f, hitDamage);
    radius = Mathf.Max(0.1f, blastRadius);
    distanceLeft = Mathf.Max(0.1f, maxDistance);
    hitMask = mask;
    owner = player;
    Destroy(gameObject, Mathf.Max(1f, distanceLeft / speed + 1f));
  }

  private void Update()
  {
    if (exploded) return;
    float step = Mathf.Min(speed * Time.deltaTime, distanceLeft);
    if (step <= 0f) { Explode(); return; }
    Ray ray = new Ray(transform.position, direction);
    RaycastHit[] hits = Physics.RaycastAll(ray, step + 0.12f, hitMask,
      QueryTriggerInteraction.Ignore);
    float closest = float.PositiveInfinity;
    bool contact = false;
    foreach (RaycastHit hit in hits)
    {
      if (owner != null && hit.collider.transform.IsChildOf(owner)) continue;
      if (hit.distance < closest) { closest = hit.distance; contact = true; }
    }
    if (contact)
    {
      transform.position += direction * Mathf.Min(step, closest);
      Explode();
      return;
    }
    transform.position += direction * step;
    distanceLeft -= step;
    if (distanceLeft <= 0f) Explode();
  }

  private void OnTriggerEnter(Collider other)
  {
    if (exploded || (owner != null && other.transform.IsChildOf(owner))) return;
    if (((1 << other.gameObject.layer) & hitMask.value) != 0) Explode();
  }

  private void Explode()
  {
    if (exploded) return;
    exploded = true;
    HashSet<EnemyBase> visited = new HashSet<EnemyBase>();
    foreach (Collider hit in Physics.OverlapSphere(transform.position, radius, hitMask,
      QueryTriggerInteraction.Ignore))
    {
      EnemyBase enemy = hit.GetComponentInParent<EnemyBase>();
      if (enemy != null && !enemy.IsDead && visited.Add(enemy))
        DamageUtility.ApplyDamage(enemy.gameObject, damage);
    }
    Destroy(gameObject);
  }
}
