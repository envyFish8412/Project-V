using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.AI;


/// Bridges UnitControl, NavMeshAgent, and Health events to a child Animator

[RequireComponent(typeof(UnitControl), typeof(Health), typeof(NavMeshAgent))]
public class UnitAnimatorBridge : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Leave empty to auto-find the first Animator in children.")]
    [SerializeField] private Animator animator;
    [Tooltip("Prevents Root Motion from fighting NavMeshAgent movement.")]
    [SerializeField] private bool disableRootMotion = true;

    [Header("Animator Parameter Names")]
    [SerializeField] private string speedParam = "Speed";
    [SerializeField] private string attackParam = "Attack";
    [SerializeField] private string hitParam = "Hit";
    [SerializeField] private string dieParam = "Die";

    [Header("Locomotion")]
    [Tooltip("If true, Speed is normalized to [0, 1] by NavMeshAgent.speed. If false, raw velocity magnitude is passed.")]
    [SerializeField] private bool normalizeSpeed = false;
    [SerializeField, Min(0f)] private float speedDampTime = 0.08f;

    private UnitControl unitControl;
    private Health health;
    private NavMeshAgent agent;

    private int speedHash;
    private int attackHash;
    private int hitHash;
    private int dieHash;

    private bool hasSpeed;
    private bool hasAttack;
    private bool hasHit;
    private bool hasDie;
    private bool isDead;

    private void Awake()
    {
        unitControl = GetComponent<UnitControl>();
        health = GetComponent<Health>();
        agent = GetComponent<NavMeshAgent>();

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (animator == null)
        {
            Debug.LogWarning($"[{nameof(UnitAnimatorBridge)}] No Animator found on '{name}' or its children.", this);
            enabled = false;
            return;
        }

        if (disableRootMotion)
        {
            animator.applyRootMotion = false;
        }

        CacheParameters();

        unitControl.OnAttacked += HandleAttacked;
        health.OnDamaged += HandleDamaged;
        health.OnDie += HandleDie;
    }

    private void OnDestroy()
    {
        if (unitControl != null) unitControl.OnAttacked -= HandleAttacked;
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDie -= HandleDie;
        }
    }

    private void Update()
    {
        if (isDead || !hasSpeed || animator == null || agent == null) return;

        float speed = agent.enabled ? agent.velocity.magnitude : 0f;
        if (normalizeSpeed && agent.speed > 0.001f)
        {
            speed = Mathf.Clamp01(speed / agent.speed);
        }

        if (speedDampTime > 0f)
        {
            animator.SetFloat(speedHash, speed, speedDampTime, Time.deltaTime);
        }
        else
        {
            animator.SetFloat(speedHash, speed);
        }
    }

    private void HandleAttacked()
    {
        if (isDead || !hasAttack || animator == null) return;
        animator.SetTrigger(attackHash);
    }

    private void HandleDamaged(float damage, GameObject damageSource)
    {
        if (isDead || damage <= 0f || !hasHit || animator == null) return;
        if (health != null && health.CurrentHealth <= 0f) return;

        animator.SetTrigger(hitHash);
    }

    private void HandleDie()
    {
        if (isDead) return;
        isDead = true;

        if (animator == null) return;

        if (hasSpeed) animator.SetFloat(speedHash, 0f);
        if (hasAttack) animator.ResetTrigger(attackHash);
        if (hasHit) animator.ResetTrigger(hitHash);
        if (hasDie) animator.SetTrigger(dieHash);
    }

    private void CacheParameters()
    {
        speedHash = Animator.StringToHash(speedParam);
        attackHash = Animator.StringToHash(attackParam);
        hitHash = Animator.StringToHash(hitParam);
        dieHash = Animator.StringToHash(dieParam);

        hasSpeed = HasParameter(speedHash, AnimatorControllerParameterType.Float);
        hasAttack = HasParameter(attackHash, AnimatorControllerParameterType.Trigger);
        hasHit = HasParameter(hitHash, AnimatorControllerParameterType.Trigger);
        hasDie = HasParameter(dieHash, AnimatorControllerParameterType.Trigger);
    }

    private bool HasParameter(int paramHash, AnimatorControllerParameterType expectedType)
    {
        if (animator == null || animator.runtimeAnimatorController == null) return false;

        foreach (AnimatorControllerParameter param in animator.parameters)
        {
            if (param.nameHash == paramHash && param.type == expectedType)
            {
                return true;
            }
        }
        return false;
    }
}
