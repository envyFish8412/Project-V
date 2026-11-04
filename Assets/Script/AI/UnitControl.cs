/***
Author: Xinyu Lin
Explain: Unit Control


***/


using UnityEngine;
using UnityEngine.AI;

public enum unitState
{
    findTarget,
    attack,
    move,
    follow,
    defend,
    dead
}

[RequireComponent(typeof(NavMeshAgent), typeof(HealthAndDamage))]
public class UnitControl : MonoBehaviour
{
    NavMeshAgent agent;
    HealthAndDamage hnd;
    GameObject target;
    public squadType squadType = squadType.typeA;

    [SerializeField] private unitState currentState;
    [SerializeField, Min(0f)] private float attackRange = 2f;

    [SerializeField, Min(0f)] private float defendRange = 15f;
    [SerializeField, Min(0f)] private float searchRange = 30f;

    [SerializeField, Min(0.01f)] private float attackInterval = 0.75f;

    float nextAttackTime;
    float nextRepathTime;
    float defaultStoppingDistance;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        hnd = GetComponent<HealthAndDamage>();
        defaultStoppingDistance = agent.stoppingDistance;
    }

    void Update()
    {
        switch (currentState)
        {
            case unitState.findTarget:
            case unitState.attack:
                UpdateCombat();
                break;
            case unitState.follow:
                if (target != null)
                    Chase(target.transform.position);
                else
                    StopMovement();
                break;
            case unitState.dead:
                StopMovement();
                break;
        }
    }

    void UpdateCombat()
    {
        // Keep chasing this enemy while it remains alive and inside searchRange.
        if (!IsAvailableEnemy(target) || !IsWithinRange(target, searchRange))
        {
            target = FindClosestEnemy();
            nextRepathTime = 0f;
        }

        if (target == null)
        {
            currentState = unitState.findTarget;
            StopMovement();
            return;
        }

        // Also enforce searchRange if Inspector/runtime values are inconsistent.
        float damageRange = Mathf.Min(attackRange, searchRange);
        if (!IsWithinRange(target, damageRange))
        {
            currentState = unitState.findTarget;
            if (CanNavigate()) agent.stoppingDistance = attackRange / 2;
            Chase(target.transform.position);
            return;
        }

        currentState = unitState.attack;
        StopMovement();
        if (Time.time >= nextAttackTime && hnd != null && hnd.attack(target, 1f, damageRange))
        {
            Debug.Log("Attacking");
            nextAttackTime = Time.time + Mathf.Max(0.01f, attackInterval);
        }
    }

    bool IsAvailableEnemy(GameObject enemy)
    {
        string enemyTag = CompareTag("Enemy") ? "Unit" : "Enemy";
        return enemy != null && enemy != gameObject && enemy.activeInHierarchy &&
            enemy.CompareTag(enemyTag) &&
            enemy.TryGetComponent<HealthAndDamage>(out var health) && health.getHealth() > 0f;
    }

    bool IsWithinRange(GameObject enemy, float range)
    {
        return enemy != null && range >= 0f &&
            (enemy.transform.position - transform.position).sqrMagnitude <= range * range;
    }

    GameObject FindClosestEnemy()
    {
        GameObject closest = null;
        float closestSqrDistance = searchRange * searchRange;
        string enemyTag = CompareTag("Enemy") ? "Unit" : "Enemy";
        foreach (GameObject enemy in GameObject.FindGameObjectsWithTag(enemyTag))
        {
            if (!IsAvailableEnemy(enemy) || !IsWithinRange(enemy, searchRange)) continue;
            float sqrDistance = (enemy.transform.position - transform.position).sqrMagnitude;
            if (sqrDistance <= closestSqrDistance)
            {
                closest = enemy;
                closestSqrDistance = sqrDistance;
            }
        }
        return closest;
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

    public void MoveTo(Vector3 destination)
    {
        target = null;
        currentState = unitState.move;
        if (!CanNavigate()) return;
        agent.stoppingDistance = defaultStoppingDistance;
        agent.SetDestination(destination);
    }

    public void followTarget(GameObject followTarget)
    {
        target = followTarget;
        currentState = unitState.follow;
        nextRepathTime = 0f;

        if (CanNavigate()) agent.stoppingDistance = defaultStoppingDistance;
    }

    public void defend()
    {
        target = null;
        currentState = unitState.findTarget;
        StopMovement();
    }
}
