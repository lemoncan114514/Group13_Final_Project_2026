using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerInputScript : MonoBehaviour
{
    [Header("Movement")]
    public float rotateSpeed = 3f;
    public float moveSpeed = 7.0f;
    public float jumpSpeed = 2.0f;

    [Header("Mouse Look")]
    [SerializeField] private Transform cameraTransform;
    [SerializeField, Min(0f)] private float mouseSensitivity = 0.1f;
    [SerializeField, Range(0f, 89f)] private float pitchLimit = 80f;

    [Header("Gun Recoil - Spring Feel")]
    [Tooltip("How quickly the camera kicks up and settles, in cycles per second.")]
    [SerializeField, Min(0.1f)] private float recoilFrequency = 3.5f;
    [Tooltip("0 = very bouncy, closer to 1 = more controlled.")]
    [SerializeField, Range(0.1f, 0.95f)] private float recoilDamping = 0.72f;

    [Header("Walking Camera Bob")]
    [Tooltip("Enable subtle camera sway while walking on the ground.")]
    [SerializeField] private bool enableHeadBob = true;
    [Tooltip("Side-to-side sway cycles per second at full movement speed.")]
    [SerializeField, Min(0.1f)] private float bobFrequency = 1.75f;
    [Tooltip("Maximum upward/downward camera movement, in Unity units (meters).")]
    [SerializeField, Min(0f)] private float bobVerticalAmplitude = 0.045f;
    [Tooltip("Maximum side-to-side camera movement, in Unity units (meters).")]
    [SerializeField, Min(0f)] private float bobHorizontalAmplitude = 0.03f;
    [Tooltip("Maximum camera roll in degrees, alternating left/right while walking.")]
    [SerializeField, Range(0f, 5f)] private float bobRollAngle = 0.6f;
    [Tooltip("How smoothly bob starts and returns to rest when stopping or jumping.")]
    [SerializeField, Min(0.1f)] private float bobSmoothness = 10f;
    [Tooltip("Minimum horizontal speed required to activate bob.")]
    [SerializeField, Min(0f)] private float bobMinSpeed = 0.2f;

    [Header("Player")]
    [SerializeField] private PlayerHealth playerHealth;
    public float currentSpeed;

    private float moveState = 0f;
    private float strafeState = 0f;
    private float rotateState = 0f;
    private bool movementUsesVector2;
    private Vector2 lookDelta;
    private bool receivedLookEvent;
    private float yaw;
    private float pitch;
    private float cameraLocalYaw;
    private float cameraLocalRoll;
    private Vector3 cameraRestLocalPosition;
    private float bobPhase;
    private float bobBlend;
    private float bobRoll;
    private Vector3 bobOffset;
    // Each shot permanently raises the base aim by 25% of its recoil angle.
    // The remaining 75% is a damped spring kick. Players must pull the mouse
    // down to compensate for the lasting upward aim change.
    private const float SettledRecoilFraction = 0.25f;

    // Positive recoilPitch means the camera looks upward.
    // Only the spring portion recovers automatically.
    private float recoilPitch;
    private float recoilVelocity;

    private Rigidbody rb;
    private Transform tr;
    private bool isGrounded;
    private bool isWalled;
    private bool jumpQueued;
    private bool cursorCaptured;

    private readonly HashSet<Collider> groundContacts = new HashSet<Collider>();
    private readonly HashSet<Collider> wallContacts = new HashSet<Collider>();

    private bool IsDead => playerHealth != null &&
                           playerHealth.CurrentHealth <= 0f;

    private void Awake()
    {
        tr = transform;
        rb = GetComponent<Rigidbody>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (cameraTransform == null)
        {
            Camera childCamera = GetComponentInChildren<Camera>();
            if (childCamera != null)
                cameraTransform = childCamera.transform;
        }

        yaw = rb.rotation.eulerAngles.y;

        if (cameraTransform != null)
        {
            // Keep the camera's original local position as the resting point.
            // The bob is purely visual; the Rigidbody is never displaced.
            cameraRestLocalPosition = cameraTransform.localPosition;
            Vector3 angles = cameraTransform.localEulerAngles;
            pitch = Mathf.Clamp(Mathf.DeltaAngle(0f, angles.x),
                                -pitchLimit, pitchLimit);
            cameraLocalYaw = angles.y;
            cameraLocalRoll = angles.z;
        }
        else
        {
            Debug.LogWarning("PlayerInputScript: Assign a child camera or pitch pivot.", this);
        }

        if (playerHealth == null)
            Debug.LogWarning("PlayerInputScript: PlayerHealth is missing.", this);
    }

    private void Start()
    {
        if (!IsDead)
            CaptureCursor();
        else
            StopControls();
    }

    private void Update()
    {
        currentSpeed = rb.linearVelocity.magnitude;

        if (IsDead)
        {
            StopControls();
            return;
        }

        if (!cursorCaptured)
            CaptureCursor();

        // An optional Look action can supply the mouse delta.
        // If no event arrived, read the mouse directly via the Input System.
        Vector2 delta = receivedLookEvent ? lookDelta :
            (Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero);

        lookDelta = Vector2.zero;
        receivedLookEvent = false;

        if (Cursor.lockState != CursorLockMode.Locked)
            return;

        float sensitivity = rotateSpeed * mouseSensitivity;

        // Mouse X rotates the player. Mouse Y tilts only the camera.
        // Mouse delta is already a displacement, so do not multiply by deltaTime.
        yaw += delta.x * sensitivity;
        pitch = Mathf.Clamp(pitch - delta.y * sensitivity,
                            -pitchLimit, pitchLimit);

        UpdateRecoil(Time.deltaTime);
        UpdateHeadBob(Time.deltaTime);

        if (cameraTransform != null)
        {
            // The rotation keeps the existing mouse look and recoil behavior.
            // Walking contributes only a slight roll; bob translation is local.
            float finalPitch = Mathf.Clamp(pitch - recoilPitch,
                -pitchLimit, pitchLimit);
            cameraTransform.localRotation =
                Quaternion.Euler(finalPitch, cameraLocalYaw, cameraLocalRoll + bobRoll);
            cameraTransform.localPosition = cameraRestLocalPosition + bobOffset;
        }
    }

    private void UpdateHeadBob(float deltaTime)
    {
        // Read actual horizontal movement rather than input alone: pressing
        // forward into a wall must not make the camera bob as though walking.
        Vector3 velocity = rb.linearVelocity;
        float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
        float relativeSpeed = Mathf.Clamp01(horizontalSpeed / Mathf.Max(0.1f, moveSpeed));
        bool hasMovementInput = moveState * moveState + strafeState * strafeState > 0.01f;
        bool walking = enableHeadBob && isGrounded && hasMovementInput &&
                       horizontalSpeed > bobMinSpeed;

        // Fade naturally in/out so stopping, jumping or landing never snaps.
        float targetBlend = walking ? relativeSpeed : 0f;
        float smoothing = 1f - Mathf.Exp(-Mathf.Max(0.1f, bobSmoothness) * deltaTime);
        bobBlend = Mathf.Lerp(bobBlend, targetBlend, smoothing);

        if (walking)
        {
            // Horizontal sway is slower, vertical bounce occurs twice per
            // cycle (alternating footsteps). Motion scales with actual speed.
            bobPhase += 2f * Mathf.PI * bobFrequency *
                        Mathf.Max(0.1f, relativeSpeed) * deltaTime;
            if (bobPhase > 2f * Mathf.PI)
                bobPhase %= 2f * Mathf.PI;
        }
        else if (bobBlend < 0.0005f)
        {
            bobBlend = 0f;
            bobPhase = 0f;
        }

        float sway = Mathf.Sin(bobPhase);
        bobOffset = new Vector3(
            sway * bobHorizontalAmplitude,
            Mathf.Sin(2f * bobPhase) * bobVerticalAmplitude,
            0f) * bobBlend;
        bobRoll = -sway * bobRollAngle * bobBlend;
    }

    // Called only after a successful ranged shot.
    // E.g. 5 degrees: ~5 degrees at the first peak; 1.25 degrees remains.
    public void AddGunRecoil(float angleDegrees)
    {
        if (!isActiveAndEnabled || IsDead || cameraTransform == null ||
            angleDegrees <= 0f) return;

        // Make 25% part of the ACTUAL aiming pitch, not a temporary camera
        // offset. This persistent increase can only be corrected by mouse
        // movement (pulling down), and is naturally cumulative on auto fire.
        float permanentKick = angleDegrees * SettledRecoilFraction;
        pitch = Mathf.Clamp(pitch - permanentKick, -pitchLimit, pitchLimit);

        // Only the other 75% returns via the existing damped spring.
        float springKick = angleDegrees * (1f - SettledRecoilFraction);
        float omega = 2f * Mathf.PI * Mathf.Max(0.1f, recoilFrequency);
        float damping = Mathf.Clamp(recoilDamping, 0.1f, 0.95f);
        float underdamped = Mathf.Sqrt(1f - damping * damping);

        // Set initial velocity so an isolated shot has a peak spring offset
        // of ~75% of angleDegrees. Combined peak ~= 100% of angleDegrees.
        // Rapid shots continue adding spring velocity and permanent aim rise.
        float impulsePerDegree = omega * Mathf.Exp(
            damping * Mathf.Acos(damping) / underdamped);
        recoilVelocity += springKick * impulsePerDegree;
    }

    private void UpdateRecoil(float deltaTime)
    {
        if (Mathf.Abs(recoilPitch) < 0.0001f &&
            Mathf.Abs(recoilVelocity) < 0.001f)
        {
            recoilPitch = 0f;
            recoilVelocity = 0f;
            return;
        }

        // Exact solution of a damped spring (independent of frame rate).
        // x'' + 2*zeta*omega*x' + omega^2*x = 0
        float omega = 2f * Mathf.PI * Mathf.Max(0.1f, recoilFrequency);
        float damping = Mathf.Clamp(recoilDamping, 0.1f, 0.95f);
        float dampedOmega = omega * Mathf.Sqrt(1f - damping * damping);
        float decay = Mathf.Exp(-damping * omega * deltaTime);
        float cos = Mathf.Cos(dampedOmega * deltaTime);
        float sin = Mathf.Sin(dampedOmega * deltaTime);
        float b = (recoilVelocity + damping * omega * recoilPitch) /
                  dampedOmega;

        float nextPitch = decay * (recoilPitch * cos + b * sin);
        float nextVelocity = decay *
            (recoilVelocity * cos -
             (damping * omega * b + dampedOmega * recoilPitch) * sin);

        recoilPitch = nextPitch;
        recoilVelocity = nextVelocity;
    }

    private void FixedUpdate()
    {
        // Do not overwrite the Rigidbody velocity or rotation after death.
        if (IsDead) return;

        groundContacts.RemoveWhere(IsInvalidContact);
        wallContacts.RemoveWhere(IsInvalidContact);
        isGrounded = groundContacts.Count > 0;
        isWalled = wallContacts.Count > 0;

        // Retain optional legacy Float rotation input.
        if (Cursor.lockState == CursorLockMode.Locked)
            yaw += rotateSpeed * rotateState;

        Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
        rb.MoveRotation(rotation);

        Vector3 forwardDir = rotation * Vector3.forward;
        Vector3 rightDir = rotation * Vector3.right;

        Vector3 moveDirection =
            forwardDir * moveState + rightDir * strafeState;

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        Vector3 horizontalVelocity = moveDirection * moveSpeed;
        float verticalVelocity = rb.linearVelocity.y;

        if (jumpQueued)
        {
            jumpQueued = false;

            if (isGrounded && verticalVelocity <= 0.1f)
            {
                verticalVelocity = jumpSpeed;
                groundContacts.Clear();
                isGrounded = false;
            }
        }

        rb.linearVelocity = new Vector3(
            horizontalVelocity.x, verticalVelocity, horizontalVelocity.z);
    }

    private static bool IsInvalidContact(Collider contact)
    {
        return contact == null || !contact.enabled ||
               !contact.gameObject.activeInHierarchy;
    }

    private void OnCollisionEnter(Collision collision)
    {
        UpdateContacts(collision);
    }

    private void OnCollisionStay(Collision collision)
    {
        UpdateContacts(collision);
    }

    private void UpdateContacts(Collision collision)
    {
        bool ground = false;
        bool wall = false;

        foreach (ContactPoint contact in collision.contacts)
        {
            if (contact.normal.y > 0.7f)
                ground = true;

            if (contact.normal.y < 0.3f)
                wall = true;
        }

        if (ground) groundContacts.Add(collision.collider);
        else groundContacts.Remove(collision.collider);

        if (wall) wallContacts.Add(collision.collider);
        else wallContacts.Remove(collision.collider);

        isGrounded = groundContacts.Count > 0;
        isWalled = wallContacts.Count > 0;
    }

    private void OnCollisionExit(Collision collision)
    {
        groundContacts.Remove(collision.collider);
        wallContacts.Remove(collision.collider);
        isGrounded = groundContacts.Count > 0;
        isWalled = wallContacts.Count > 0;
    }

    // Input System: Button, e.g. Space, Invoke Unity Events.
    public void Jump(InputAction.CallbackContext context)
    {
        if (context.performed && isActiveAndEnabled && !IsDead)
            jumpQueued = true;
    }

    // Input System: Vector2 WASD, or legacy Float W/S.
    public void Movement(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            moveState = 0f;
            if (movementUsesVector2) strafeState = 0f;
            return;
        }

        if (!isActiveAndEnabled || IsDead) return;

        if (context.valueType == typeof(Vector2))
        {
            movementUsesVector2 = true;
            Vector2 value = context.ReadValue<Vector2>();
            strafeState = value.x;
            moveState = value.y;
        }
        else if (context.valueType == typeof(float))
        {
            movementUsesVector2 = false;
            moveState = context.ReadValue<float>();
        }
    }

    // Optional separate Float A/D action when Movement is Float W/S.
    public void Strafe(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            strafeState = 0f;
            return;
        }

        if (isActiveAndEnabled && !IsDead)
            strafeState = context.ReadValue<float>();
    }

    // Optional Look action: Vector2, <Mouse>/delta.
    // Float input is retained for legacy keyboard rotation.
    public void Rotation(InputAction.CallbackContext context)
    {
        if (context.canceled)
        {
            lookDelta = Vector2.zero;
            receivedLookEvent = false;
            rotateState = 0f;
            return;
        }

        if (!isActiveAndEnabled || IsDead) return;

        if (context.valueType == typeof(Vector2))
        {
            lookDelta = context.ReadValue<Vector2>();
            receivedLookEvent = true;
        }
        else if (context.valueType == typeof(float))
        {
            rotateState = context.ReadValue<float>();
        }
    }

    private void CaptureCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cursorCaptured = true;
    }

    private void StopControls()
    {
        moveState = 0f;
        strafeState = 0f;
        rotateState = 0f;
        lookDelta = Vector2.zero;
        receivedLookEvent = false;
        jumpQueued = false;
        recoilPitch = 0f;
        recoilVelocity = 0f;
        bobPhase = 0f;
        bobBlend = 0f;
        bobRoll = 0f;
        bobOffset = Vector3.zero;
        if (cameraTransform != null)
        {
            cameraTransform.localPosition = cameraRestLocalPosition;
            cameraTransform.localRotation =
                Quaternion.Euler(Mathf.Clamp(pitch, -pitchLimit, pitchLimit),
                                 cameraLocalYaw, cameraLocalRoll);
        }

        if (cursorCaptured)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            cursorCaptured = false;
        }
    }

    private void OnDisable()
    {
        StopControls();
        groundContacts.Clear();
        wallContacts.Clear();
        isGrounded = false;
        isWalled = false;
    }
}
