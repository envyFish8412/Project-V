using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Procedural animation for rigless capsule characters (e.g. Cartoon Capsule Pack Lite):
/// idle breathing, walk hop/waddle/lean, attack lunge, hit squash/shake, and optional death fall.
/// Works alongside UnitHitFeedbackAndHealthBar (hit flash + worldspace health bar).
/// </summary>
public class CapsuleProceduralAnimator : MonoBehaviour
{
    [Header("Target Visual")]
    [Tooltip("Child transform holding the capsule mesh. Never animate the NavMeshAgent root directly.")]
    [SerializeField] private Transform visualRoot;

    [Header("Idle Breathing")]
    [SerializeField, Min(0f)] private float breathSpeed = 2.2f;
    [SerializeField, Min(0f)] private float breathAmount = 0.03f;

    [Header("Movement Bob & Waddle")]
    [SerializeField, Min(0f)] private float hopHeight = 0.14f;
    [SerializeField, Min(0f)] private float hopFrequency = 11f;
    [SerializeField, Min(0f)] private float waddleAngle = 7f;
    [SerializeField, Min(0f)] private float forwardLeanAngle = 9f;
    [SerializeField, Min(0.01f)] private float moveBlendSpeed = 10f;

    [Header("Attack Lunge")]
    [SerializeField, Min(0f)] private float attackLungeDistance = 0.28f;
    [SerializeField, Min(0f)] private float attackPitchAngle = 18f;
    [SerializeField, Min(0.05f)] private float attackDuration = 0.22f;

    [Header("Hit Reaction (paired with UnitHitFeedbackAndHealthBar)")]
    [SerializeField, Min(0f)] private float hitSquashAmount = 0.22f;
    [SerializeField, Min(0f)] private float hitShakeAngle = 14f;
    [SerializeField, Min(0.05f)] private float hitDuration = 0.18f;

    [Header("Death")]
    [SerializeField, Min(0f)] private float deathFallSpeed = 6f;

    private NavMeshAgent agent;
    private UnitControl unitControl;
    private Health health;

    private Vector3 baseLocalPos;
    private Quaternion baseLocalRot;
    private Vector3 baseLocalScale;

    private float walkPhase;
    private float moveBlend;
    private float attackTimer;
    private float hitTimer;
    private float hitShakeSign = 1f;
    private bool isDead;
    private float deathProgress;

    private void Awake()
    {
        agent = GetComponentInParent<NavMeshAgent>();
        unitControl = GetComponentInParent<UnitControl>();
        health = GetComponentInParent<Health>();

        // Ensure hit flash & worldspace health bar exist on the unit root.
        GameObject rootObj = health != null ? health.gameObject : gameObject;
        if (health != null && !rootObj.TryGetComponent<UnitHitFeedbackAndHealthBar>(out _))
        {
            rootObj.AddComponent<UnitHitFeedbackAndHealthBar>();
        }

        ResolveVisualRoot();

        if (visualRoot != null)
        {
            baseLocalPos = visualRoot.localPosition;
            baseLocalRot = visualRoot.localRotation;
            baseLocalScale = visualRoot.localScale;
        }
    }

    private void OnEnable()
    {
        if (unitControl != null)
            unitControl.OnAttacked += HandleAttacked;

        if (health != null)
        {
            health.OnDamaged += HandleDamaged;
            health.OnDie += HandleDie;
        }
    }

    private void OnDisable()
    {
        if (unitControl != null)
            unitControl.OnAttacked -= HandleAttacked;

        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
            health.OnDie -= HandleDie;
        }
    }

    private void ResolveVisualRoot()
    {
        if (visualRoot != null) return;

        // If this script sits on a child model already (not the NavMeshAgent root), animate self.
        if (agent == null || agent.transform != transform)
        {
            visualRoot = transform;
            return;
        }

        // Otherwise pick the first child that contains a Renderer so we don't fight NavMeshAgent.
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.GetComponentInChildren<Renderer>() != null)
            {
                visualRoot = child;
                return;
            }
        }
    }

    private void HandleAttacked()
    {
        if (isDead) return;
        attackTimer = attackDuration;
    }

    private void HandleDamaged(float damage, GameObject damageSource)
    {
        if (isDead || damage <= 0f) return;
        hitTimer = hitDuration;
        hitShakeSign = -hitShakeSign;
    }

    private void HandleDie()
    {
        isDead = true;
    }

    private void LateUpdate()
    {
        if (visualRoot == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (isDead)
        {
            deathProgress = Mathf.Clamp01(deathProgress + dt * deathFallSpeed);
            float ease = 1f - Mathf.Pow(1f - deathProgress, 3f);
            visualRoot.localPosition = baseLocalPos + Vector3.down * (0.25f * ease);
            visualRoot.localRotation = baseLocalRot * Quaternion.Euler(-85f * ease, 0f, 15f * ease);
            visualRoot.localScale = baseLocalScale * Mathf.Lerp(1f, 0.85f, ease);
            return;
        }

        // 1. Movement speed ratio
        float speedRatio = 0f;
        if (agent != null && agent.enabled && agent.speed > 0.01f)
        {
            Vector3 flatVel = new Vector3(agent.velocity.x, 0f, agent.velocity.z);
            speedRatio = Mathf.Clamp01(flatVel.magnitude / agent.speed);
        }
        moveBlend = Mathf.MoveTowards(moveBlend, speedRatio, dt * moveBlendSpeed);

        if (moveBlend > 0.02f)
        {
            walkPhase += dt * hopFrequency * Mathf.Lerp(0.6f, 1.15f, moveBlend);
        }

        float hop = Mathf.Abs(Mathf.Sin(walkPhase)) * hopHeight * moveBlend;
        float waddle = Mathf.Sin(walkPhase) * waddleAngle * moveBlend;
        float lean = forwardLeanAngle * moveBlend;

        // 2. Idle breathing (fades out while moving fast)
        float idleWeight = 1f - moveBlend;
        float breath = Mathf.Sin(Time.time * breathSpeed) * breathAmount * idleWeight;

        // 3. Attack lunge pulse
        float lungeOffset = 0f;
        float lungePitch = 0f;
        float lungeStretch = 0f;
        if (attackTimer > 0f)
        {
            attackTimer = Mathf.Max(0f, attackTimer - dt);
            float t = 1f - (attackTimer / attackDuration); // 0 -> 1
            float pulse = Mathf.Sin(t * Mathf.PI);          // smooth out & back
            lungeOffset = attackLungeDistance * pulse;
            lungePitch = attackPitchAngle * pulse;
            lungeStretch = 0.1f * pulse;
        }

        // 4. Hit squash & shake pulse
        float squash = 0f;
        float hitRoll = 0f;
        if (hitTimer > 0f)
        {
            hitTimer = Mathf.Max(0f, hitTimer - dt);
            float t = 1f - (hitTimer / hitDuration);
            float damp = (1f - t);
            float pulse = Mathf.Sin(t * Mathf.PI) * damp;
            squash = hitSquashAmount * pulse;
            hitRoll = Mathf.Sin(t * Mathf.PI * 3f) * hitShakeAngle * damp * hitShakeSign;
        }

        // Compose final local transform
        Vector3 posOffset = new Vector3(0f, hop, lungeOffset);
        Quaternion rotOffset = Quaternion.Euler(lean + lungePitch, 0f, waddle + hitRoll);

        float scaleY = 1f + breath + lungeStretch - squash;
        float scaleXZ = 1f - breath * 0.5f - lungeStretch * 0.4f + squash * 0.6f;
        Vector3 scaleFactor = new Vector3(scaleXZ, scaleY, scaleXZ);

        visualRoot.localPosition = baseLocalPos + posOffset;
        visualRoot.localRotation = baseLocalRot * rotOffset;
        visualRoot.localScale = Vector3.Scale(baseLocalScale, scaleFactor);
    }
}
