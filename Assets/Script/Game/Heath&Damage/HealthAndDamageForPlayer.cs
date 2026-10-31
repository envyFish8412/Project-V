/***
Author: Xinyu Lin
Explain: Unit Health and Damage System, usually written as hnd


***/

using System;
using UnityEngine;

public class HealthAndDamageForPlayer : MonoBehaviour, IDamageable
{
    float maxHealth = 100f;
    [SerializeField]
    private float currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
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
        Debug.Log(gameObject.name + " has died");
        Destroy(gameObject);
    }
}
