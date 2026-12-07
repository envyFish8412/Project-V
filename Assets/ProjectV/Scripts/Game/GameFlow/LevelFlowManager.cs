/***
  Zone Clear    : all waves of the current zone are killed
                  (DestroyGate -> gate becomes breakable, ClearAllWaves -> zone complete)
  Zone Complete : win condition of the zone met -> next zone
  Level Victory : last zone completed
  Game Victory  : last zone of a final-battle level completed
  Game Over     : player dies (FPS PlayerDeathEvent; FPS GameFlowManager loads the lose scene)
  Squad Death   : a squad unit dies -> not a loss; a reinforcement is allowed after a cooldown
***/

using System;
using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;

public class LevelFlowManager : MonoBehaviour
{
    public enum GameState { Playing, LevelVictory, GameVictory, GameOver }

    [Serializable]
    public class ZoneSceneRefs
    {
        public Transform[] spawnPoints;
        [Tooltip("Needed if the zone's win condition is DestroyGate.")]
        public Gate gate;
    }

    public static LevelFlowManager Instance { get; private set; }

    [Header("Data")]
    public LevelData level;
    public List<ZoneSceneRefs> zoneRefs = new List<ZoneSceneRefs>();

    [Header("Do not change")]

    [Tooltip("Seconds after a squad unit dies before a reinforcement is allowed.")]
    [Min(0f)] public float reinforceCooldown = 15f;

    [Header("Do not change")]
    GameState state = GameState.Playing;

    [SerializeField] int zoneIndex;
    [SerializeField] int waveIndex;
    [SerializeField] bool wavesCleared;
    [SerializeField] bool waveScheduled;
    [SerializeField] float nextWaveTime;
    [SerializeField] int pendingReinforcements;
    [SerializeField] List<float> reinforceReadyTimes = new List<float>();

    public GameState State => state;
    public int ZoneIndex => zoneIndex;
    public int PendingReinforcements => pendingReinforcements;


    public event Action<int> OnZoneCleared;
    public event Action<int> OnZoneCompleted;
    public event Action OnLevelVictory;
    public event Action OnGameVictory;
    public event Action OnGameOver;
    public event Action OnReinforcementAvailable;

    private readonly HashSet<HealthAndDamage> aliveEnemies = new HashSet<HealthAndDamage>();
    private int spawnPointOffset;

    private LevelData.Zone CurrentZone => level.zones[zoneIndex];
    private Gate CurrentGate => zoneIndex < zoneRefs.Count ? zoneRefs[zoneIndex].gate : null;

    private void Awake()
    {
        Instance = this;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player && player.TryGetComponent<Health>(out _) && !player.TryGetComponent<IDamageable>(out _))
            player.AddComponent<ArtPlayerDamageBridge>();
    }

    private void OnEnable()
    {
        HealthAndDamage.AnyDied += HandleUnitDied;
        EventManager.AddListener<PlayerDeathEvent>(HandlePlayerDied);
    }

    private void OnDisable()
    {
        HealthAndDamage.AnyDied -= HandleUnitDied;
        EventManager.RemoveListener<PlayerDeathEvent>(HandlePlayerDied);
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        if (level == null || level.zones.Count == 0)
        {
            Debug.LogError("[GameFlow] No LevelData / zones assigned.");
            enabled = false;
            return;
        }
        StartZone(0);
    }

    private void Update()
    {
        if (state == GameState.GameOver) return;

        TickReinforcements();

        if (state != GameState.Playing || wavesCleared) return;

        // Waiting for the scheduled wave.
        if (waveScheduled)
        {
            if (Time.time < nextWaveTime) return;
            waveScheduled = false;
            SpawnNextWave();
            return;
        }

        // Also catches enemies removed without going through Die().
        aliveEnemies.RemoveWhere(e => e == null);
        if (aliveEnemies.Count == 0) ScheduleNextWave(CurrentZone.delayBetweenWaves);
    }

    // ---------- Zone / wave flow ----------

    private void StartZone(int index)
    {
        zoneIndex = index;
        waveIndex = 0;
        spawnPointOffset = 0;
        wavesCleared = false;
        waveScheduled = false;
        aliveEnemies.Clear();
        state = GameState.Playing;
        Debug.Log($"[GameFlow] Zone {zoneIndex + 1}/{level.zones.Count} '{CurrentZone.zoneName}' started");

        // Gate open from the start if the zone does not require clearing waves first.
        Gate gate = CurrentGate;
        if (gate != null)
            gate.SetBreakable(CurrentZone.winCondition == LevelData.ZoneWinCondition.DestroyGate &&
                              !CurrentZone.requireWavesClearedForGate);

        ScheduleNextWave(Mathf.Max(0f, CurrentZone.initialWaveDelay));
    }

    private void ScheduleNextWave(float delay)
    {
        if (waveIndex >= CurrentZone.waves.Count)
        {
            ZoneClear();
            return;
        }
        waveScheduled = true;
        nextWaveTime = Time.time + delay;
    }

    private void SpawnNextWave()
    {
        LevelData.Zone zone = CurrentZone;
        SpawnWave(zone.waves[waveIndex]);
        Debug.Log($"[GameFlow] Wave {waveIndex + 1}/{zone.waves.Count} spawned");
        waveIndex++;
    }

    private void SpawnWave(LevelData.Wave wave)
    {
        Transform[] points = zoneIndex < zoneRefs.Count ? zoneRefs[zoneIndex].spawnPoints : null;
        if (wave.enemyPrefab == null || points == null || points.Length == 0)
        {
            Debug.LogWarning($"[GameFlow] Zone {zoneIndex + 1}: missing enemy prefab or spawn points, wave skipped.");
            return;
        }

        for (int i = 0; i < wave.count; i++)
        {
            Transform p = points[(spawnPointOffset + i) % points.Length];
            GameObject enemy = Instantiate(wave.enemyPrefab, p.position, p.rotation);
            if (enemy.TryGetComponent<HealthAndDamage>(out var hnd)) aliveEnemies.Add(hnd);
        }
        spawnPointOffset = (spawnPointOffset + wave.count) % points.Length;
    }

    private void ZoneClear()
    {
        wavesCleared = true;
        Debug.Log($"[GameFlow] ZONE CLEAR ({zoneIndex + 1}) - all waves eliminated");
        OnZoneCleared?.Invoke(zoneIndex);

        if (CurrentZone.winCondition == LevelData.ZoneWinCondition.ClearAllWaves)
        {
            ZoneComplete();
            return;
        }

        // DestroyGate: open the gate now. No gate set up -> go straight to the next zone.
        Gate gate = CurrentGate;
        if (gate != null)
        {
            gate.SetBreakable(true);
            Debug.Log("[GameFlow] Gate is now breakable");
        }
        else ZoneComplete();
    }

    private void ZoneComplete()
    {
        Debug.Log($"[GameFlow] ZONE COMPLETE ({zoneIndex + 1})");
        OnZoneCompleted?.Invoke(zoneIndex);

        if (zoneIndex + 1 < level.zones.Count) StartZone(zoneIndex + 1);
        else LevelVictory();
    }


    // ---------- Death handlers ----------

    // Stops waves; the lose scene itself is handled by FPS GameFlowManager
    private void HandlePlayerDied(PlayerDeathEvent evt)
    {
        if (state != GameState.Playing) return;
        GameOver();
    }

    private void HandleUnitDied(HealthAndDamage unit)
    {
        if (state != GameState.Playing) return;

        // Gate destroyed while breakable -> zone complete.
        Gate gate = CurrentGate;
        if (gate != null && unit == gate.Health)
        {
            if (gate.IsBreakable && CurrentZone.winCondition == LevelData.ZoneWinCondition.DestroyGate)
                ZoneComplete();
            return;
        }

        if (aliveEnemies.Remove(unit)) return;

        // Squad unit died: not a loss, allow a reinforcement after the cooldown.
        if (unit.CompareTag("Unit"))
        {
            Debug.Log($"[GameFlow] Squad member {unit.name} died - reinforcement in {reinforceCooldown}s");
            reinforceReadyTimes.Add(Time.time + reinforceCooldown);
        }
    }

    // ---------- Reinforcements ----------

    private void TickReinforcements()
    {
        // One timestamp per dead squad member, so several deaths each get their own cooldown.
        for (int i = reinforceReadyTimes.Count - 1; i >= 0; i--)
        {
            if (Time.time < reinforceReadyTimes[i]) continue;
            reinforceReadyTimes.RemoveAt(i);
            pendingReinforcements++;
            Debug.Log($"[GameFlow] Reinforcement available ({pendingReinforcements})");
            OnReinforcementAvailable?.Invoke();
        }
    }

    /// Call from the squad spawn system when a reinforcement is used. Returns false if none available.
    public bool TryConsumeReinforcement()
    {
        if (pendingReinforcements <= 0) return false;
        pendingReinforcements--;
        return true;
    }

    // ---------- End states (decide + notify only; see GameResultHandler) ----------

    private void LevelVictory()
    {
        state = GameState.LevelVictory;
        OnLevelVictory?.Invoke();

        if (level.isFinalBattle) GameVictory();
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
        OnGameOver?.Invoke();
    }
}
