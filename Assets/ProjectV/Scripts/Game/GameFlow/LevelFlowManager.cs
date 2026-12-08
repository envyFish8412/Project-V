/***
  Thin level coordinator that sequences scene EncounterZones and tracks
  global win/lose state and squad reinforcement cooldowns.
***/

using System;
using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;

public class LevelFlowManager : MonoBehaviour
{
    public enum GameState { Playing, LevelVictory, GameVictory, GameOver }

    public static LevelFlowManager Instance { get; private set; }

    [Header("Zones (in progression order)")]
    public List<EncounterZone> zones = new List<EncounterZone>();

    [Tooltip("If true, completing the last zone triggers Game Victory.")]
    public bool isFinalBattle;

    [Header("Squad Reinforcements")]
    [Tooltip("Seconds after a squad unit dies before a reinforcement is allowed.")]
    [Min(0f)] public float reinforceCooldown = 15f;

    [Header("Runtime State (read-only)")]
    [SerializeField] private GameState state = GameState.Playing;
    [SerializeField] private int zoneIndex;
    [SerializeField] private int pendingReinforcements;
    [SerializeField] private List<float> reinforceReadyTimes = new List<float>();

    public GameState State => state;
    public int ZoneIndex => zoneIndex;
    public int PendingReinforcements => pendingReinforcements;

    public event Action<int> OnZoneCleared;
    public event Action<int> OnZoneCompleted;
    public event Action OnLevelVictory;
    public event Action OnGameVictory;
    public event Action OnGameOver;
    public event Action OnReinforcementAvailable;

    private void Awake()
    {
        Instance = this;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player && player.TryGetComponent<Health>(out _) && !player.TryGetComponent<IDamageable>(out _))
            player.AddComponent<ArtPlayerDamageBridge>();
    }

    private void OnEnable()
    {
        UnitControl.AnyDied += HandleSquadUnitDied;
        EventManager.AddListener<PlayerDeathEvent>(HandlePlayerDied);

        foreach (EncounterZone zone in zones)
        {
            if (zone == null) continue;
            zone.OnEnemiesCleared += HandleZoneCleared;
            zone.OnCompleted += HandleZoneCompleted;
        }
    }

    private void OnDisable()
    {
        UnitControl.AnyDied -= HandleSquadUnitDied;
        EventManager.RemoveListener<PlayerDeathEvent>(HandlePlayerDied);

        foreach (EncounterZone zone in zones)
        {
            if (zone == null) continue;
            zone.OnEnemiesCleared -= HandleZoneCleared;
            zone.OnCompleted -= HandleZoneCompleted;
        }

        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (zones == null || zones.Count == 0)
        {
            Debug.LogError("[GameFlow] No EncounterZones assigned.");
            enabled = false;
            return;
        }

        StartZone(0);
    }

    private void Update()
    {
        if (state == GameState.GameOver) return;
        TickReinforcements();
    }

    private void StartZone(int index)
    {
        zoneIndex = index;
        state = GameState.Playing;

        EncounterZone zone = zones[zoneIndex];
        if (zone == null)
        {
            Debug.LogWarning($"[GameFlow] Zone at index {zoneIndex} is null, advancing.");
            AdvanceOrWin();
            return;
        }

        zone.Arm();
    }

    private void HandleZoneCleared(EncounterZone zone)
    {
        int index = zones.IndexOf(zone);
        if (index >= 0) OnZoneCleared?.Invoke(index);
    }

    private void HandleZoneCompleted(EncounterZone zone)
    {
        if (state != GameState.Playing) return;
        int index = zones.IndexOf(zone);
        if (index != zoneIndex) return;

        OnZoneCompleted?.Invoke(index);
        AdvanceOrWin();
    }

    private void AdvanceOrWin()
    {
        if (zoneIndex + 1 < zones.Count)
        {
            StartZone(zoneIndex + 1);
        }
        else
        {
            LevelVictory();
        }
    }

    // ---------- Death handlers ----------

    private void HandlePlayerDied(PlayerDeathEvent evt)
    {
        if (state != GameState.Playing) return;
        GameOver();
    }

    private void HandleSquadUnitDied(UnitControl unit)
    {
        if (state != GameState.Playing) return;
        if (unit != null && unit.CompareTag("Unit"))
        {
            Debug.Log($"[GameFlow] Squad member {unit.name} died - reinforcement in {reinforceCooldown}s");
            reinforceReadyTimes.Add(Time.time + reinforceCooldown);
        }
    }

    // ---------- Reinforcements ----------

    private void TickReinforcements()
    {
        for (int i = reinforceReadyTimes.Count - 1; i >= 0; i--)
        {
            if (Time.time < reinforceReadyTimes[i]) continue;
            reinforceReadyTimes.RemoveAt(i);
            pendingReinforcements++;
            Debug.Log($"[GameFlow] Reinforcement available ({pendingReinforcements})");
            OnReinforcementAvailable?.Invoke();
        }
    }

    public bool TryConsumeReinforcement()
    {
        if (pendingReinforcements <= 0) return false;
        pendingReinforcements--;
        return true;
    }

    // ---------- End states ----------

    private void LevelVictory()
    {
        state = GameState.LevelVictory;
        OnLevelVictory?.Invoke();

        if (isFinalBattle) GameVictory();
    }

    private void GameVictory()
    {
        state = GameState.GameVictory;
        OnGameVictory?.Invoke();
    }

    private void GameOver()
    {
        if (state == GameState.GameOver) return;
        state = GameState.GameOver;

        if (zoneIndex >= 0 && zoneIndex < zones.Count && zones[zoneIndex] != null)
        {
            zones[zoneIndex].StopEncounter();
        }

        OnGameOver?.Invoke();
    }
}
