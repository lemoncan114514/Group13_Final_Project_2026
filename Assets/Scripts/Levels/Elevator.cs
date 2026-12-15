using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using FinalDemo.Enemies;

[DisallowMultipleComponent]
[RequireComponent(typeof(Collider))]
public class Elevator : MonoBehaviour
{
    public enum Mode
    {
        Arrival,
        Departure
    }

    public Mode mode = Mode.Departure;

    [Header("Doors")]
    public Transform leftDoor;
    public Transform rightDoor;
    [Min(0.01f)] public float doorOpenOffset = 1f;
    [Min(0.01f)] public float doorSpeed = 1.4f;

    [Header("Arrival")]
    [Min(0f)] public float arrivalOpenDelay = 0.8f;

    [Header("Departure")]
    public string nextScene = "Level2";
    public bool finishRun;
    public bool requireEnemiesCleared;
    [Tooltip("When not empty, only these must be destroyed or dead (for example the boss).")]
    public GameObject[] requiredTargets = new GameObject[0];
    public string enemyTag = "Enemies";
    public string playerTag = "Players";
    [Min(0f)] public float departDelay = 1.2f;
    [Min(0.05f)] public float enemyCheckInterval = 0.5f;

    [Header("Indicator")]
    public Renderer indicator;
    public Light indicatorLight;
    public Color lockedColor = new Color(1f, 0.15f, 0.12f);
    public Color readyColor = new Color(0.25f, 1f, 0.45f);

    [Header("Events")]
    public UnityEvent onDoorsOpening = new UnityEvent();
    public UnityEvent onDoorsClosing = new UnityEvent();
    public UnityEvent onDeparting = new UnityEvent();

    public bool IsUnlocked { get; private set; }
    public int RemainingEnemies { get; private set; }

    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    private Vector3 leftClosed;
    private Vector3 rightClosed;
    private float openAmount;
    private float targetOpen;
    private bool departing;
    private float nextCheckTime;
    private MaterialPropertyBlock block;

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void Awake()
    {
        if (leftDoor != null)
            leftClosed = leftDoor.localPosition;

        if (rightDoor != null)
            rightClosed = rightDoor.localPosition;

        openAmount = 0f;
        targetOpen = 0f;
        ApplyDoors();
    }

    private void Start()
    {
        if (mode == Mode.Arrival)
        {
            IsUnlocked = false;
            UpdateIndicator(true);
            StartCoroutine(ArriveRoutine());
            return;
        }

        IsUnlocked = !requireEnemiesCleared;

        if (IsUnlocked)
            Open();
        else
            CheckEnemies();

        UpdateIndicator(IsUnlocked);
    }

    private void Update()
    {
        if (mode == Mode.Departure && !IsUnlocked && !departing && Time.time >= nextCheckTime)
            CheckEnemies();

        if (!Mathf.Approximately(openAmount, targetOpen))
        {
            openAmount = Mathf.MoveTowards(openAmount, targetOpen, doorSpeed / doorOpenOffset * Time.deltaTime);
            ApplyDoors();
        }
    }

    private IEnumerator ArriveRoutine()
    {
        while (SceneFader.IsFading)
            yield return null;

        yield return new WaitForSeconds(arrivalOpenDelay);
        Open();
    }

    private void CheckEnemies()
    {
        nextCheckTime = Time.time + enemyCheckInterval;
        RemainingEnemies = requiredTargets != null && requiredTargets.Length > 0
            ? CountRequiredTargets()
            : GameObject.FindGameObjectsWithTag(enemyTag).Length;

        if (RemainingEnemies > 0)
            return;

        IsUnlocked = true;
        UpdateIndicator(true);
        Open();
    }

    private int CountRequiredTargets()
    {
        int alive = 0;

        foreach (GameObject target in requiredTargets)
        {
            if (target == null || !target.activeInHierarchy)
                continue;

            EnemyBase enemy = target.GetComponent<EnemyBase>();
            if (enemy != null && enemy.IsDead)
                continue;

            alive++;
        }

        return alive;
    }

    public void Open()
    {
        if (targetOpen >= 1f)
            return;

        targetOpen = 1f;
        onDoorsOpening.Invoke();
    }

    public void Close()
    {
        if (targetOpen <= 0f)
            return;

        targetOpen = 0f;
        onDoorsClosing.Invoke();
    }

    private void OnTriggerEnter(Collider other)
    {
        TryDepart(other);
    }

    private void OnTriggerStay(Collider other)
    {
        TryDepart(other);
    }

    private void TryDepart(Collider other)
    {
        if (mode != Mode.Departure || departing || !IsUnlocked || !IsPlayer(other))
            return;

        StartCoroutine(DepartRoutine());
    }

    private bool IsPlayer(Collider other)
    {
        if (other.CompareTag(playerTag))
            return true;

        Rigidbody body = other.attachedRigidbody;
        return body != null && body.CompareTag(playerTag);
    }

    private IEnumerator DepartRoutine()
    {
        departing = true;
        Close();

        yield return new WaitForSeconds(departDelay);

        onDeparting.Invoke();

        if (finishRun)
            MainMenu.FinishRun();

        SceneFader.Load(nextScene);
    }

    private void ApplyDoors()
    {
        float offset = doorOpenOffset * Mathf.SmoothStep(0f, 1f, openAmount);

        if (leftDoor != null)
            leftDoor.localPosition = leftClosed + Vector3.left * offset;

        if (rightDoor != null)
            rightDoor.localPosition = rightClosed + Vector3.right * offset;
    }

    private void UpdateIndicator(bool ready)
    {
        Color color = ready ? readyColor : lockedColor;

        if (indicator != null)
        {
            if (block == null)
                block = new MaterialPropertyBlock();

            indicator.GetPropertyBlock(block);
            block.SetColor(ColorId, color);
            block.SetColor(EmissionId, color * 1.5f);
            indicator.SetPropertyBlock(block);
        }

        if (indicatorLight != null)
            indicatorLight.color = color;
    }
}
