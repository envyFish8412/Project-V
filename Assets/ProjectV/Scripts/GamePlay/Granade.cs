using UnityEngine;
using Unity.FPS.Game;
using System.Collections.Generic;

public class Granade : MonoBehaviour
{
    [Header("Effects")]
    public GameObject explosionEffect;
    public AudioClip explosionSound;
    public float effectDelay = 2f;

    [Header("Gameplay Settings")]
    public float damage = 50f;
    public float damageRadius = 5f;

    private GameObject owner;

    public void SetOwner(GameObject player)
    {
        owner = player;
    }

    private void Start()
    {
        Invoke(nameof(Explode), effectDelay);
    }

    private void Explode()
    {
        // Play visual effect
        if (explosionEffect != null)
        {
            GameObject effect = Instantiate(
                explosionEffect,
                transform.position,
                Quaternion.identity
            );

            Destroy(effect, 5f);
        }

        // Play sound
        if (explosionSound != null)
        {
            AudioSource.PlayClipAtPoint(
                explosionSound,
                transform.position
            );
        }

        // Find nearby game characters
        Collider[] hits = Physics.OverlapSphere(
            transform.position,
            damageRadius
        );

        HashSet<Health> damagedTargets = new HashSet<Health>();

        foreach (Collider hit in hits)
        {
            Damageable target =
                hit.GetComponentInParent<Damageable>();

            if (target == null || target.Health == null)
                continue;

            // Ignore the player
            if (target.Health.gameObject == owner)
                continue;

            // Prevent multiple hits on the same character
            if (!damagedTargets.Add(target.Health))
                continue;

            target.InflictDamage(damage, true, owner);

            Debug.Log("Target: " + target.name +
                      " | Remaining HP: " +
                      target.Health.CurrentHealth);
        }

        Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, damageRadius);
    }
}