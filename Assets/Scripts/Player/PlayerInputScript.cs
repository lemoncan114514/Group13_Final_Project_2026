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

        if (cameraTransform != null)
        {
            cameraTransform.localRotation =
                Quaternion.Euler(pitch, cameraLocalYaw, cameraLocalRoll);
        }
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
