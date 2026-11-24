/***
Author: Xinyu Lin
Explain: New Unity Input System Define

***/

using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;


public class PlayerInputHandler : MonoBehaviour
{

    private InputAction MoveAction;
    private InputAction LookAction;
    private InputAction ShootAction;
    private InputAction AimAction;
    private InputAction InteractAction;
    private InputAction JumpAction;
    private InputAction SprintAction;
    private InputAction CrouchAction;

    private InputAction Press1Action;

    private InputAction Press2Action;

    private InputAction Press3Action;
    private InputAction CommandF;
    private InputAction CommandT;
    private InputAction CommandH;
    private InputAction CommandWheelAction;


   
    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float gravity = -20f;
    private CharacterController controller;
    private Vector3 velocity;

    public float sprintSpeed = 8f;

    public float jumpHeight = 1.5f;

    public float acceleration = 15f;
    private Vector3 horizontalVelocity;

    
    public float crouchSpeed = 2.5f;
    public float crouchHeight = 1.1f;
    public float crouchTransitionSpeed = 5f;

    private float standingHeight;
    private Vector3 standingCenter;
    private Vector3 standingCameraPosition;

    public float slideSpeed = 10f;
    public float slideDuration = 0.75f;

    private bool isSliding = false;
    private float slideTimer;
    private Vector3 slideDirection;

    private readonly Collider[] ceilingHits = new Collider[32];



    [Header("Camera Settings")]
    public Transform playerCamera;
    public float mouseSensitivity = 15f;
    private float xRotation = 0f;
    private float yRotation = 0f;
    public bool lookLocked = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;


        standingHeight = controller.height;
        standingCenter = controller.center;

        if (playerCamera != null)
            standingCameraPosition = playerCamera.localPosition;

        SprintAction = InputSystem.actions.FindAction("Sprint");
        if (SprintAction != null)
            SprintAction.Enable();

        CrouchAction = InputSystem.actions.FindAction("Crouch");
        if (CrouchAction != null)
            CrouchAction.Enable();



        MoveAction = InputSystem.actions.FindAction("Move");
        MoveAction.Enable();
        LookAction = InputSystem.actions.FindAction("Look");
        LookAction.Enable();
        ShootAction = InputSystem.actions.FindAction("Shoot");
        ShootAction.Enable();
        AimAction = InputSystem.actions.FindAction("Aim");
        AimAction.Enable();
        InteractAction = InputSystem.actions.FindAction("Interact");
        InteractAction.Enable();
        JumpAction = InputSystem.actions.FindAction("Jump");
        JumpAction.Enable();
        Press1Action = InputSystem.actions.FindAction("Press1");
        Press1Action.Enable();
        Press2Action = InputSystem.actions.FindAction("Press2");
        Press2Action.Enable();
        Press3Action = InputSystem.actions.FindAction("Press3");
        Press3Action.Enable();
        CommandF = InputSystem.actions.FindAction("CommandF");
        CommandF.Enable();
        CommandT = InputSystem.actions.FindAction("CommandT");
        CommandT.Enable();
        CommandH = InputSystem.actions.FindAction("CommandH");
        CommandH.Enable();
        CommandWheelAction = InputSystem.actions.FindAction("CommandWheel");
        CommandWheelAction.Enable();
    }

    void Update()
    {
        HandleMovement();
        if (!lookLocked)
        {
            HandleLook();
        }   

        GetSelectUnitTypeInput();
        GetCommandInput();
    }

    void HandleLook()
    {
        Vector2 lookInput = LookAction.ReadValue<Vector2>();

        float mouseX = lookInput.x * mouseSensitivity * Time.deltaTime;
        float mouseY = lookInput.y * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -90f, 90f);

        yRotation += mouseX;

        if (playerCamera != null)
        {
            playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        }

        transform.Rotate(Vector3.up * mouseX);
    }

    
    void HandleMovement()
    {
        // Read movement input
        Vector2 moveInput = MoveAction.ReadValue<Vector2>();

        Vector3 move = Vector3.zero;

        if (playerCamera != null)
        {
            Vector3 forward = playerCamera.forward;
            Vector3 right = playerCamera.right;

            forward.y = 0f;
            right.y = 0f;

            forward.Normalize();
            right.Normalize();

            move = right * moveInput.x + forward * moveInput.y;
            move = Vector3.ClampMagnitude(move, 1f);
        }

        bool grounded = controller.isGrounded;

        bool sprinting = SprintAction != null &&
                        SprintAction.IsPressed();

        bool crouching = CrouchAction != null &&
                        CrouchAction.IsPressed();

        bool crouchPressed = CrouchAction != null &&
                            CrouchAction.WasPressedThisFrame();

        if (grounded && sprinting && crouchPressed &&
            move.sqrMagnitude > 0.1f &&
            horizontalVelocity.magnitude > moveSpeed * 0.5f &&
            !isSliding)
        {
            isSliding = true;
            slideTimer = slideDuration;
            slideDirection = move.normalized;
        }

        if (isSliding)
        {
            slideTimer -= Time.deltaTime;

            float speed = slideSpeed *
                Mathf.Clamp01(slideTimer / slideDuration);

            horizontalVelocity = slideDirection * speed;

            if (slideTimer <= 0f)
                isSliding = false;
        }
        else
        {
            float targetSpeed = moveSpeed;

            if (crouching)
                targetSpeed = crouchSpeed;
            else if (sprinting)
                targetSpeed = sprintSpeed;

            Vector3 targetVelocity = move * targetSpeed;

            horizontalVelocity = Vector3.MoveTowards(
                horizontalVelocity,
                targetVelocity,
                acceleration * (grounded ? 1f : 0.4f)
                    * Time.deltaTime
            );
        }

        bool wantsCrouch = crouching || isSliding;

        if (!wantsCrouch && !CanStand())
            wantsCrouch = true;

        float targetHeight = wantsCrouch
            ? Mathf.Max(crouchHeight, controller.radius * 2f)
            : standingHeight;

        controller.height = Mathf.MoveTowards(
            controller.height,
            targetHeight,
            crouchTransitionSpeed * Time.deltaTime
        );

        controller.center = standingCenter +
            Vector3.up * (controller.height - standingHeight) / 2f;

        if (playerCamera != null)
        {
            Vector3 cameraTarget = standingCameraPosition +
                Vector3.down * (standingHeight - controller.height);

            playerCamera.localPosition = Vector3.Lerp(
                playerCamera.localPosition,
                cameraTarget,
                10f * Time.deltaTime
            );
        }

        // Ground check
        if (grounded && velocity.y < 0f)
            velocity.y = -2f;

        // Jumping
        if (grounded && !crouching && !isSliding &&
            JumpAction != null &&
            JumpAction.WasPressedThisFrame())
        {
            velocity.y = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );
        }

        velocity.y += gravity * Time.deltaTime;

        Vector3 totalMovement =
            horizontalVelocity + Vector3.up * velocity.y;

        CollisionFlags collisions =
            controller.Move(totalMovement * Time.deltaTime);

        if ((collisions & CollisionFlags.Above) != 0 &&
            velocity.y > 0f)
        {
            velocity.y = 0f;
        }

        if (isSliding &&
            (collisions & CollisionFlags.Sides) != 0)
        {
            isSliding = false;
            horizontalVelocity = Vector3.zero;
        }
    }


    private bool CanStand()
    {
        float radius = controller.radius;

        Vector3 center =
            transform.TransformPoint(standingCenter);

        float offset = Mathf.Max(
            0f, standingHeight / 2f - radius
        );

        Vector3 bottom = center - Vector3.up * offset;
        Vector3 top = center + Vector3.up * offset;

        int count = Physics.OverlapCapsuleNonAlloc(
            bottom,
            top,
            radius,
            ceilingHits,
            ~0,
            QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < count; i++)
        {
            Collider hit = ceilingHits[i];

            // Ignore the player's own colliders
            if (hit == null ||
                hit == controller ||
                hit.transform.IsChildOf(transform))
                continue;

            return false;
        }

        return true;
    }


    public Vector2 GetMoveInput()
    {
        return MoveAction.ReadValue<Vector2>();
    }

    public Vector2 GetLookInput()
    {
        return LookAction.ReadValue<Vector2>();
    }

    // PlayerInputHandler.cs:252
    
    public int GetSelectUnitTypeInput()
    {
        if (Press1Action != null && Press1Action.WasPressedThisFrame())
            return 1;

        if (Press2Action != null && Press2Action.WasPressedThisFrame())
            return 2;

        if (Press3Action != null && Press3Action.WasPressedThisFrame())
            return 3;

        return 0;
    }

    public string GetCommandInput()
    {
        if (CommandF.WasPressedThisFrame()) return "F";
        if (CommandT.WasPressedThisFrame()) return "T";
        if (CommandH.WasPressedThisFrame()) return "H";
        return null;
    }

    
        public bool IsPressedCommandWheel()
        {
            if (CommandWheelAction == null)
            {
                return false;
            }

            return CommandWheelAction.IsPressed();
        }






}
