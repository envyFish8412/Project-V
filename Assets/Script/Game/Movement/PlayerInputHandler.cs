/***
Author: Xinyu Lin
Explain: New Unity Input System Define

***/

using UnityEngine;
using UnityEngine.InputSystem;


public class Player_Movement_Vic : MonoBehaviour
{

    private InputAction MoveAction;
    private InputAction LookAction;
    private InputAction ShootAction;
    private InputAction AimAction;
    private InputAction InteractAction;
    private InputAction JumpAction;

    [Header("Movement Settings")]
    public float moveSpeed = 5f;
    public float gravity = -10f;
    private CharacterController controller;
    private Vector3 velocity;


    [Header("Camera Settings")]
    public Transform playerCamera; 
    public float mouseSensitivity = 15f;
    private float xRotation = 0f;
    private float yRotation = 0f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {

        controller = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;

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

    }

    void Update()
    {
        HandleMovement();
        HandleLook();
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
            playerCamera.localRotation = Quaternion.Euler(xRotation, yRotation, 0f);
        }

        transform.Rotate(Vector3.up * mouseX);
    }

   void HandleMovement()
    {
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
        }
        
        controller.Move(move * moveSpeed * Time.deltaTime);

        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f;
        }
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    

    public Vector2 GetMoveInput()
    {
        return MoveAction.ReadValue<Vector2>();
    }

    public Vector2 GetLookInput()
    {
        return LookAction.ReadValue<Vector2>();
    }

}
