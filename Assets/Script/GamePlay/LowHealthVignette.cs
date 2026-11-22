/***
Author: Xinyu
While low, a DOTween yoyo loop adds a breathing pulse on top of the intensity.
Reads HealthAndDamageForPlayer; the health script itself knows nothing about visuals.
***/

using DG.Tweening;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class LowHealthVignette : MonoBehaviour
{
    [SerializeField] Volume volume;
    [SerializeField] HealthAndDamageForPlayer playerHealth;


    [Header("Level 1")]
    [Range(0f, 1f)] public float level_1_threshold = 0.15f;
    [Range(0f, 1f)] public float lowIntensity = 0.35f;
    [Tooltip("Extra intensity added at the peak of each breath.")]
    [Range(0f, 0.5f)] public float lowBreathAmount = 0.05f;

    [Header("Level 2")]
    [Range(0f, 1f)] public float level_2_threshold = 0.06f;
    [Range(0f, 1f)] public float criticalIntensity = 0.55f;
    [Range(0f, 0.5f)] public float criticalBreathAmount = 0.12f;

    [Header("Animation")]
    [Min(0.05f)] public float breathDuration = 0.6f;
    public Color lowHealthColor = new Color(0.6f, 0f, 0f);
    [Tooltip("How fast the vignette blends to the new level.")]

    [Header("Do not change")]
    [Min(0.01f)] public float blendSpeed = 4f;

    Vignette vignette;
    float baseIntensity;
    Color baseColor;

    float levelIntensity;   // Blended intensity for the current HP level (no breathing).
    float breathAmount;     // Blended breathing strength for the current HP level.
    float breath;           // 0..1, driven by the DOTween loop.
    Tween breathTween;

    private void Awake()
    {
        if (volume == null) volume = GetComponent<Volume>();
        if (volume == null)
        {
            Debug.LogError("[LowHealthVignette] No Volume assigned.");
            enabled = false;
            return;
        }

        // volume.profile returns a runtime copy, so the profile asset on disk is not modified.
        VolumeProfile profile = volume.profile;
        if (!profile.TryGet(out vignette)) vignette = profile.Add<Vignette>(true);

        vignette.active = true;
        vignette.intensity.overrideState = true;
        vignette.color.overrideState = true;
        baseIntensity = vignette.intensity.value;
        baseColor = vignette.color.value;
        levelIntensity = baseIntensity;
    }

    private void Start()
    {
        // Same pattern as DOTweenSmokeTest: infinite yoyo loop, killed on destroy.
        breathTween = DOTween.To(() => breath, x => breath = x, 1f, breathDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo);
    }

    private void OnDestroy()
    {
        breathTween?.Kill();
    }

    private void Update()
    {
        // Player not found yet (or destroyed on death): show the normal look and keep looking.
        if (playerHealth == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerHealth = player.GetComponent<HealthAndDamageForPlayer>();
        }
        float hpRatio = playerHealth != null ? playerHealth.getHealth() / playerHealth.getMaxHealth() : 1f;

        float targetIntensity = baseIntensity;
        float targetBreath = 0f;
        Color targetColor = baseColor;
        if (hpRatio <= level_2_threshold)
        {
            targetIntensity = criticalIntensity;
            targetBreath = criticalBreathAmount;
            targetColor = lowHealthColor;
        }
        else if (hpRatio <= level_1_threshold)
        {
            targetIntensity = lowIntensity;
            targetBreath = lowBreathAmount;
            targetColor = lowHealthColor;
        }

        float t = blendSpeed * Time.deltaTime;
        levelIntensity = Mathf.Lerp(levelIntensity, targetIntensity, t);
        breathAmount = Mathf.Lerp(breathAmount, targetBreath, t);

        vignette.intensity.value = Mathf.Clamp01(levelIntensity + breath * breathAmount);
        vignette.color.value = Color.Lerp(vignette.color.value, targetColor, t);
    }
}
