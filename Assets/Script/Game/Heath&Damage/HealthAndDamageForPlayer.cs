/***
Author: Xinyu Lin
Explain: Unit Health and Damage System, usually written as hnd


***/

using System;
using UnityEngine;

public class HealthAndDamageForPlayer : MonoBehaviour, IDamageable
{
    float maxHealth = 20f;
    [SerializeField]
    private float currentHealth;
    bool isDead;

    [Header("Breath Regen")]
    [SerializeField] private bool enableRegen = true;
    [Tooltip("Seconds without taking damage before regen starts")]
    [SerializeField, Min(0f)] private float regenDelay = 4f;
    [Tooltip("HP restored per second while regenerating")]
    [SerializeField, Min(0f)] private float regenPerSecond = 2f;

    float lastDamageTime = float.NegativeInfinity;

    public bool RegenEnabled
    {
        get => enableRegen;
        set => enableRegen = value;
    }

    /// Raised once when the player dies (HP <= 0). Used by GameFlowManager for Game Over.
    public static event Action PlayerDied;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Update()
    {
        if (!enableRegen || isDead || currentHealth >= maxHealth) return;
        if (Time.time - lastDamageTime < regenDelay) return;
        heal(regenPerSecond * Time.deltaTime);
    }

    public float getHealth()
    {
        return currentHealth;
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

    public void takeDamage(float damage)
    {
        Debug.Log(gameObject.name + " is taking damage:" + damage);
        currentHealth -= damage;
        lastDamageTime = Time.time;
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public bool attack(GameObject attackTarget, float damage, float maxDistance)
    {
        // Recheck distance at the point where damage is actually applied.
        if (currentHealth <= 0f || attackTarget == null || attackTarget == gameObject ||
            !attackTarget.activeInHierarchy || !(damage > 0f) || !(maxDistance >= 0f))
            return false;

        float sqrDistance = (attackTarget.transform.position - transform.position).sqrMagnitude;
        if (!(sqrDistance <= maxDistance * maxDistance)) return false;
        if (!attackTarget.TryGetComponent<HealthAndDamage>(out var victim) || victim.getHealth() <= 0f)
            return false;

        victim.takeDamage(damage);
        return true;
    }
    private void Die()
    {
        if (isDead) return;
        isDead = true;
        Debug.Log(gameObject.name + " has died");
        PlayerDied?.Invoke();
        Destroy(gameObject);
    }
}
