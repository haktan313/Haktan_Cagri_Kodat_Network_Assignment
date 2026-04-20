using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// FPS player movement and mouse look. Uses server authority with client-side prediction.
/// Requires a CharacterController on the same GameObject.
/// </summary>
public class PlayerController : NetworkBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 8f;
    [SerializeField] private float jumpForce = 7f;
    [SerializeField] private float gravity = -20f;

    [Header("Mouse Look")]
    [SerializeField] private float mouseSensitivity = 2f;

    private CharacterController controller;
    private Transform cameraTransform;
    private float verticalVelocity;
    private float cameraPitch;
    private bool inputEnabled = true;

    public override void OnNetworkSpawn()
    {
        controller = GetComponent<CharacterController>();

        // Disable CharacterController briefly so NetworkTransform can set the correct spawn position
        // without the controller fighting it
        controller.enabled = false;
        Invoke(nameof(EnableController), 0.2f);

        if (!IsOwner)
        {
            enabled = false;
            return;
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        // Create camera for local player
        var camObj = new GameObject("PlayerCamera");
        camObj.transform.SetParent(transform);
        camObj.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        camObj.transform.localRotation = Quaternion.identity;
        var cam = camObj.AddComponent<Camera>();
        camObj.AddComponent<AudioListener>();
        cam.nearClipPlane = 0.1f;
        cam.fieldOfView = 75f;
        cameraTransform = camObj.transform;

        // Disable any other cameras/audio listeners in the scene
        foreach (var existingCam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
        {
            if (existingCam != cam) existingCam.gameObject.SetActive(false);
        }
        foreach (var existingListener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
        {
            if (existingListener.gameObject != camObj) existingListener.enabled = false;
        }
    }

    private void EnableController()
    {
        if (controller != null) controller.enabled = true;
    }

    public void SetInputEnabled(bool enabled)
    {
        inputEnabled = enabled;
    }

    private void Update()
    {
        if (!IsOwner || cameraTransform == null || !controller.enabled || !inputEnabled) return;

        HandleMouseLook();
        HandleMovement();
    }

    private void HandleMouseLook()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 mouseDelta = mouse.delta.ReadValue();
        float mouseX = mouseDelta.x * mouseSensitivity * 0.1f;
        float mouseY = mouseDelta.y * mouseSensitivity * 0.1f;

        cameraPitch -= mouseY;
        cameraPitch = Mathf.Clamp(cameraPitch, -89f, 89f);

        cameraTransform.localRotation = Quaternion.Euler(cameraPitch, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }

    private void HandleMovement()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null) return;

        float h = 0f;
        float v = 0f;

        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) h += 1f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) h -= 1f;
        if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) v += 1f;
        if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) v -= 1f;

        Vector3 move = transform.right * h + transform.forward * v;
        move = Vector3.ClampMagnitude(move, 1f) * moveSpeed;

        if (controller.isGrounded)
        {
            verticalVelocity = -1f;
            if (keyboard.spaceKey.wasPressedThisFrame)
                verticalVelocity = jumpForce;
        }
        else
        {
            verticalVelocity += gravity * Time.deltaTime;
        }

        move.y = verticalVelocity;
        controller.Move(move * Time.deltaTime);
    }
}
