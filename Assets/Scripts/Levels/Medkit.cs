using UnityEngine;
using UnityEngine.Events;

// Medkit pickup (tag/layer "Pickable_Item", trigger collider).
// On touch by the player (tag "Players") it calls  public void Heal(float amount)
// on any script of the player, then disappears.
[RequireComponent(typeof(Collider))]
public class Medkit : MonoBehaviour
{
    public float healAmount = 30f;
    public UnityEvent onPickedUp; // e.g. play the healing SFX here

    [Header("Idle animation")]
    public Transform visual;
    public float spinSpeed = 90f;
    public float bobHeight = 0.15f;

    Vector3 visualStart;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void Start()
    {
        if (visual) visualStart = visual.localPosition;
    }

    void Update()
    {
        if (!visual) return;
        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        visual.localPosition = visualStart + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Players")) return;
        // Collider may sit on a child of the player, so search upwards.
        other.SendMessageUpwards("Heal", healAmount, SendMessageOptions.DontRequireReceiver);
        onPickedUp.Invoke();
        Destroy(gameObject);
    }
}
