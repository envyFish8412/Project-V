/***
Author: Xinyu Lin
Explain: Unit Control

***/


using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent), typeof(HealthAndDamage))]
public class UnitControl : MonoBehaviour
{
    NavMeshAgent agent;
    HealthAndDamage hnd;
    GameObject target;
    public squadType squadType = squadType.typeA;

    [Tooltip("Command applied when the unit spawns, e.g. Hold")]
    [SerializeField] private CommandProfile defaultCommand;
    UnitOrder order;

    [SerializeField, Min(0f)] private float attackRange = 2f;
    [SerializeField, Min(0.01f)] private float attackInterval = 0.75f;

    float nextAttackTime;
    float nextRepathTime;
    float defaultStoppingDistance;

    // Which tags each side may attack. Enemies also go after the player.
    static readonly string[] EnemySideTargets = { "Unit", "Player" };
    static readonly string[] SquadSideTargets = { "Enemy" };
    string[] TargetTags => CompareTag("Enemy") ? EnemySideTargets : SquadSideTargets;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        hnd = GetComponent<HealthAndDamage>();
        defaultStoppingDistance = agent.stoppingDistance;
    }
    void Start()
    {
        if (defaultCommand == null) return;

        GameObject player = GameObject.FindGameObjectWithTag("Player");
        Transform playerTransform = player != null ? player.transform : null;
        ApplyOrder(UnitOrder.Create(defaultCommand, transform, transform.position, playerTransform));
    }

    void Update()
    {
        if (order.profile == null) return; // no order yet
        UpdateCombat();
    }

    void UpdateCombat()
    {
        Vector3 anchor = order.Anchor;
        CommandProfile p = order.profile;

        // 1. Drop the target if it died or left the leash around the anchor
        if (target != null &&
            (!IsAvailableEnemy(target) || !IsWithinRange(target.transform.position, anchor, p.leash)))
            target = null;

        // 2. Look for a new enemy around the ANCHOR, not around ourselves
        if (target == null && !p.ignoreEnemies)
            target = FindClosestEnemy(anchor, p.searchRange);

        // 3. Have a target: chase and hit it. No target: go back to the anchor
        if (target != null)
        {
            AttackOrChase(target);
        }
        else
        {
            if (CanNavigate()) agent.stoppingDistance = defaultStoppingDistance;
            Chase(anchor);
        }
    }

    bool IsWithinRange(Vector3 position, Vector3 center, float range)
    {
        return range >= 0f && (position - center).sqrMagnitude <= range * range;
    }

    GameObject FindClosestEnemy(Vector3 center, float range)
    {
        GameObject closest = null;
        float closestSqrDistance = range * range;
        foreach (string enemyTag in TargetTags)
        {
            foreach (GameObject enemy in GameObject.FindGameObjectsWithTag(enemyTag))
            {
                if (!IsAvailableEnemy(enemy)) continue;
                float sqrDistance = (enemy.transform.position - center).sqrMagnitude;
                if (sqrDistance <= closestSqrDistance)
                {
                    closest = enemy;
                    closestSqrDistance = sqrDistance;
                }
            }
        }
        return closest;
    }

    void AttackOrChase(GameObject enemy)
    {
        // Out of reach: move closer
        if (!IsWithinRange(enemy.transform.position, transform.position, attackRange))
        {
            if (CanNavigate()) agent.stoppingDistance = attackRange / 2f;
            Chase(enemy.transform.position);
            return;
        }

        // In reach: stand still and hit on cooldown
        StopMovement();
        if (Time.time >= nextAttackTime && hnd != null && hnd.attack(enemy, 1f, attackRange))
            nextAttackTime = Time.time + Mathf.Max(0.01f, attackInterval);
    }

    bool IsAvailableEnemy(GameObject enemy)
    {
        if (enemy == null || enemy == gameObject || !enemy.activeInHierarchy) return false;

        bool tagMatches = false;
        foreach (string enemyTag in TargetTags)
            if (enemy.CompareTag(enemyTag)) { tagMatches = true; break; }

        // IDamageable so both HealthAndDamage (units) and HealthAndDamageForPlayer (player) count.
        return tagMatches && enemy.TryGetComponent<IDamageable>(out var health) && health.getHealth() > 0f;
    }

    bool CanNavigate()
    {
        return agent != null && agent.isActiveAndEnabled && agent.isOnNavMesh;
    }

    void Chase(Vector3 destination)
    {
        if (!CanNavigate()) return;
        if (Time.time >= nextRepathTime || (!agent.hasPath && !agent.pathPending))
        {
            agent.SetDestination(destination);
            nextRepathTime = Time.time + 0.2f;
        }
    }

    void StopMovement()
    {
        if (CanNavigate() && (agent.hasPath || agent.pathPending)) agent.ResetPath();
        nextRepathTime = 0f;
    }

    public void ApplyOrder(UnitOrder newOrder)
    {
        order = newOrder;
        target = null;
    }

}
