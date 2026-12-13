using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerUnderwaterSwimming : MonoBehaviour
{
    [Header("Water Surface Reference")]
    [Tooltip("Drag your Water plane here (same as PlayerVitalsScript), or leave empty to use Water Surface Y.")]
    public Transform waterSurface;
    public float waterSurfaceY = 10f;
    [Tooltip("How far below waterSurface your camera must dip to start swimming.")]
    public float enterSubmergeOffset = 0.1f;
    [Tooltip("How high above waterSurface your eyes sit while treading water at the surface (must be > 0 to breathe).")]
    public float surfaceHeadHeight = 0.25f;
    [Tooltip("Camera height above waterSurface while grounded required to exit swimming onto dry land.")]
    public float landExitHeadOffset = 0.55f;

    [Header("Camera & Look")]
    [Tooltip("Leave empty to auto-find Main Camera.")]
    public Camera playerCamera;
    [Tooltip("Leave empty to auto-find PlayerCameraRoot / CinemachineCameraTarget.")]
    public Transform cameraRoot;
    public float lookSensitivity = 1.0f;
    public float minPitch = -88f;
    public float maxPitch = 88f;

    [Header("Swimming Speed & Feel")]
    public float swimSpeed = 5.5f;
    public float sprintSwimSpeed = 8.5f;
    public float verticalSwimSpeed = 4.5f;
    [Tooltip("How quickly you reach target swim speed.")]
    public float waterAcceleration = 6f;
    [Tooltip("How smoothly you coast to a stop when releasing keys.")]
    public float waterDrag = 3.5f;
    [Tooltip("Gentle passive rise (+) or sink (-) when idle underwater. 0 = neutral buoyancy.")]
    public float neutralBuoyancy = 0.1f;

    [Header("Surface Hop & Stamina")]
    [Tooltip("Upward boost when pressing Space at the surface to climb onto docks or ledges.")]
    public float surfaceJumpForce = 6.5f;
    [Tooltip("Consume stamina from PlayerVitalsScript while holding Left Shift underwater.")]
    public bool useStaminaWhenSprinting = true;

    public bool IsSwimming { get; private set; }

    private CharacterController controller;
    private MonoBehaviour firstPersonController;
    private PlayerVitalsScript vitals;
    private FieldInfo fpcPitchField;

    private Vector3 currentVelocity;
    private float cameraPitch;
    private float surfaceHopTimer;

    private void Awake()
    {
        CacheReferences();
    }

    private void OnEnable()
    {
        CacheReferences();
        currentVelocity = Vector3.zero;
        surfaceHopTimer = 0f;
        SyncPitchFromCamera();
    }

    private void OnDisable()
    {
        if (IsSwimming)
        {
            ExitWater();
        }
    }

    private void CacheReferences()
    {
        if (controller == null)
            controller = GetComponent<CharacterController>();

        if (vitals == null)
            vitals = GetComponent<PlayerVitalsScript>();

        if (firstPersonController == null)
        {
            firstPersonController = GetComponent("FirstPersonController") as MonoBehaviour;
            if (firstPersonController != null)
            {
                fpcPitchField = firstPersonController.GetType().GetField(
                    "_cinemachineTargetPitch",
                    BindingFlags.Instance | BindingFlags.NonPublic
                );
            }
        }

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (cameraRoot == null)
        {
            Transform root = transform.Find("PlayerCameraRoot");
            if (root == null) root = transform.Find("CinemachineCameraTarget");
            if (root == null && playerCamera != null) root = playerCamera.transform.parent;
            cameraRoot = root;
        }
    }

    private void Update()
    {
        if (surfaceHopTimer > 0f)
            surfaceHopTimer -= Time.deltaTime;

        float surfaceY = waterSurface != null ? waterSurface.position.y : waterSurfaceY;
        float cameraY = playerCamera != null ? playerCamera.transform.position.y : transform.position.y + 1.4f;

        if (!IsSwimming)
        {
            // Enter swim mode once head goes below the water surface
            if (cameraY < surfaceY - enterSubmergeOffset)
            {
                EnterWater();
            }
        }
        else
        {
            // Exit swim mode onto land once grounded in shallow water or on shore
            bool walkedOntoShore = controller.isGrounded && cameraY >= (surfaceY + landExitHeadOffset);
            if (walkedOntoShore)
            {
                ExitWater();
                return;
            }

            HandleSwimMovement(surfaceY, cameraY);
        }
    }

    private void LateUpdate()
    {
        if (!IsSwimming) return;
        HandleSwimLook();
    }

    private void EnterWater()
    {
        IsSwimming = true;
        currentVelocity = controller != null ? controller.velocity * 0.5f : Vector3.zero;

        if (firstPersonController != null)
            firstPersonController.enabled = false;

        SyncPitchFromCamera();
    }

    private void ExitWater()
    {
        IsSwimming = false;
        currentVelocity = Vector3.zero;
        surfaceHopTimer = 0f;

        if (firstPersonController != null)
        {
            if (fpcPitchField != null)
                fpcPitchField.SetValue(firstPersonController, cameraPitch);

            firstPersonController.enabled = true;
        }
    }

    private void SyncPitchFromCamera()
    {
        if (cameraRoot != null)
        {
            float rawPitch = cameraRoot.localEulerAngles.x;
            cameraPitch = rawPitch > 180f ? rawPitch - 360f : rawPitch;
        }
    }

    private void HandleSwimMovement(float surfaceY, float cameraY)
    {
        if (Keyboard.current == null) return;

        float forwardInput = 0f;
        if (Keyboard.current.wKey.isPressed) forwardInput += 1f;
        if (Keyboard.current.sKey.isPressed) forwardInput -= 1f;

        float strafeInput = 0f;
        if (Keyboard.current.dKey.isPressed) strafeInput += 1f;
        if (Keyboard.current.aKey.isPressed) strafeInput -= 1f;

        float verticalInput = 0f;
        if (Keyboard.current.spaceKey.isPressed) verticalInput += 1f;
        if (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed) verticalInput -= 1f;

        bool wantsSprint = Keyboard.current.leftShiftKey.isPressed
            && (forwardInput != 0f || strafeInput != 0f || verticalInput != 0f);
        bool canSwimSprint = wantsSprint;

        if (wantsSprint && useStaminaWhenSprinting && vitals != null)
        {
            if (vitals.canSprint && vitals.currentStamina > 0f)
            {
                vitals.currentStamina = Mathf.Max(0f, vitals.currentStamina - vitals.staminaDrainRate * Time.deltaTime);
                if (vitals.currentStamina <= 0f)
                    vitals.canSprint = false;
            }
            else
            {
                canSwimSprint = false;
            }
        }

        float activeSpeed = canSwimSprint ? sprintSwimSpeed : swimSpeed;

        Transform aimTransform = playerCamera != null ? playerCamera.transform : transform;
        Vector3 wishDir = (aimTransform.forward * forwardInput) + (aimTransform.right * strafeInput);
        if (wishDir.sqrMagnitude > 1f)
            wishDir.Normalize();

        Vector3 targetVelocity = wishDir * activeSpeed;
        targetVelocity.y += verticalInput * verticalSwimSpeed;

        // Subtle buoyancy only when submerged and idle
        bool isAtSurface = cameraY >= surfaceY;
        if (!isAtSurface && Mathf.Approximately(forwardInput, 0f) && Mathf.Approximately(verticalInput, 0f))
            targetVelocity.y += neutralBuoyancy;

        float accelRate = targetVelocity.sqrMagnitude > 0.01f ? waterAcceleration : waterDrag;
        currentVelocity = Vector3.Lerp(currentVelocity, targetVelocity, accelRate * Time.deltaTime);

        // Allow Space tap at the surface to hop onto docks/ledges
        if (isAtSurface && Keyboard.current.spaceKey.wasPressedThisFrame && surfaceHopTimer <= 0f)
        {
            surfaceHopTimer = 0.35f;
            currentVelocity.y = surfaceJumpForce;
        }

        // Apply gravity back down if a surface hop launched above treading height
        float maxTreadCameraY = surfaceY + surfaceHeadHeight;
        if (surfaceHopTimer > 0f)
        {
            currentVelocity.y -= 15f * Time.deltaTime;
        }
        else if (cameraY >= maxTreadCameraY && currentVelocity.y > 0f)
        {
            // Hold head cleanly above waterSurface so PlayerVitalsScript refills oxygen
            currentVelocity.y = 0f;
        }

        controller.Move(currentVelocity * Time.deltaTime);
    }

    private void HandleSwimLook()
    {
        if (Mouse.current == null || Cursor.lockState != CursorLockMode.Locked) return;

        Vector2 mouseDelta = Mouse.current.delta.ReadValue();
        float yawDelta = mouseDelta.x * lookSensitivity * 0.05f;
        float pitchDelta = mouseDelta.y * lookSensitivity * 0.05f;

        transform.Rotate(Vector3.up * yawDelta);

        cameraPitch = Mathf.Clamp(cameraPitch - pitchDelta, minPitch, maxPitch);
        if (cameraRoot != null)
            cameraRoot.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
    }
}