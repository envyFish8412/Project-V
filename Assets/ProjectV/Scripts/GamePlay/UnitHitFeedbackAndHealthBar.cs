using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Provides a world-space health bar
/// and a brief color flash + optional SFX when a unit or gate takes damage.
/// </summary>
[RequireComponent(typeof(Health))]
public class UnitHitFeedbackAndHealthBar : MonoBehaviour
{
    [Header("Health Bar")]
    public bool showHealthBar = true;
    public bool hideWhenFull = true;
    public Vector2 barSize = new Vector2(1.2f, 0.14f);
    public float heightOffset = 0.35f;

    [Header("Hit Flash")]
    public Color flashColor = Color.white;
    [Min(0f)] public float flashEmissionIntensity = 0.8f;
    public float flashDuration = 0.12f;
    public AudioClip damageTickSfx;

    private Health health;
    private Actor actor;
    private Collider cachedCollider;
    private Renderer[] renderers;
    private MaterialPropertyBlock propBlock;
    private Color[] originalBaseColors;
    private Color[] originalEmissionColors;
    private bool[] usesEmissionFlash;
    private int colorPropertyId;
    private float flashTimer;

    private GameObject barRoot;
    private Image fillImage;
    private static Sprite whiteSprite;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        health = GetComponent<Health>();
        actor = GetComponent<Actor>();
        cachedCollider = GetComponentInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>();
        propBlock = new MaterialPropertyBlock();

        CacheOriginalColors();
        health.OnDamaged += HandleDamaged;
    }

    private void Start()
    {
        if (showHealthBar)
        {
            CreateHealthBar();
        }
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnDamaged -= HandleDamaged;
        }
        if (barRoot != null)
        {
            Destroy(barRoot);
        }
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                ClearFlash();
            }
        }
    }

    private void LateUpdate()
    {
        if (barRoot == null || health == null) return;

        float ratio = health.MaxHealth > 0f ? Mathf.Clamp01(health.CurrentHealth / health.MaxHealth) : 0f;
        bool visible = showHealthBar && !health.Invincible && ratio > 0f && (!hideWhenFull || ratio < 0.999f);

        if (barRoot.activeSelf != visible)
        {
            barRoot.SetActive(visible);
        }
        if (!visible) return;

        fillImage.fillAmount = ratio;

        Vector3 anchorPos = cachedCollider != null
            ? new Vector3(cachedCollider.bounds.center.x, cachedCollider.bounds.max.y + heightOffset, cachedCollider.bounds.center.z)
            : transform.position + Vector3.up * (1f + heightOffset);
        barRoot.transform.position = anchorPos;

        Camera cam = Camera.main;
        if (cam != null)
        {
            barRoot.transform.rotation = cam.transform.rotation;
        }
    }

    private void HandleDamaged(float damage, GameObject damageSource)
    {
        if (damage <= 0f) return;

        ApplyFlash();
        flashTimer = flashDuration;

        if (damageTickSfx != null)
        {
            AudioUtility.CreateSFX(damageTickSfx, transform.position, AudioUtility.AudioGroups.DamageTick, 0f);
        }
    }

    private void CacheOriginalColors()
    {
        originalBaseColors = new Color[renderers.Length];
        originalEmissionColors = new Color[renderers.Length];
        usesEmissionFlash = new bool[renderers.Length];
        colorPropertyId = BaseColorId;

        for (int i = 0; i < renderers.Length; i++)
        {
            Material mat = renderers[i].sharedMaterial;
            if (mat == null) continue;

            if (mat.HasProperty(EmissionColorId))
            {
                bool wasEmissionEnabled = mat.IsKeywordEnabled("_EMISSION");
                originalEmissionColors[i] = wasEmissionEnabled ? mat.GetColor(EmissionColorId) : Color.black;
                if (!wasEmissionEnabled)
                {
                    mat.EnableKeyword("_EMISSION");
                    renderers[i].GetPropertyBlock(propBlock);
                    propBlock.SetColor(EmissionColorId, Color.black);
                    renderers[i].SetPropertyBlock(propBlock);
                }
                usesEmissionFlash[i] = true;
            }

            if (mat.HasProperty(BaseColorId))
            {
                originalBaseColors[i] = mat.GetColor(BaseColorId);
            }
            else if (mat.HasProperty(ColorId))
            {
                colorPropertyId = ColorId;
                originalBaseColors[i] = mat.GetColor(ColorId);
            }
        }
    }

    private void ApplyFlash()
    {
        Color hdrFlash = flashColor * flashEmissionIntensity;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].GetPropertyBlock(propBlock);
            if (usesEmissionFlash[i])
            {
                propBlock.SetColor(EmissionColorId, hdrFlash);
            }
            else
            {
                propBlock.SetColor(colorPropertyId, flashColor);
            }
            renderers[i].SetPropertyBlock(propBlock);
        }
    }

    private void ClearFlash()
    {
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null) continue;
            renderers[i].GetPropertyBlock(propBlock);
            if (usesEmissionFlash[i])
            {
                propBlock.SetColor(EmissionColorId, originalEmissionColors[i]);
            }
            else
            {
                propBlock.SetColor(colorPropertyId, originalBaseColors[i]);
            }
            renderers[i].SetPropertyBlock(propBlock);
        }
    }

    private void CreateHealthBar()
    {
        if (whiteSprite == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            whiteSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        // Detached from parent transform so non-uniform scale does not distort the bar.
        barRoot = new GameObject($"{name}_HealthBar");
        var canvas = barRoot.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        var rect = barRoot.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(100f, 12f);
        rect.localScale = new Vector3(barSize.x / 100f, barSize.y / 12f, 1f);

        var bgObj = new GameObject("Background");
        bgObj.transform.SetParent(barRoot.transform, false);
        var bgImg = bgObj.AddComponent<Image>();
        bgImg.sprite = whiteSprite;
        bgImg.color = new Color(0f, 0f, 0f, 0.65f);
        var bgRect = bgImg.rectTransform;
        bgRect.anchorMin = Vector2.zero;
        bgRect.anchorMax = Vector2.one;
        bgRect.offsetMin = Vector2.zero;
        bgRect.offsetMax = Vector2.zero;

        var fillObj = new GameObject("Fill");
        fillObj.transform.SetParent(barRoot.transform, false);
        fillImage = fillObj.AddComponent<Image>();
        fillImage.sprite = whiteSprite;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;

        // Friendly (Affiliation == 1, same as Player) -> green; Enemy/Gate (0) -> red
        bool isFriendly = actor != null && actor.Affiliation == 1;
        fillImage.color = isFriendly ? new Color(0.2f, 0.85f, 0.35f, 1f) : new Color(0.92f, 0.22f, 0.22f, 1f);

        var fillRect = fillImage.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(2f, 2f);
        fillRect.offsetMax = new Vector2(-2f, -2f);

        barRoot.SetActive(false);
    }
}
