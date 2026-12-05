using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

// Hover/press feedback for menu buttons: grows on hover, squashes on press, optional idle pulse.
// onHover is a hook for a hover sound.
public class UIButtonFx : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public float hoverScale = 1.06f;
    public float pressScale = 0.95f;
    public bool idlePulse;
    public UnityEvent onHover;

    bool hover, pressed;
    Vector3 baseScale;

    void Awake() => baseScale = transform.localScale;

    void OnDisable()
    {
        hover = pressed = false;
        transform.localScale = baseScale;
    }

    void Update()
    {
        float target = pressed ? pressScale : hover ? hoverScale : 1f;
        if (idlePulse && !hover && !pressed) target += Mathf.Sin(Time.unscaledTime * 4f) * 0.025f;
        float s = Mathf.Lerp(transform.localScale.x / baseScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        transform.localScale = baseScale * s;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        hover = true;
        onHover.Invoke();
    }

    public void OnPointerExit(PointerEventData e) => hover = pressed = false;
    public void OnPointerDown(PointerEventData e) => pressed = true;
    public void OnPointerUp(PointerEventData e) => pressed = false;
}
