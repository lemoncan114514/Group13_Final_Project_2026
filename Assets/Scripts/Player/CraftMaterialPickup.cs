using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class CraftMaterialPickup : MonoBehaviour
{
  [SerializeField] private WeaponInventory.CraftIngredient ingredient = WeaponInventory.CraftIngredient.Lighter;

  private void Reset() { GetComponent<Collider>().isTrigger = true; }

  private void OnTriggerEnter(Collider other)
  {
    WeaponInventory inventory = other.GetComponentInParent<WeaponInventory>();
    if (inventory != null && inventory.CollectCraftIngredient(ingredient))
      Destroy(gameObject);
  }
}
