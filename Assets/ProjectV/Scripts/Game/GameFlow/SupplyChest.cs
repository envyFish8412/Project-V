using UnityEngine;
using Unity.FPS.Game;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public sealed class SupplyChest : MonoBehaviour
{
    [SerializeField] Health player;
    [SerializeField] Transform lid;
    [SerializeField, Min(0f)] float healAmount = 35f;
    [SerializeField, Min(.1f)] float useDistance = 2.15f;
    public bool IsOpen { get; private set; }

    void Update()
    {
        if (Time.timeScale > 0f && Keyboard.current?.eKey.wasPressedThisFrame == true)
            TryOpen(player);
        if (IsOpen && lid != null)
            lid.localRotation = Quaternion.RotateTowards(lid.localRotation,
                Quaternion.Euler(82f, 0f, 0f), 360f * Time.deltaTime);
    }

    public bool TryOpen(Health user)
    {
        // Measure to the chest body, not the floor-level prefab origin.
        // The player's root is at torso height, which cut down the actual reach.
        Vector3 usePoint = transform.position + Vector3.up * .65f;
        if (IsOpen || user == null || user != player ||
            LevelFlowManager.Instance?.State != LevelFlowManager.GameState.Playing ||
            user.CurrentHealth <= 0f || user.CurrentHealth >= user.MaxHealth ||
            (user.transform.position - usePoint).sqrMagnitude > useDistance * useDistance)
            return false;
        Vector3 interactionOrigin = user.transform.position + Vector3.up * 1.25f;
        if (Physics.Linecast(interactionOrigin, usePoint, out RaycastHit hit, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(transform))
            return false;

        user.Heal(healAmount);
        IsOpen = true;
        return true;
    }
}

