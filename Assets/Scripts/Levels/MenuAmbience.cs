using UnityEngine;
using UnityEngine.UI;

// Menu background life: bug silhouettes crawl around, the giant bug breathes, the red emergency glow flickers,
// and the logo bobs. Everything uses unscaled time so it also runs while the game is paused.
public class MenuAmbience : MonoBehaviour
{
    public RectTransform[] crawlers;
    public float crawlSpeed = 90f;
    public RectTransform giant;
    public Image emergencyGlow;
    public RectTransform logo;

    float[] seeds;
    Vector2 logoBase;
    Vector3 giantScale;
    float giantRot, glowAlpha;

    void Start()
    {
        seeds = new float[crawlers.Length];
        for (int i = 0; i < seeds.Length; i++) seeds[i] = i * 17.3f + 3f;
        if (logo) logoBase = logo.anchoredPosition;
        if (giant) { giantScale = giant.localScale; giantRot = giant.localEulerAngles.z; }
        if (emergencyGlow) glowAlpha = emergencyGlow.color.a;
    }

    void Update()
    {
        float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;

        for (int i = 0; i < crawlers.Length; i++)
        {
            var c = crawlers[i];
            if (!c || !c.gameObject.activeInHierarchy) continue;
            // crawlers are anchored to their parent's top-left corner: x in [0, w], y in [-h, 0]
            var size = ((RectTransform)c.parent).rect.size;
            var r = new Rect(0f, -size.y, size.x, size.y);
            // wander: turn by smooth noise, scuttle in bursts like a real bug
            float turn = (Mathf.PerlinNoise(seeds[i], t * 0.35f) - 0.5f) * 220f;
            c.Rotate(0f, 0f, turn * dt);
            float burst = Mathf.Clamp01(Mathf.PerlinNoise(t * 0.8f, seeds[i]) * 1.8f - 0.4f);
            c.anchoredPosition += (Vector2)c.up * crawlSpeed * burst * dt;
            // wrap around the screen edges
            Vector2 p = c.anchoredPosition;
            float m = 120f;
            if (p.x < r.xMin - m) p.x = r.xMax + m; else if (p.x > r.xMax + m) p.x = r.xMin - m;
            if (p.y < r.yMin - m) p.y = r.yMax + m; else if (p.y > r.yMax + m) p.y = r.yMin - m;
            c.anchoredPosition = p;
        }

        if (giant)
        {
            giant.localScale = giantScale * (1f + Mathf.Sin(t * 1.3f) * 0.025f);
            giant.localEulerAngles = new Vector3(0f, 0f, giantRot + Mathf.Sin(t * 0.5f) * 2.5f);
        }

        if (emergencyGlow)
        {
            float flicker = Mathf.PerlinNoise(t * 3f, 0.5f) > 0.82f ? 0.35f : 1f; // occasional brown-out
            var col = emergencyGlow.color;
            col.a = glowAlpha * (0.75f + 0.25f * Mathf.Sin(t * 2.2f)) * flicker;
            emergencyGlow.color = col;
        }

        if (logo) logo.anchoredPosition = logoBase + new Vector2(0f, Mathf.Sin(t * 1.6f) * 6f);
    }
}
