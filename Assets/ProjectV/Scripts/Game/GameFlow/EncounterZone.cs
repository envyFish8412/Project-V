using System;
using System.Collections;
using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;

/// Self-contained encounter controller placed on a scene Zone object.
/// Automatically discovers child EnemySpawners, child pre-placed enemies, and child Gate.
public class EncounterZone : MonoBehaviour
{
    public enum WinCondition
    {
        DestroyGate,     // Zone completes when the gate is destroyed.
        ClearAllEnemies  // Zone completes as soon as all enemies in this zone are dead.
    }

    public enum ZoneState
    {
        Idle,
        Armed,
        Active,
        Completed
    }

    public string zoneName;

    [Header("Activation")]
    [Tooltip("If true, waits for the Player to enter a trigger Collider on this GameObject after the zone is armed.")]
    public bool waitForPlayerEnter = false;
    [Tooltip("If true, pre-placed enemy children start inactive and are enabled when this zone starts.")]
    public bool activatePrePlacedOnStart = true;

    [Header("Pacing")]
    [Tooltip("Max enemies alive in this zone at once (0 = unlimited). Spawning pauses until an enemy dies.")]
    [Min(0)] public int maxConcurrentAlive = 0;
    [Tooltip("Seconds to wait before the first wave spawns after this zone begins.")]
    [Min(0f)] public float initialWaveDelay = 0f;
    [Tooltip("Base delay in seconds after a wave's alive-threshold is met before spawning begins.")]
    [Min(0f)] public float delayBetweenWaves = 1.5f;

    [Header("Win Condition")]
    public WinCondition winCondition = WinCondition.DestroyGate;
    public bool requireWavesClearedForGate = true;
    [Tooltip("Optional override. Leave empty to auto-find a Gate component in children.")]
    public Gate gate;

    public ZoneState State { get; private set; } = ZoneState.Idle;
    public string DisplayName => string.IsNullOrEmpty(zoneName) ? gameObject.name : zoneName;

    public event Action<EncounterZone> OnEnemiesCleared;
    public event Action<EncounterZone> OnCompleted;

    private readonly HashSet<Health> aliveEnemies = new HashSet<Health>();
    private readonly List<Health> prePlacedEnemies = new List<Health>();
    private EnemySpawner[] spawners;
    private GateSpawner gateSpawner;
    private bool allEnemiesCleared;
    private Coroutine encounterRoutine;

    private void Awake()
    {
        if (gate == null)
        {
            gate = GetComponentInChildren<Gate>(true);
        }

        if (gate != null)
        {
            gateSpawner = gate.GetComponent<GateSpawner>();
        }

        spawners = GetComponentsInChildren<EnemySpawner>(false);
        CollectPrePlacedEnemies();

        if (activatePrePlacedOnStart)
        {
            foreach (Health enemy in prePlacedEnemies)
            {
                if (enemy != null) enemy.gameObject.SetActive(false);
            }
        }
    }

    private void OnEnable()
    {
        Gate.AnyDestroyed += HandleGateDestroyed;
    }

    private void OnDisable()
    {
        Gate.AnyDestroyed -= HandleGateDestroyed;
    }

    /// Called by LevelFlowManager when it is this zone's turn.
    public void Arm()
    {
        if (State != ZoneState.Idle) return;

        if (waitForPlayerEnter && HasTriggerCollider())
        {
            State = ZoneState.Armed;
            Debug.Log($"[Encounter] '{DisplayName}' armed - waiting for Player to enter");
            return;
        }

        BeginEncounter();
    }

    public void BeginEncounter()
    {
        if (State == ZoneState.Active || State == ZoneState.Completed) return;

        State = ZoneState.Active;
        allEnemiesCleared = false;
        aliveEnemies.Clear();

        Debug.Log($"[Encounter] '{DisplayName}' started");

        if (gate != null)
        {
            gate.SetBreakable(winCondition == WinCondition.DestroyGate && !requireWavesClearedForGate);
        }

        foreach (Health enemy in prePlacedEnemies)
        {
            if (enemy == null) continue;
            if (activatePrePlacedOnStart) enemy.gameObject.SetActive(true);
            RegisterEnemy(enemy);
        }

        encounterRoutine = StartCoroutine(RunEncounterRoutine());

        if (gateSpawner != null)
        {
            gateSpawner.BeginSpawning(GetAliveCount, maxConcurrentAlive, RegisterEnemy);
        }
    }

    public void StopEncounter()
    {
        if (gateSpawner != null)
        {
            gateSpawner.StopSpawning();
        }

        if (encounterRoutine != null)
        {
            StopCoroutine(encounterRoutine);
            encounterRoutine = null;
        }
        StopAllCoroutines();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (State != ZoneState.Armed) return;
        if (other.CompareTag("Player"))
        {
            BeginEncounter();
        }
    }

    private bool HasTriggerCollider()
    {
        foreach (Collider col in GetComponents<Collider>())
        {
            if (col.isTrigger) return true;
        }
        return false;
    }

    private void CollectPrePlacedEnemies()
    {
        prePlacedEnemies.Clear();
        foreach (Health health in GetComponentsInChildren<Health>(true))
        {
            if (health == null) continue;
            if (health.GetComponent<Gate>() != null) continue;
            if (health.CompareTag("Unit") || health.CompareTag("Player")) continue;
            // Enemy = 0, Friendly/Player = 1 (see UnitControl.Awake)
            if (health.TryGetComponent<Actor>(out var actor) && actor.Affiliation != 0) continue;

            prePlacedEnemies.Add(health);
        }
    }

    private void RegisterEnemy(Health enemyHealth)
    {
        if (enemyHealth == null) return;
        if (aliveEnemies.Add(enemyHealth))
        {
            enemyHealth.OnDie += () =>
            {
                aliveEnemies.Remove(enemyHealth);
                // Static targets (e.g. tutorial targets) have no UnitControl or Gate to destroy them.
                if (enemyHealth != null && !enemyHealth.TryGetComponent<UnitControl>(out _) && !enemyHealth.TryGetComponent<Gate>(out _))
                {
                    Destroy(enemyHealth.gameObject);
                }
            };
        }
    }

    private int GetAliveCount()
    {
        aliveEnemies.RemoveWhere(e => e == null || e.CurrentHealth <= 0f);
        return aliveEnemies.Count;
    }

    private IEnumerator RunEncounterRoutine()
    {
        // Group child spawners by waveNumber in ascending order.
        SortedDictionary<int, List<EnemySpawner>> waveMap = new SortedDictionary<int, List<EnemySpawner>>();
        foreach (EnemySpawner spawner in spawners)
        {
            if (spawner == null || !spawner.isActiveAndEnabled || spawner.enemyPrefab == null) continue;
            if (!waveMap.TryGetValue(spawner.waveNumber, out var list))
            {
                list = new List<EnemySpawner>();
                waveMap[spawner.waveNumber] = list;
            }
            list.Add(spawner);
        }

        if (waveMap.Count > 0 && initialWaveDelay > 0f)
        {
            yield return new WaitForSeconds(initialWaveDelay);
        }

        bool isFirstWave = true;
        foreach (KeyValuePair<int, List<EnemySpawner>> kvp in waveMap)
        {
            int waveNumber = kvp.Key;
            List<EnemySpawner> waveSpawners = kvp.Value;

            // Use the highest triggerWhenAliveAtMost configured among spawners in this wave.
            int threshold = 0;
            foreach (EnemySpawner s in waveSpawners)
            {
                if (s.triggerWhenAliveAtMost > threshold) threshold = s.triggerWhenAliveAtMost;
            }

            yield return new WaitUntil(() => GetAliveCount() <= threshold);

            if (!isFirstWave && delayBetweenWaves > 0f)
            {
                yield return new WaitForSeconds(delayBetweenWaves);
            }
            isFirstWave = false;

            Debug.Log($"[Encounter] '{DisplayName}' spawning wave {waveNumber} ({waveSpawners.Count} spawners)");

            int pending = 0;
            foreach (EnemySpawner spawner in waveSpawners)
            {
                pending++;
                StartCoroutine(RunSpawnerWrapper(spawner, () => pending--));
            }

            yield return new WaitUntil(() => pending <= 0);
        }

        yield return new WaitUntil(() => GetAliveCount() == 0);
        HandleAllEnemiesCleared();
    }

    private IEnumerator RunSpawnerWrapper(EnemySpawner spawner, Action onDone)
    {
        yield return spawner.SpawnRoutine(GetAliveCount, maxConcurrentAlive, RegisterEnemy);
        onDone?.Invoke();
    }

    private void HandleAllEnemiesCleared()
    {
        if (State != ZoneState.Active || allEnemiesCleared) return;
        allEnemiesCleared = true;

        Debug.Log($"[Encounter] '{DisplayName}' cleared - all enemies eliminated");
        OnEnemiesCleared?.Invoke(this);

        if (winCondition == WinCondition.ClearAllEnemies)
        {
            CompleteZone();
            return;
        }

        if (gate != null)
        {
            gate.SetBreakable(true);
            Debug.Log($"[Encounter] '{DisplayName}' gate is now breakable");
        }
        else
        {
            CompleteZone();
        }
    }

    private void HandleGateDestroyed(Gate destroyedGate)
    {
        if (State != ZoneState.Active) return;
        if (destroyedGate == null || destroyedGate != gate) return;

        if (winCondition == WinCondition.DestroyGate && destroyedGate.IsBreakable)
        {
            if (gateSpawner != null)
            {
                gateSpawner.HandleGateDestroyed();
            }
            CompleteZone();
        }
    }

    private void CompleteZone()
    {
        if (State == ZoneState.Completed) return;
        State = ZoneState.Completed;
        StopEncounter();

        Debug.Log($"[Encounter] '{DisplayName}' completed");
        OnCompleted?.Invoke(this);
    }
}
