using System;
using System.Collections;
using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(LevelFlowManager))]
public sealed class TutorialPracticeRange : MonoBehaviour
{
    [SerializeField] Transform player;
    [SerializeField] Camera view;
    [SerializeField] GameObject projectileVisual;
    [SerializeField] CommandProfile followProfile;
    [SerializeField] CommandWheel wheel;
    [SerializeField] GameObject[] tutorialSquad;
    [SerializeField] Transform supplyCrate;
    [SerializeField] Transform supplyLid;
    [SerializeField] Gate practiceBreach;
    [SerializeField] string nextScene = "Assets/Scenes/Level 1.unity";

    LevelFlowManager flow;
    CommandProfile standBy;
    int previousStage = -1;
    bool throwInFlight;
    bool leaving;
    bool squadPracticed;
    bool suppliesTaken;

    public bool AllowsDoor(int zone) => zone != 2 && zone != 3 || (zone == 2 ? squadPracticed : suppliesTaken);

    void Awake()
    {
        flow = GetComponent<LevelFlowManager>();
        standBy = ScriptableObject.CreateInstance<CommandProfile>();
        standBy.anchor = CommandAnchor.CurrentPosition;
        standBy.ignoreEnemies = true;
    }

    void OnEnable()
    {
        flow.OnLevelVictory += ContinueToLevelOne;
        if (wheel != null) wheel.OnCommandSelected += SquadCommandIssued;
    }
    void OnDisable()
    {
        flow.OnLevelVictory -= ContinueToLevelOne;
        if (wheel != null) wheel.OnCommandSelected -= SquadCommandIssued;
    }
    void SquadCommandIssued(CommandProfile profile)
    {
        if (flow.ZoneIndex == 2 && profile != null)
        {
            var selector = FindAnyObjectByType<FUnitSelector>();
            if (selector != null &&
                System.Array.Exists(selector.GetSelectedUnits() ?? GameObject.FindGameObjectsWithTag("Unit"), unit => unit != null && unit.activeInHierarchy))
                squadPracticed = true;
        }
    }
    void OnDestroy() { if (standBy != null) Destroy(standBy); }

    void Update()
    {
        if (player == null || view == null || flow.State != LevelFlowManager.GameState.Playing) return;
        if (previousStage != flow.ZoneIndex)
        {
            previousStage = flow.ZoneIndex;
            if (previousStage == 2 && tutorialSquad != null)
                foreach (var unit in tutorialSquad) if (unit != null) unit.SetActive(true);
            SetSquadPracticeOrder();
        }
        if (Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0f) return;

        if (flow.ZoneIndex == 3 && Keyboard.current?.eKey.wasPressedThisFrame == true) TryOpenSupplies();
        if (flow.ZoneIndex == 5 && Keyboard.current?.gKey.wasPressedThisFrame == true) TryThrow();
    }

    void SetSquadPracticeOrder()
    {
        var profile = flow.ZoneIndex == 2 ? standBy : followProfile;
        if (profile == null) return;
        foreach (var ally in GameObject.FindGameObjectsWithTag("Unit"))
            if (ally.TryGetComponent<UnitControl>(out var unit))
                unit.ApplyOrder(UnitOrder.Create(profile, ally.transform, ally.transform.position, player));
    }

    public bool TryOpenSupplies()
    {
        if (flow.ZoneIndex != 3 || suppliesTaken || supplyCrate == null || player == null ||
            (player.position - supplyCrate.position).sqrMagnitude > 6.25f) return false;
        suppliesTaken = true;
        if (supplyLid != null) StartCoroutine(OpenSupplyLid());
        return true;
    }

    IEnumerator OpenSupplyLid()
    {
        const float duration = .42f;
        Quaternion closed = supplyLid.localRotation;
        Quaternion opened = closed * Quaternion.Euler(88f, 0f, 0f);
        for (float timer = 0f; timer < duration && supplyLid != null; timer += Time.deltaTime)
        {
            float t = Mathf.SmoothStep(0f, 1f, timer / duration);
            supplyLid.localRotation = Quaternion.Slerp(closed, opened, t);
            yield return null;
        }
        if (supplyLid != null) supplyLid.localRotation = opened;
    }

    public bool TryThrow()
    {
        if (flow.ZoneIndex != 5 || !suppliesTaken || flow.State != LevelFlowManager.GameState.Playing || throwInFlight || view == null || projectileVisual == null)
            return false;
        throwInFlight = true;
        Vector3 f = view.transform.forward;
        var prop = Instantiate(projectileVisual, view.transform.position + f * .85f, Quaternion.identity);
        prop.transform.localScale *= 2.2f;
        var localCollider = prop.GetComponent<Collider>();
        if (localCollider != null)
            foreach (var c in player.GetComponentsInChildren<Collider>()) Physics.IgnoreCollision(c, localCollider);
        if (prop.TryGetComponent<Rigidbody>(out var body))
        {
            body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = f * 8.5f + Vector3.up * 3.0f;
        }
        StartCoroutine(Burst(prop));
        return true;
    }

    IEnumerator Burst(GameObject prop)
    {
        yield return new WaitForSeconds(1.15f);
        if (prop != null)
        {
            var seen = new System.Collections.Generic.HashSet<Health>();
            foreach (var c in Physics.OverlapSphere(prop.transform.position, 3.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var target = c.GetComponentInParent<Health>();
                if (target != null && target.CompareTag("Enemy") && target.GetComponent<Gate>() == null && seen.Add(target))
                {
                    if (target.TryGetComponent<Damageable>(out var damageable))
                        damageable.InflictDamage(10f, false, gameObject);
                    else
                        target.TakeDamage(10f, gameObject);
                }
            }
            Destroy(prop);
        }
        throwInFlight = false;
    }

    void ContinueToLevelOne()
    {
        if (leaving || string.IsNullOrWhiteSpace(nextScene) || !Application.CanStreamedLevelBeLoaded(nextScene)) return;
        leaving = true;
        StartCoroutine(LoadNext());
    }

    IEnumerator LoadNext()
    {
        yield return new WaitForSeconds(.7f);
        SceneManager.LoadScene(nextScene);
    }
}
