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

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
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

    public Vector2 GetMoveInput()
    {
        return MoveAction.ReadValue<Vector2>();
    }

    public Vector2 GetLookInput()
    {
        return LookAction.ReadValue<Vector2>();
    }

}
