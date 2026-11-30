using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

// Handles 3D firing-line movement, mouse-look aiming, and 3D raycast shooting.
[RequireComponent(typeof(CharacterController))]
public class ShooterController : MonoBehaviour
{
    private const float DEFAULT_MOVE_SPEED = 6f;
    private const float DEFAULT_LOOK_SENSITIVITY = 0.15f;
    private const float DEFAULT_MAX_RANGE = 150f;
    private const float DEFAULT_FLASH_DURATION = 0.08f;
    private const float MIN_PITCH = -45f;
    private const float MAX_PITCH = 45f;
    private const float GRAVITY = -9.81f;

    [Header("3D Movement & Look")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float moveSpeed = DEFAULT_MOVE_SPEED;
    [SerializeField] private float lookSensitivity = DEFAULT_LOOK_SENSITIVITY;

    [Header("Firing Booth Bounds")]
    [SerializeField] private float minX = -7f;
    [SerializeField] private float maxX = 7f;
    [SerializeField] private float minZ = -2f;
    [SerializeField] private float maxZ = 1.2f;

    [Header("3D Shooting & Muzzle Flash")]
    [SerializeField] private float maxShootDistance = DEFAULT_MAX_RANGE;
    [SerializeField] private LayerMask shootableLayers = ~0;
    [SerializeField] private GameObject muzzleFlashObject;
    [SerializeField] private float flashDuration = DEFAULT_FLASH_DURATION;

    private CharacterController characterController;
    private Coroutine flashCoroutine;
    private float cameraPitch = 0f;
    private float verticalVelocity = 0f;

    private void Awake()
    {
        characterController = GetComponent<CharacterController>();
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
        if (muzzleFlashObject != null)
        {
            muzzleFlashObject.SetActive(false);
        }
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        HandleUnlockCursor();
        HandleLook();
        HandleMovement();
        HandleShooting();
    }

    private void HandleUnlockCursor()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    private void HandleLook()
    {
        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue() * lookSensitivity;

        // Yaw rotates the Player left/right; Pitch tilts the Camera up/down.
        transform.Rotate(Vector3.up * mouseDelta.x);
        cameraPitch = Mathf.Clamp(cameraPitch - mouseDelta.y, MIN_PITCH, MAX_PITCH);

        if (playerCamera != null)
        {
            playerCamera.transform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        }
    }

    private void HandleMovement()
    {
        if (Keyboard.current == null) return;

        float inputX = 0f;
        float inputZ = 0f;

        if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) inputX -= 1f;
        if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) inputX += 1f;
        if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) inputZ += 1f;
        if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) inputZ -= 1f;

        Vector3 move = (transform.right * inputX + transform.forward * inputZ).normalized * moveSpeed;

        if (characterController.isGrounded && verticalVelocity < 0f)
        {
            verticalVelocity = -2f;
        }
        verticalVelocity += GRAVITY * Time.deltaTime;
        move.y = verticalVelocity;

        characterController.Move(move * Time.deltaTime);

        // Keep player inside the firing booth area behind the ShootingBench.
        Vector3 clampedPos = transform.position;
        clampedPos.x = Mathf.Clamp(clampedPos.x, minX, maxX);
        clampedPos.z = Mathf.Clamp(clampedPos.z, minZ, maxZ);
        transform.position = clampedPos;
    }

    private void HandleShooting()
    {
        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame) return;

        if (Cursor.lockState != CursorLockMode.Locked)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            return;
        }

        TriggerMuzzleFlash();
        FireRaycast();
    }

    private void FireRaycast()
    {
        if (playerCamera == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (Physics.Raycast(ray, out RaycastHit hitInfo, maxShootDistance, shootableLayers))
        {
            // Look on hit object or its parent so multi-part 3D target prefabs register cleanly.
            Target hitTarget = hitInfo.collider.GetComponentInParent<Target>();
            if (hitTarget != null)
            {
                hitTarget.OnShot();
            }
        }
    }

    public void TriggerMuzzleFlash()
    {
        if (muzzleFlashObject == null) return;

        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }
        flashCoroutine = StartCoroutine(MuzzleFlashRoutine());
    }

    private IEnumerator MuzzleFlashRoutine()
    {
        muzzleFlashObject.SetActive(true);
        yield return new WaitForSeconds(flashDuration);
        muzzleFlashObject.SetActive(false);
        flashCoroutine = null;
    }
}