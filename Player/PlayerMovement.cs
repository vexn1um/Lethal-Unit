
using UnityEngine;
using UnityEngine.UI;

public class PlayerMovement : MonoBehaviour
{
    [Header("Настройки движения")]
    public float walkSpeed = 5f;
    public float sprintSpeed = 9f;
    public float mouseSensitivity = 2f;
    public float gravity = -25f;
    public float jumpHeight = 1.5f;

    [Header("Ссылки")]
    public Transform playerCamera;

    [Header("Настройки приседания")]
    public float crouchCameraDown = 1f;
    public float crouchHeight = 1f;
    public float crouchSpeed = 2.5f;
    public float crouchTransitionSpeed = 10f;

    [Header("Настройки слайда")]
    public float slideSpeed = 18f;
    public float slideDrag = 4f;
    public float slideDuration = 0.6f;
    public float slideCameraDown = 0.4f;
    public float sprintSlideBonus = 1.3f;
    public float slideCooldown = 2f;

    [Header("Управление во время слайда")]
    public float slideSteerSpeed = 12f;

    [Header("UI / Инвентарь")]
    public GameObject crosshair;
    public float crosshairScale = 0.16f;

    private CharacterController controller;
    private InventorySystem inventory;
    private float xRotation = 0f;
    private Vector3 velocity;

    private float originalCameraHeight;
    private float currentCameraHeight;

    private float originalControllerHeight;
    private Vector3 originalControllerCenter;

    private bool isCrouching = false;
    public bool isSliding = false;

    private bool isCursorUnlocked = false;

    private float slideTimer = 0f;
    private float currentSlideSpeed = 0f;
    private Vector3 slideDirection;
    private float cooldownTimer = 0f;

    private RectTransform crosshairRect;
    private Vector3 originalCrosshairScale;

    private float currentSpeedMultiplier = 1f;
    private float boostTimer = 0f;

    private PlayerAudio playerAudio;
    private bool wasGrounded = true;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        playerAudio = GetComponent<PlayerAudio>();

        inventory = GetComponent<InventorySystem>();

        if (inventory == null)
        {
            GameObject player =
                GameObject.FindGameObjectWithTag("Player");

            if (player != null)
                inventory = player.GetComponent<InventorySystem>();
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        if (playerCamera != null)
        {
            originalCameraHeight = playerCamera.localPosition.y;
            currentCameraHeight = originalCameraHeight;
        }

        if (controller != null)
        {
            originalControllerHeight = controller.height;
            originalControllerCenter = controller.center;
        }

        if (crosshair != null)
        {
            crosshair.SetActive(true);
            crosshairRect = crosshair.GetComponent<RectTransform>();

            if (crosshairRect != null)
            {
                if (crosshairScale <= 0f)
                    crosshairScale = 0.1f;

                originalCrosshairScale = crosshairRect.localScale;

                crosshairRect.localScale = new Vector3(
                    originalCrosshairScale.x * crosshairScale,
                    originalCrosshairScale.y * crosshairScale,
                    originalCrosshairScale.z * crosshairScale
                );
            }
        }
    }

    public void ApplySpeedBoost(float multiplier, float duration)
    {
        currentSpeedMultiplier = multiplier;
        boostTimer = duration;
    }

    void Update()
    {
        if (controller == null)
            return;

        if (boostTimer > 0)
        {
            boostTimer -= Time.deltaTime;

            if (boostTimer <= 0)
                currentSpeedMultiplier = 1f;
        }

        if (controller.isGrounded && velocity.y < 0)
            velocity.y = -2f;

        if (!wasGrounded && controller.isGrounded)
        {
            if (playerAudio != null)
                playerAudio.PlayLandSound();
        }

        wasGrounded = controller.isGrounded;

        // ПКМ считается прицеливанием только при наличии оружия в руках.

        bool aimBlocked =
            Input.GetMouseButton(1) &&
            inventory != null &&
            inventory.IsFirearmInHand;

        // ПЕРЕКЛЮЧАТЕЛЬ ПРИСЕДА

        if (Input.GetKeyDown(KeyCode.C) && !isSliding)
        {
            isCrouching = !isCrouching;
        }

        // ПРЫЖОК

        if (Input.GetButton("Jump") &&
            controller.isGrounded &&
            !isCrouching &&
            !isSliding &&
            !aimBlocked)
        {
            velocity.y =
                Mathf.Sqrt(jumpHeight * -2f * gravity);
        }

        if (Input.GetKeyDown(KeyCode.H))
        {
            isCursorUnlocked = !isCursorUnlocked;

            Cursor.lockState = isCursorUnlocked
                ? CursorLockMode.None
                : CursorLockMode.Locked;

            Cursor.visible = isCursorUnlocked;
        }

        if (cooldownTimer > 0)
            cooldownTimer -= Time.deltaTime;

        // ПЛАВНОЕ ИЗМЕНЕНИЕ ВЫСОТЫ КАМЕРЫ

        if (playerCamera != null && !isSliding)
        {
            float targetY = isCrouching
                ? originalCameraHeight - crouchCameraDown
                : originalCameraHeight;

            currentCameraHeight = Mathf.Lerp(
                currentCameraHeight,
                targetY,
                Time.deltaTime * crouchTransitionSpeed
            );

            playerCamera.localPosition = new Vector3(
                playerCamera.localPosition.x,
                currentCameraHeight,
                playerCamera.localPosition.z
            );
        }

        // ИЗМЕНЕНИЕ РАЗМЕРА КОНТРОЛЛЕРА

        if (!isSliding)
        {
            float targetHeight = isCrouching
                ? crouchHeight
                : originalControllerHeight;

            controller.height = Mathf.Lerp(
                controller.height,
                targetHeight,
                Time.deltaTime * crouchTransitionSpeed
            );

            Vector3 targetCenter = isCrouching
                ? new Vector3(
                    originalControllerCenter.x,
                    crouchHeight / 2f,
                    originalControllerCenter.z
                )
                : originalControllerCenter;

            controller.center = Vector3.Lerp(
                controller.center,
                targetCenter,
                Time.deltaTime * crouchTransitionSpeed
            );
        }

        // ПОВОРОТ КАМЕРЫ

        if (!isCursorUnlocked)
        {
            float mouseX =
                Input.GetAxis("Mouse X") *
                mouseSensitivity *
                Time.deltaTime;

            float mouseY =
                Input.GetAxis("Mouse Y") *
                mouseSensitivity *
                Time.deltaTime;

            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -90f, 90f);

            if (playerCamera != null)
                playerCamera.localRotation =
                    Quaternion.Euler(xRotation, 0f, 0f);

            transform.Rotate(Vector3.up * mouseX);

            if (crosshairRect != null)
            {
                crosshairRect.position = new Vector3(
                    Screen.width / 2f,
                    Screen.height / 2f,
                    0f
                );
            }

            if (isSliding)
            {
                Vector3 targetDir = transform.forward;
                targetDir.y = 0;
                targetDir.Normalize();

                slideDirection = Vector3.Slerp(
                    slideDirection,
                    targetDir,
                    Time.deltaTime * slideSteerSpeed
                ).normalized;
            }
        }
        else
        {
            if (crosshairRect != null)
                crosshairRect.position = Input.mousePosition;
        }

        // СЛАЙД

        if (Input.GetKeyDown(KeyCode.Q) &&
            controller.isGrounded &&
            !isSliding &&
            cooldownTimer <= 0f &&
            !isCursorUnlocked &&
            !aimBlocked)
        {
            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            if (z < -0.1f)
                StartSlide(transform.forward);
            else if (Mathf.Abs(x) > 0.1f &&
                     Mathf.Abs(z) < 0.1f)
                StartSlide(transform.right * x);
            else
                StartSlide(transform.forward);
        }

        if (isSliding)
        {
            slideTimer -= Time.deltaTime;

            currentSlideSpeed = Mathf.MoveTowards(
                currentSlideSpeed,
                0f,
                slideDrag * Time.deltaTime
            );

            controller.Move(
                slideDirection *
                currentSlideSpeed *
                Time.deltaTime
            );

            if (playerCamera != null)
            {
                float targetCamY =
                    originalCameraHeight - slideCameraDown;

                currentCameraHeight = Mathf.Lerp(
                    currentCameraHeight,
                    targetCamY,
                    Time.deltaTime * 10f
                );

                playerCamera.localPosition = new Vector3(
                    playerCamera.localPosition.x,
                    currentCameraHeight,
                    playerCamera.localPosition.z
                );
            }

            if (slideTimer <= 0 ||
                currentSlideSpeed <= walkSpeed)
            {
                EndSlide();
            }
        }

        // ДВИЖЕНИЕ И СПРИНТ

        if (!isSliding && !isCursorUnlocked)
        {
            float x = Input.GetAxis("Horizontal");
            float z = Input.GetAxis("Vertical");

            Vector3 move =
                transform.right * x +
                transform.forward * z;

            float currentSpeed = walkSpeed;

            if (isCrouching)
            {
                currentSpeed = crouchSpeed;
            }
            else if (Input.GetKey(KeyCode.LeftShift) &&
                     !aimBlocked &&
                     (inventory == null || inventory.CanSprint))
            {
                currentSpeed = sprintSpeed;
            }

            currentSpeed *= currentSpeedMultiplier;

            controller.Move(
                move * currentSpeed * Time.deltaTime
            );
        }

        velocity.y += gravity * Time.deltaTime;

        controller.Move(velocity * Time.deltaTime);
    }

    void StartSlide(Vector3 inputDirection)
    {
        isSliding = true;
        slideTimer = slideDuration;
        slideDirection = inputDirection.normalized;

        if (playerAudio != null)
            playerAudio.PlaySlideSound();

        if (Input.GetKey(KeyCode.LeftShift))
        {
            currentSlideSpeed =
                slideSpeed *
                sprintSlideBonus *
                currentSpeedMultiplier;
        }
        else
        {
            currentSlideSpeed =
                slideSpeed *
                currentSpeedMultiplier;
        }

        controller.height = crouchHeight;

        controller.center = new Vector3(
            originalControllerCenter.x,
            crouchHeight / 2f,
            originalControllerCenter.z
        );

        cooldownTimer = slideCooldown;
    }

    void EndSlide()
    {
        isSliding = false;

        controller.height = originalControllerHeight;
        controller.center = originalControllerCenter;
    }
}
