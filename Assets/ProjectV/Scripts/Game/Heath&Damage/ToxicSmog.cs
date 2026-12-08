/***
Author: Xinyu Lin
Explain:


***/

using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.Serialization;

[RequireComponent(typeof(BoxCollider))]
public class ToxicSmog_vic : MonoBehaviour
{
    [FormerlySerializedAs("damagePerInterval")]
    [Tooltip("Damage dealt to each target once per interval.")]
    [Min(0f)] public float damagePerInterval = 1f;
    [Tooltip("Time in seconds between damage applications.")]
    [Min(0.01f)] public float damageInterval = 0.2f;

    private HashSet<Collider> overlappingColliders = new();
    private HashSet<Health> damagedThisInterval = new();
    private float nextDamageTime;

    private void Awake()
    {
        GetComponent<BoxCollider>().isTrigger = true;
    }

    private void OnEnable()
    {
        nextDamageTime = Time.time + Mathf.Max(0.01f, damageInterval);
    }

    private void OnTriggerEnter(Collider other)
    {
        overlappingColliders.Add(other);
    }

    private void OnTriggerExit(Collider other)
    {
        overlappingColliders.Remove(other);
    }

    private void OnDisable()
    {
        overlappingColliders.Clear();
        damagedThisInterval.Clear();
    }

    private void FixedUpdate()
    {
        if (damagePerInterval <= 0f || damageInterval <= 0f) return;

        if (Time.time < nextDamageTime) return;
        nextDamageTime = Time.time + Mathf.Max(0.01f, damageInterval);

        damagedThisInterval.Clear();
        foreach (Collider other in overlappingColliders)
        {
            if (other == null) continue;

            Health target = other.GetComponentInParent<Health>();
            if (target != null && target.CurrentHealth > 0f && damagedThisInterval.Add(target))
                target.TakeDamage(damagePerInterval, gameObject);
        }
    }
}
