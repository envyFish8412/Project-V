/***
Author: Xinyu Lin
Explain: Unit Health and Damage System, usually written as hnd


***/

using System;
using UnityEngine;
using Unity.FPS.Game;

public class HealthAndDamage : MonoBehaviour, IDamageable, IProjectileDamageReceiver
{
    float maxHealth = 10f;
    [SerializeField]
    private float currentHealth;
    float counterDamageRatio = 0.2f;
    bool isDead;

    /// Raised once when any unit (enemy, squad, gate) dies. Used by LevelFlowManager.
    public static event Action<HealthAndDamage> AnyDied;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    public float getHealth()
    {
        return currentHealth;
    }
    public void SetMaxHealth(float num)
    {
        maxHealth = num;
    }

    public float getMaxHealth()
    {
        return maxHealth;
    }

    public void heal(float healAmount)
    {
        if (currentHealth + healAmount < maxHealth)
        {
            currentHealth += healAmount;
        }
        else
        {
            currentHealth = maxHealth;
        }


    }

    public void getKnockback(Vector3 knockbackDirection, float knockbackForce)
    {
        throw new System.NotImplementedException();
    }

    public void ReceiveProjectileDamage(float damage, GameObject source)
    {
        // FPS rounds damage Project V targets but never allied squad units.
        if (!CompareTag("Unit")) takeDamage(damage);
    }

    public void takeDamage(float damage)
    {
        if (!CanTakeDamage(damage)) return;
        ApplyDamage(damage);
    }

    public void takeDamageWithCounterDamage(float damage, HealthAndDamage attacker)
    {
        if (!CanTakeDamage(damage)) return;
        if (attacker != null) attacker.takeDamage(damage * counterDamageRatio);
        ApplyDamage(damage);
    }

    bool CanTakeDamage(float damage) => !isDead && damage > 0f &&
        (!TryGetComponent<Gate>(out var gate) || gate.CanTakeCombatDamage);

    internal void CompleteControlledGate(Gate gate)
    {
        if (!isDead && gate != null && gate.Health == this &&
            gate.IsBreakable && !gate.CanTakeCombatDamage)
            ApplyDamage(currentHealth + 1f);
    }

    void ApplyDamage(float damage)
    {
        currentHealth -= damage;
        if (currentHealth <= 0f) Die();
    }
    public bool attack(GameObject attackTarget, float damage, float maxDistance)
    {
        // Recheck distance at the point where damage is actually applied.
        if (currentHealth <= 0f || attackTarget == null || attackTarget == gameObject ||
            !attackTarget.activeInHierarchy || !(damage > 0f) || !(maxDistance >= 0f))
            return false;

        float sqrDistance = (attackTarget.transform.position - transform.position).sqrMagnitude;
        if (!(sqrDistance <= maxDistance * maxDistance)) return false;
        // IDamageable so units can also damage the player (HealthAndDamageForPlayer).
        if (!attackTarget.TryGetComponent<IDamageable>(out var victim) || victim.getHealth() <= 0f)
            return false;

        victim.takeDamage(damage);
        return true;
    }
    private void Die()
    {
        if (isDead) return;
        isDead = true;
        Debug.Log(gameObject.name + " has died");
        AnyDied?.Invoke(this);
        Destroy(gameObject);
    }
}
