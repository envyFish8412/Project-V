using Unity.FPS.Game;
using UnityEngine;

// Allows Project V squad units to target the Art-Branch FPS player's real health.
[RequireComponent(typeof(Health))]
public sealed class ArtPlayerDamageBridge : MonoBehaviour, IDamageable
{
    Health health;
    void Awake() => health = GetComponent<Health>();
    public float getHealth() => health.CurrentHealth;
    public void takeDamage(float damage) => health.TakeDamage(damage, null);
    public float getMaxHealth() => health.MaxHealth;
    public void heal(float healAmount) => health.Heal(healAmount);
    public void getKnockback(Vector3 direction, float force) { }
}

