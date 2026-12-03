/***
Author: Xinyu Lin
Explain: Unit Health and Damage System, usually written as hnd


***/

using System;
using UnityEngine;

public class HealthAndDamage : MonoBehaviour, IDamageable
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

    public void takeDamage(float damage)
    {
        //Debug.Log(gameObject.name + " is taking damage:" + damage);
        currentHealth -= damage;

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    public void takeDamageWithCounterDamage(float damage, HealthAndDamage attacker)
    {
        //Debug.Log(gameObject.name + " is taking damage:" + damage);
        currentHealth -= damage;
        attacker.takeDamage(damage * counterDamageRatio);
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
