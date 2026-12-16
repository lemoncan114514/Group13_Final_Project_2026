using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class AmmoPickup : MonoBehaviour
{
  [SerializeField] private WeaponData.AmmoKind ammoKind =
    WeaponData.AmmoKind.Bullet;

  [SerializeField, Min(1)] private int amount = 24;
  [SerializeField] private bool destroyWhenCollected = true;

  private void Reset()
  {
    GetComponent<Collider>().isTrigger = true;
  }

  private void OnTriggerEnter(Collider other)
  {
    WeaponInventory inventory =
      other.GetComponentInParent<WeaponInventory>();

    if (inventory == null)
    {
      Debug.LogWarning(
        $"AmmoPickup {name}: No WeaponInventory found."
      );
      return;
    }

    PlayerHealth health = inventory.GetComponent<PlayerHealth>();

    if (health != null && health.IsDead)
      return;

    int updatedWeapons = inventory.AddAmmo(ammoKind, amount);

    Debug.Log(
      $"AmmoPickup {name}: Kind={ammoKind}, " +
      $"Amount={amount}, UpdatedWeapons={updatedWeapons}", this);

    if (updatedWeapons == 0)
      return;

    if (destroyWhenCollected)
      Destroy(gameObject);
    else
      gameObject.SetActive(false);
  }
}