using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public abstract class PickupBase : MonoBehaviour
{
    [Header("Idle animation")]
    public Transform visual;
    public float spinSpeed = 90f;
    public float bobHeight = 0.15f;

    [Header("Events")]
    public UnityEvent onPickedUp = new UnityEvent();

    private Vector3 visualStart;
    private bool used;

    protected virtual void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    protected virtual void Start()
    {
        if (visual != null)
            visualStart = visual.localPosition;
    }

    protected virtual void Update()
    {
        if (visual == null)
            return;

        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        visual.localPosition = visualStart + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
    }

    private void OnTriggerEnter(Collider other)
    {
        TryPickup(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryPickup(other);
    }

    private void TryPickup(Collider other)
    {
        if (used || !isActiveAndEnabled)
            return;

        WeaponInventory inventory = other.GetComponentInParent<WeaponInventory>();
        if (inventory == null || !inventory.isActiveAndEnabled)
            return;

        if (!Give(inventory))
            return;

        used = true;
        onPickedUp.Invoke();
        Destroy(gameObject);
    }

    protected abstract bool Give(WeaponInventory inventory);
}
