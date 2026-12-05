using UnityEngine;

[DisallowMultipleComponent]
public class LevelClearDoor : MonoBehaviour
{
    [Header("Enemy Detection")]
    [Min(0.01f)] public float checkInterval = 0.2f;

    public int RemainingEnemies { get; private set; }
    public bool IsOpen { get; private set; }

    private float nextCheckTime;

    private void Start()
    {
        CheckEnemies();
    }

    private void Update()
    {
        if (IsOpen || Time.time < nextCheckTime) return;

        CheckEnemies();
    }

    private void CheckEnemies()
    {
        nextCheckTime = Time.time +
            Mathf.Max(0.01f, checkInterval);

        RemainingEnemies =
            GameObject.FindGameObjectsWithTag("Enemies").Length;

        if (RemainingEnemies == 0)
            OpenDoor();
    }

    private void OpenDoor()
    {
        IsOpen = true;

        foreach (Renderer doorRenderer in GetComponents<Renderer>())
            doorRenderer.enabled = false;

        foreach (Collider doorCollider in GetComponents<Collider>())
            doorCollider.enabled = false;
    }
}