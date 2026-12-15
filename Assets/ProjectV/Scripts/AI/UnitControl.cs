/***
Author: Xinyu Lin
Explain: Unit Control

***/


using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.AI;


[RequireComponent(typeof(NavMeshAgent), typeof(Health), typeof(Damageable))]
public class UnitControl : MonoBehaviour
{
    public static event System.Action<UnitControl> AnyDied;
    public event System.Action OnAttacked;

    NavMeshAgent agent;
    Health health;
    GameObject target;
    bool isDead;
    public squadType squadType = squadType.typeA;

    [Tooltip("Command applied when the unit spawns, e.g. Hold")]
    [SerializeField] private CommandProfile defaultCommand;
    UnitOrder order;

    [SerializeField, Min(0f)] private float attackDamage = 1f;
    [SerializeField, Min(0f)] private float attackRange = 2f;
    [SerializeField, Min(0.01f)] private float attackInterval = 0.75f;
    [Tooltip("Player distance is scaled by (1 + weight) when picking a target, so squad units are preferred")]
    [SerializeField, Min(0f)] private float playerDistanceWeight = 0.35f;
    [Tooltip("How often to check if a much closer target (e.g. player walking up) should replace the current target")]
    [SerializeField, Min(0.05f)] private float retargetInterval = 0.25f;
    [Tooltip("A new target must beat the current target's weighted distance by this ratio to trigger a switch")]
    [SerializeField, Range(0.3f, 1f)] private float retargetHysteresis = 0.8f;
    [Tooltip("Seconds to chase an attacker who shot this unit from outside search/leash range")]
    [SerializeField, Min(0f)] private float provokedAggroDuration = 8f;

    [Header("Idle")]
    [Tooltip("Max radius of this unit's slot around a shared anchor")]
    [SerializeField, Min(0f)] private float formationSpread = 2.5f;

    [Header("Death")]
    [Tooltip("Seconds to keep the object alive after death so a death animation can finish. 0 destroys immediately.")]
    [SerializeField, Min(0f)] private float deathDestroyDelay = 0f;

    float nextAttackTime;
    float nextRepathTime;
    float nextTargetCheckTime;
    float provokedUntil;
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
        if (TryGetComponent<Actor>(out var actor))
        {
            actor.Affiliation = CompareTag("Enemy") ? 0 : 1; // Enemy = 0, Friendly/Player = 1
        }

        agent = GetComponent<NavMeshAgent>();
        health = GetComponent<Health>();
        health.OnDamaged += HandleDamaged;
        health.OnDie += HandleDie;
        defaultStoppingDistance = agent.stoppingDistance;

        // Uniform point in an annulus so slots rarely overlap
        float angle = Random.value * Mathf.PI * 2f;
        float radius = formationSpread * Mathf.Sqrt(Random.Range(0.2f, 1f));
        slotOffset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;

        // Equal priorities make agents deadlock instead of yielding
        agent.avoidancePriority = Random.Range(40, 60);

        if (!TryGetComponent<UnitHitFeedbackAndHealthBar>(out _))
        {
            gameObject.AddComponent<UnitHitFeedbackAndHealthBar>();
        }
    }

    void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDie -= HandleDie;
        }
    }

    void HandleDamaged(float damage, GameObject damageSource)
    {
        if (isDead || order.profile == null || order.profile.ignoreEnemies) return;
        if (damageSource == null || !IsAvailableEnemy(damageSource)) return;

        provokedUntil = Time.time + provokedAggroDuration;

        // If idle or not actively in melee range of current target, immediately aggro onto the attacker
        if (target == null || !IsAvailableEnemy(target) ||
            !IsWithinRange(target.transform.position, transform.position, attackRange))
        {
            target = damageSource;
        }
    }

    void HandleDie()
    {
        if (isDead) return;
        isDead = true;

        AnyDied?.Invoke(this);

        if (deathDestroyDelay <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        StopMovement();
        if (agent != null) agent.enabled = false;

        foreach (Collider col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (TryGetComponent<Damageable>(out var damageable)) damageable.enabled = false;
        if (TryGetComponent<Actor>(out var actor)) actor.enabled = false;

        Destroy(gameObject, deathDestroyDelay);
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
        if (isDead || order.profile == null) return; // dead or no order yet
        UpdateCombat();
    }

    void UpdateCombat()
    {
        Vector3 anchor = order.Anchor;
        CommandProfile p = order.profile;
        bool isProvoked = Time.time < provokedUntil;

        // 1. Drop the target if it died, or left leash (unless currently provoked by long-range damage)
        if (target != null &&
            (!IsAvailableEnemy(target) || (!isProvoked && !IsWithinRange(target.transform.position, anchor, p.leash))))
            target = null;

        // 2. Acquire target if none, or periodically re-evaluate if a closer threat walked up
        if (!p.ignoreEnemies)
        {
            if (target == null)
            {
                target = FindBestTarget(anchor, p.searchRange, anchor, p.leash);
                nextTargetCheckTime = Time.time + retargetInterval;
            }
            else if (Time.time >= nextTargetCheckTime)
            {
                nextTargetCheckTime = Time.time + retargetInterval;
                float selfSearchRadius = Mathf.Max(p.searchRange, attackRange * 2f);
                GameObject closer = FindBestTarget(transform.position, selfSearchRadius, anchor, isProvoked ? float.MaxValue : p.leash);
                if (closer != null && closer != target)
                {
                    float currentScore = GetWeightedDistance(target, transform.position);
                    float closerScore = GetWeightedDistance(closer, transform.position);
                    if (closerScore < currentScore * retargetHysteresis)
                    {
                        target = closer;
                    }
                }
            }
        }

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

    float GetWeightedDistance(GameObject candidate, Vector3 from)
    {
        float weight = candidate.CompareTag("Player") ? 1f + playerDistanceWeight : 1f;
        return Vector3.Distance(candidate.transform.position, from) * weight;
    }

    // Lowest weighted distance wins; range is checked on the raw distance
    GameObject FindBestTarget(Vector3 center, float range, Vector3 leashAnchor, float leashRange)
    {
        GameObject best = null;
        float bestScore = float.MaxValue;
        float sqrRange = range * range;
        bool checkLeash = leashRange < float.MaxValue * 0.5f;
        float sqrLeash = checkLeash ? leashRange * leashRange : float.MaxValue;

        foreach (string enemyTag in TargetTags)
        {
            float weight = enemyTag == "Player" ? 1f + playerDistanceWeight : 1f;
            foreach (GameObject enemy in GameObject.FindGameObjectsWithTag(enemyTag))
            {
                if (!IsAvailableEnemy(enemy)) continue;
                float sqrDistance = (enemy.transform.position - center).sqrMagnitude;
                if (sqrDistance > sqrRange) continue;
                if (checkLeash && (enemy.transform.position - leashAnchor).sqrMagnitude > sqrLeash) continue;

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
        if (Time.time >= nextAttackTime && TryAttack(enemy, attackDamage, attackRange))
            nextAttackTime = Time.time + Mathf.Max(0.01f, attackInterval);
    }

    bool TryAttack(GameObject attackTarget, float damage, float maxDistance)
    {
        if (health == null || health.CurrentHealth <= 0f || attackTarget == null || attackTarget == gameObject ||
            !attackTarget.activeInHierarchy || !(damage > 0f) || !(maxDistance >= 0f))
            return false;

        float sqrDistance = (attackTarget.transform.position - transform.position).sqrMagnitude;
        if (!(sqrDistance <= maxDistance * maxDistance)) return false;

        if (!attackTarget.TryGetComponent<Health>(out var victimHealth) || victimHealth.CurrentHealth <= 0f || victimHealth.Invincible)
            return false;

        if (attackTarget.TryGetComponent<Damageable>(out var damageable))
        {
            damageable.InflictDamage(damage, false, gameObject);
        }
        else
        {
            victimHealth.TakeDamage(damage, gameObject);
        }

        OnAttacked?.Invoke();
        return true;
    }

    bool IsAvailableEnemy(GameObject enemy)
    {
        if (enemy == null || enemy == gameObject || !enemy.activeInHierarchy) return false;

        bool tagMatches = false;
        foreach (string enemyTag in TargetTags)
            if (enemy.CompareTag(enemyTag)) { tagMatches = true; break; }

        return tagMatches && enemy.TryGetComponent<Health>(out var targetHealth) &&
               targetHealth.CurrentHealth > 0f && !targetHealth.Invincible;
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
