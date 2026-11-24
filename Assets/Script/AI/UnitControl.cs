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
    [Tooltip("Player distance is scaled by (1 + weight) when picking a target, so squad units are preferred")]
    [SerializeField, Min(0f)] private float playerDistanceWeight = 1f;

    [Header("Idle")]
    [Tooltip("Max radius of this unit's slot around a shared anchor")]
    [SerializeField, Min(0f)] private float formationSpread = 2.5f;

    float nextAttackTime;
    float nextRepathTime;
    float defaultStoppingDistance;

    Vector3 slotOffset;
    Vector3 idlePoint;
    bool hasIdlePoint;
    float wanderAt = -1f;

    // Which tags each side may attack. Enemies also go after the player.
    static readonly string[] EnemySideTargets = { "Unit", "Player" };
    static readonly string[] SquadSideTargets = { "Enemy" };
    string[] TargetTags => CompareTag("Enemy") ? EnemySideTargets : SquadSideTargets;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        hnd = GetComponent<HealthAndDamage>();
        defaultStoppingDistance = agent.stoppingDistance;

        // Uniform point in an annulus so slots rarely overlap
        float angle = Random.value * Mathf.PI * 2f;
        float radius = formationSpread * Mathf.Sqrt(Random.Range(0.2f, 1f));
        slotOffset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

        // Equal priorities make agents deadlock instead of yielding
        agent.avoidancePriority = Random.Range(40, 60);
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
            target = FindBestTarget(anchor, p.searchRange);

        // 3. Have a target: chase and hit it. No target: idle around the anchor
        if (target != null)
        {
            hasIdlePoint = false;
            AttackOrChase(target);
        }
        else
        {
            Idle(anchor, p);
        }
    }

    void Idle(Vector3 anchor, CommandProfile p)
    {
        if (!CanNavigate()) return;
        agent.stoppingDistance = defaultStoppingDistance;

        Vector3 slot = p.anchor == CommandAnchor.CurrentPosition ? anchor : anchor + slotOffset;
        float drift = p.wanderRadius + 1f;

        // Reclaim the slot on first idle or when a moving anchor drags it away
        if (!hasIdlePoint || (idlePoint - slot).sqrMagnitude > drift * drift)
        {
            idlePoint = slot;
            hasIdlePoint = true;
            wanderAt = -1f;
        }
        else if (p.wanderRadius > 0f && HasArrived())
        {
            if (wanderAt < 0f)
                wanderAt = Time.time + Random.Range(p.wanderPause.x, p.wanderPause.y);
            else if (Time.time >= wanderAt && TryGetWanderPoint(slot, p.wanderRadius, out Vector3 point))
            {
                idlePoint = point;
                wanderAt = -1f;
            }
        }

        Chase(idlePoint);
    }

    bool HasArrived()
    {
        return !agent.pathPending &&
               (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + 0.1f);
    }

    static bool TryGetWanderPoint(Vector3 center, float radius, out Vector3 point)
    {
        Vector2 offset = Random.insideUnitCircle * radius;
        Vector3 candidate = center + new Vector3(offset.x, 0f, offset.y);
        bool found = NavMesh.SamplePosition(candidate, out NavMeshHit hit, radius, NavMesh.AllAreas);
        point = hit.position;
        return found;
    }

    bool IsWithinRange(Vector3 position, Vector3 center, float range)
    {
        return range >= 0f && (position - center).sqrMagnitude <= range * range;
    }

    // Lowest weighted distance wins; range is checked on the raw distance
    GameObject FindBestTarget(Vector3 center, float range)
    {
        GameObject best = null;
        float bestScore = float.MaxValue;
        float sqrRange = range * range;
        foreach (string enemyTag in TargetTags)
        {
            float weight = enemyTag == "Player" ? 1f + playerDistanceWeight : 1f;
            foreach (GameObject enemy in GameObject.FindGameObjectsWithTag(enemyTag))
            {
                if (!IsAvailableEnemy(enemy)) continue;
                float sqrDistance = (enemy.transform.position - center).sqrMagnitude;
                if (sqrDistance > sqrRange) continue;

                float score = Mathf.Sqrt(sqrDistance) * weight;
                if (score < bestScore)
                {
                    best = enemy;
                    bestScore = score;
                }
            }
        }
        return best;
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
        hasIdlePoint = false;
    }

}
