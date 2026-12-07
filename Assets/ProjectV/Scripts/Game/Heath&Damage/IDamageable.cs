/***
Author: Xinyu Lin
Explain: Damageable Unit Interface


***/
using UnityEngine;

public interface IDamageable
{
    void takeDamage(float damage);
    void getKnockback(Vector3 knockbackDirection, float knockbackForce);
    float getHealth();
    float getMaxHealth();
    void heal(float healAmount);

}