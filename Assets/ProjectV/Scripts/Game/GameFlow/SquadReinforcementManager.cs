using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Automatically reinforces missing squad members (Type A / B / C) when an EncounterZone is cleared,
/// and optionally heals surviving squad units so the player enters the next push with a full squad.
/// </summary>
public class SquadReinforcementManager : MonoBehaviour
{
    [System.Serializable]
    public struct SquadSlot
    {
        public squadType type;
        public GameObject prefab;
        [Min(0)] public int targetCount;
    }

    [Header("References")]
    [SerializeField] private LevelFlowManager flow;
    [SerializeField] private CommandProfile spawnCommand;

    [Header("Squad Roster")]
    [Tooltip("If enabled, automatically records how many units of each squadType exist at scene start as the target count.")]
    [SerializeField] private bool autoDetectInitialCounts = true;
    [SerializeField] private SquadSlot[] roster;

    [Header("Reinforcement Rules")]
    [Tooltip("Heal surviving squad units by this fraction of their MaxHealth on zone clear (0 = none, 1 = full).")]
    [SerializeField, Range(0f, 1f)] private float healSurvivorsRatio = 0.5f;
    [Tooltip("Radius around the player to search for a valid NavMesh spawn point.")]
    [SerializeField, Min(1f)] private float spawnRadius = 3.5f;
    [Tooltip("Skip reinforcement for zones before this index (useful in tutorials).")]
    [SerializeField, Min(0)] private int minZoneIndex = 0;

    private readonly Dictionary<squadType, int> targetCounts = new Dictionary<squadType, int>();

    private void Start()
    {
        InitializeTargetCounts();
    }

    private void InitializeTargetCounts()
    {
        targetCounts.Clear();
        if (roster == null) return;

        if (autoDetectInitialCounts)
        {
            GameObject[] initialUnits = GameObject.FindGameObjectsWithTag("Unit");
            for (int i = 0; i < initialUnits.Length; i++)
            {
                GameObject unit = initialUnits[i];
                if (unit == null || !unit.activeInHierarchy) continue;
                if (unit.TryGetComponent<UnitControl>(out var control))
                {
                    targetCounts.TryGetValue(control.squadType, out int count);
                    targetCounts[control.squadType] = count + 1;
                }
            }
        }

        // Fill from inspector targetCount if auto-detect is disabled or a slot has an explicit count when none were found
        for (int i = 0; i < roster.Length; i++)
        {
            SquadSlot slot = roster[i];
            if (!autoDetectInitialCounts)
            {
                targetCounts[slot.type] = Mathf.Max(0, slot.targetCount);
            }
            else if (!targetCounts.ContainsKey(slot.type))
            {
                targetCounts[slot.type] = 0;
            }
        }
    }

    private void OnEnable()
    {
        if (flow == null)
            flow = FindAnyObjectByType<LevelFlowManager>();

        if (flow != null)
            flow.OnZoneCleared += HandleZoneCleared;
    }

    private void OnDisable()
    {
        if (flow != null)
            flow.OnZoneCleared -= HandleZoneCleared;
    }

    private void HandleZoneCleared(int zoneIndex)
    {
        if (zoneIndex < minZoneIndex || roster == null || roster.Length == 0)
            return;

        ReinforceNow();
    }

    public void ReinforceNow()
    {
        if (roster == null || roster.Length == 0)
            return;

        if (targetCounts.Count == 0)
            InitializeTargetCounts();

        // 1. Count alive squad units per type and optionally heal survivors
        var aliveCounts = new Dictionary<squadType, int>();
        GameObject[] existingUnits = GameObject.FindGameObjectsWithTag("Unit");
        for (int i = 0; i < existingUnits.Length; i++)
        {
            GameObject unit = existingUnits[i];
            if (unit == null || !unit.activeInHierarchy) continue;

            if (unit.TryGetComponent<Health>(out var health))
            {
                if (health.CurrentHealth <= 0f) continue;

                if (healSurvivorsRatio > 0f && health.CurrentHealth < health.MaxHealth)
                {
                    health.Heal(health.MaxHealth * healSurvivorsRatio);
                }
            }

            if (unit.TryGetComponent<UnitControl>(out var control))
            {
                aliveCounts.TryGetValue(control.squadType, out int current);
                aliveCounts[control.squadType] = current + 1;
            }
        }

        // 2. Spawn the missing count for each roster slot near the player
        GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
        Transform playerTransform = playerObj != null ? playerObj.transform : null;
        Vector3 anchorPos = playerTransform != null ? playerTransform.position : transform.position;
        Quaternion spawnRot = playerTransform != null ? playerTransform.rotation : Quaternion.identity;

        int spawnedIndex = 0;
        for (int i = 0; i < roster.Length; i++)
        {
            SquadSlot slot = roster[i];
            if (slot.prefab == null) continue;

            targetCounts.TryGetValue(slot.type, out int desired);
            aliveCounts.TryGetValue(slot.type, out int alive);
            int missing = desired - alive;

            for (int m = 0; m < missing; m++)
            {
                Vector3 spawnPos = FindSpawnPosition(anchorPos, spawnedIndex);
                spawnedIndex++;

                GameObject spawned = Instantiate(slot.prefab, spawnPos, spawnRot);
                if (spawned.TryGetComponent<NavMeshAgent>(out var agent) && agent.isActiveAndEnabled)
                {
                    agent.Warp(spawnPos);
                }

                if (spawned.TryGetComponent<UnitControl>(out var control))
                {
                    control.squadType = slot.type;
                    if (spawnCommand != null)
                    {
                        control.ApplyOrder(UnitOrder.Create(spawnCommand, spawned.transform, spawnPos, playerTransform));
                    }
                }
            }
        }
    }

    private Vector3 FindSpawnPosition(Vector3 center, int slotIndex)
    {
        float baseAngle = (slotIndex * 120f + 150f) * Mathf.Deg2Rad;
        for (int attempt = 0; attempt < 6; attempt++)
        {
            float angle = baseAngle + attempt * 0.55f;
            float dist = Mathf.Lerp(1.6f, spawnRadius, attempt / 5f);
            Vector3 candidate = center + new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                return hit.position;
            }
        }

        if (NavMesh.SamplePosition(center, out NavMeshHit fallback, spawnRadius, NavMesh.AllAreas))
            return fallback.position;

        return center;
    }
}
