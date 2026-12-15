using UnityEngine;
using UnityEngine.InputSystem;
using Unity.FPS.Gameplay;

public class GrenadeAnimation : MonoBehaviour
{
    [SerializeField] private Animator animator;

    private PlayerCharacterController player;

    private void Awake()
    {
        player = GetComponent<PlayerCharacterController>();
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
            return;

        if (player == null || player.IsDead)
            return;

        if (Keyboard.current == null)
            return;

        if (Keyboard.current.gKey.wasPressedThisFrame)
        {
            if (animator != null)
            {
                animator.SetTrigger("Throw");
            }
        }
    }
}