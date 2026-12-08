using System;
using Unity.FPS.Game;
using UnityEngine;

/// A locked gate is untagged and invincible so neither units nor the player can break it;
/// once breakable it is tagged "Enemy" and becomes damageable.
[RequireComponent(typeof(Health), typeof(Damageable))]
public class Gate : MonoBehaviour
{
    public bool IsBreakable { get; private set; }
    public Health Health { get; private set; }

    public static event Action<Gate> AnyDestroyed;

    private void Awake()
    {
        if (TryGetComponent<Actor>(out var actor))
        {
            actor.Affiliation = 0; // Enemy side (Player is 1)
        }

        Health = GetComponent<Health>();
        Health.OnDie += HandleDie;
        if (!TryGetComponent<UnitHitFeedbackAndHealthBar>(out var feedback))
        {
            feedback = gameObject.AddComponent<UnitHitFeedbackAndHealthBar>();
            feedback.hideWhenFull = false;
            feedback.barSize = new Vector2(2.4f, 0.24f);
            feedback.heightOffset = 0.5f;
        }
        SetBreakable(false);
    }

    private void OnDestroy()
    {
        if (Health != null)
        {
            Health.OnDie -= HandleDie;
        }
    }

    public void SetBreakable(bool breakable)
    {
        IsBreakable = breakable;
        gameObject.tag = breakable ? "Enemy" : "Untagged";
        if (Health != null)
        {
            Health.Invincible = !breakable;
        }
    }

    private void HandleDie()
    {
        AnyDestroyed?.Invoke(this);
        Destroy(gameObject);
    }
}
