using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
  [SerializeField] private WeaponData weapon;
  [SerializeField, Range(1, 9)] private int preferredSlot = 1;
  [SerializeField] private bool destroyWhenCollected = true;

  private void Reset() { GetComponent<Collider>().isTrigger = true; }

  private void OnTriggerEnter(Collider other)
  {
    WeaponInventory inventory = other.GetComponentInParent<WeaponInventory>();
    if (inventory == null || weapon == null) return;
    PlayerHealth health = inventory.GetComponent<PlayerHealth>();
    if (health != null && health.IsDead) return;
    if (!inventory.AddWeapon(weapon, preferredSlot)) return;
    if (destroyWhenCollected) Destroy(gameObject);
    else gameObject.SetActive(false);
  }
}
