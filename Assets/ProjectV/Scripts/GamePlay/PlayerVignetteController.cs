/***
Author: Xinyu / Unified Player Vignette Controller
Drives a dedicated URP Vignette Volume for all player screen-edge feedback:
- Continuous low-health breathing (Level 1 / Level 2)
- Damage red edge pulse (Health.OnDamaged)
- Heal green edge pulse (Health.OnHealed)
- Extensible TriggerPulse(...) for external effects

When idle (intensity ~ 0), sets Volume.weight = 0 so it never blocks scene or local Volumes (e.g. ToxicSmog).
***/

using DG.Tweening;
using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[RequireComponent(typeof(Volume))]
public class PlayerVignetteController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] Volume volume;
    [SerializeField] Health playerHealth;

    [Header("Low Health (Continuous)")]
    [Range(0f, 1f)] public float level1Threshold = 0.5f;
    [Range(0f, 1f)] public float lowIntensity = 0.25f;
    [Tooltip("Extra intensity added at the peak of each breath.")]
    [Range(0f, 0.5f)] public float lowBreathAmount = 0.05f;

    [Range(0f, 1f)] public float level2Threshold = 0.2f;
    [Range(0f, 1f)] public float criticalIntensity = 0.42f;
    [Range(0f, 0.5f)] public float criticalBreathAmount = 0.12f;

    [Min(0.05f)] public float breathDuration = 0.6f;
    public Color lowHealthColor = new Color(0.55f, 0f, 0f);
    [Min(0.01f)] public float blendSpeed = 4f;

    [Header("Damage Pulse")]
    public Color damageColor = new Color(0.85f, 0.05f, 0.05f);
    [Range(0f, 1f)] public float damageIntensity = 0.42f;
    [Min(0.01f)] public float damageFadeIn = 0.05f;
    [Min(0.05f)] public float damageFadeOut = 0.28f;

    [Header("Heal Pulse")]
    public Color healColor = new Color(0.15f, 0.85f, 0.35f);
    [Range(0f, 1f)] public float healIntensity = 0.35f;
    [Min(0.02f)] public float healFadeIn = 0.12f;
    [Min(0.05f)] public float healFadeOut = 0.45f;

    Vignette vignette;
    Color currentHealthColor;
    float levelIntensity;
    float breathAmount;
    float breath;
    Tween breathTween;

    float pulseWeight;          // 0..1 envelope driven by DOTween
    float pulseTargetIntensity;
    Color pulseColor;
    Sequence pulseSequence;

    Health subscribedHealth;

    private void Awake()
    {
        if (volume == null) volume = GetComponent<Volume>();
        if (volume == null)
        {
            Debug.LogError("[PlayerVignetteController] No Volume assigned.");
            enabled = false;
            return;
        }

        // Ensure a dedicated runtime profile containing only Vignette so scene post-processing is untouched.
        if (volume.sharedProfile == null)
        {
            volume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
        }

        VolumeProfile profile = volume.profile;
        if (!profile.TryGet(out vignette))
        {
            vignette = profile.Add<Vignette>(true);
        }

        vignette.active = true;
        vignette.intensity.overrideState = true;
        vignette.color.overrideState = true;
        vignette.intensity.value = 0f;
        vignette.color.value = lowHealthColor;

        currentHealthColor = lowHealthColor;
        volume.weight = 0f;

        if (playerHealth == null)
        {
            playerHealth = GetComponentInParent<Health>();
        }
        SubscribeHealth(playerHealth);
    }

    private void Start()
    {
        breathTween = DOTween.To(() => breath, x => breath = x, 1f, breathDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private void OnDestroy()
    {
        breathTween?.Kill();
        pulseSequence?.Kill();
        UnsubscribeHealth();
    }

    /// <summary>
    /// Trigger a temporary screen-edge vignette pulse (e.g. damage, heal, status hit).
    /// </summary>
    public void TriggerPulse(Color color, float intensity, float fadeInDuration, float fadeOutDuration)
    {
        if (intensity <= 0f) return;

        pulseColor = color;
        pulseTargetIntensity = Mathf.Clamp01(intensity);

        pulseSequence?.Kill();
        pulseSequence = DOTween.Sequence()
            .Append(DOTween.To(() => pulseWeight, x => pulseWeight = x, 1f, Mathf.Max(0.01f, fadeInDuration)).SetEase(Ease.OutQuad))
            .Append(DOTween.To(() => pulseWeight, x => pulseWeight = x, 0f, Mathf.Max(0.02f, fadeOutDuration)).SetEase(Ease.InOutQuad));
    }

    private void SubscribeHealth(Health health)
    {
        if (subscribedHealth == health) return;
        UnsubscribeHealth();
        subscribedHealth = health;
        if (subscribedHealth != null)
        {
            subscribedHealth.OnDamaged += HandleDamaged;
            subscribedHealth.OnHealed += HandleHealed;
        }
    }

    private void UnsubscribeHealth()
    {
        if (subscribedHealth != null)
        {
            subscribedHealth.OnDamaged -= HandleDamaged;
            subscribedHealth.OnHealed -= HandleHealed;
            subscribedHealth = null;
        }
    }

    private void HandleDamaged(float amount, GameObject damageSource)
    {
        if (amount <= 0f) return;
        TriggerPulse(damageColor, damageIntensity, damageFadeIn, damageFadeOut);
    }

    private void HandleHealed(float amount)
    {
        if (amount <= 0f) return;
        TriggerPulse(healColor, healIntensity, healFadeIn, healFadeOut);
    }

    private void Update()
    {
        if (playerHealth == null)
        {
            playerHealth = GetComponentInParent<Health>();
            if (playerHealth == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) playerHealth = player.GetComponent<Health>();
            }
        }
        SubscribeHealth(playerHealth);

        float hpRatio = playerHealth != null ? playerHealth.GetRatio() : 1f;

        float targetIntensity = 0f;
        float targetBreath = 0f;
        if (hpRatio <= level2Threshold)
        {
            targetIntensity = criticalIntensity;
            targetBreath = criticalBreathAmount;
        }
        else if (hpRatio <= level1Threshold)
        {
            targetIntensity = lowIntensity;
            targetBreath = lowBreathAmount;
        }

        float t = blendSpeed * Time.deltaTime;
        levelIntensity = Mathf.Lerp(levelIntensity, targetIntensity, t);
        breathAmount = Mathf.Lerp(breathAmount, targetBreath, t);

        float healthIntensity = Mathf.Clamp01(levelIntensity + breath * breathAmount);
        float pulseIntensity = pulseWeight * pulseTargetIntensity;
        float finalIntensity = Mathf.Max(healthIntensity, pulseIntensity);

        if (finalIntensity <= 0.001f)
        {
            vignette.intensity.value = 0f;
            volume.weight = 0f;
            return;
        }

        volume.weight = 1f;
        currentHealthColor = Color.Lerp(currentHealthColor, lowHealthColor, t);

        Color finalColor = healthIntensity <= 0.001f && pulseWeight > 0f
            ? pulseColor
            : Color.Lerp(currentHealthColor, pulseColor, pulseWeight);

        vignette.intensity.value = finalIntensity;
        vignette.color.value = finalColor;
    }
}
