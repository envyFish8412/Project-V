using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;


[RequireComponent(typeof(Collider), typeof(Rigidbody))]
public class HealAura : MonoBehaviour
{
    [Header("Healing")]
    [Tooltip("Health restored to each valid target once per interval.")]
    [Min(0f)] public float healPerInterval = 2f;
    [Tooltip("Time in seconds between heal ticks.")]
    [Min(0.01f)] public float healInterval = 0.5f;

    [Header("Targets")]
    public bool healSquadUnits = true;
    public bool healPlayer = true;
    [Tooltip("If attached to a unit, allow healing that unit itself.")]
    public bool healSelf = true;

    private readonly HashSet<Collider> overlappingColliders = new();
    private readonly HashSet<Health> healedThisInterval = new();
    private Health ownerHealth;
    private float nextHealTime;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        col.isTrigger = true;

        Rigidbody rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;

        ownerHealth = GetComponentInParent<Health>();
    }

    private void OnEnable()
    {
        nextHealTime = Time.time + Mathf.Max(0.01f, healInterval);
    }

    private void OnDisable()
    {
        overlappingColliders.Clear();
        healedThisInterval.Clear();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other != null)
            overlappingColliders.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        overlappingColliders.Remove(other);
    }

    private void FixedUpdate()
    {
        if (healPerInterval <= 0f || healInterval <= 0f) return;

        if (Time.time < nextHealTime) return;
        nextHealTime = Time.time + Mathf.Max(0.01f, healInterval);

        overlappingColliders.RemoveWhere(c => c == null || !c.enabled || !c.gameObject.activeInHierarchy);
        healedThisInterval.Clear();

        foreach (Collider other in overlappingColliders)
        {
            Health target = other.GetComponentInParent<Health>();
            if (target == null || target.CurrentHealth <= 0f || target.CurrentHealth >= target.MaxHealth)
                continue;

            if (!IsValidTarget(target))
                continue;

            if (healedThisInterval.Add(target))
            {
                target.Heal(healPerInterval);
            }
        }
    }

    private bool IsValidTarget(Health target)
    {
        if (!healSelf && ownerHealth != null && target == ownerHealth)
            return false;

        if (healSquadUnits && target.CompareTag("Unit"))
            return true;

        if (healPlayer && target.CompareTag("Player"))
            return true;

        return false;
    }
}
