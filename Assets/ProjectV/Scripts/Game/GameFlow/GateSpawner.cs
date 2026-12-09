using System;
using System.Collections;
using System.Collections.Generic;
using Unity.FPS.Game;
using UnityEngine;
using UnityEngine.AI;


/// Attached to a Gate to turn it into an active reinforcement source while breakable.
/// Destroying the gate cuts off further spawns automatically.

[RequireComponent(typeof(Gate))]
public class GateSpawner : MonoBehaviour
{
    [Header("Enemy")]
    [SerializeField] private GameObject enemyPrefab;
    [Tooltip("Optional spawn points in front of the gate. Leave empty to spawn at a forward offset from the gate.")]
    [SerializeField] private Transform[] spawnPoints;
    [Tooltip("Used when spawnPoints is empty: distance along gate forward to place spawns.")]
    [SerializeField] private float spawnForwardOffset = 2f;

    [Header("Reinforcement Pacing")]
    [Tooltip("Enemies spawned per reinforcement batch.")]
    [SerializeField, Min(1)] private int batchCount = 2;
    [Tooltip("Seconds to wait after the gate becomes breakable before the first batch spawns.")]
    [SerializeField, Min(0f)] private float initialDelay = 1f;
    [Tooltip("Seconds between reinforcement batches while the gate is alive.")]
    [SerializeField, Min(0.1f)] private float repeatInterval = 8f;
    [Tooltip("Seconds between individual enemies inside the same batch.")]
    [SerializeField, Min(0f)] private float spawnSpacing = 0.5f;
    [Tooltip("Max alive enemies from this gate at once (0 = unlimited, still respects EncounterZone.maxConcurrentAlive).")]
    [SerializeField, Min(0)] private int maxAliveFromGate = 6;

    [Header("On Gate Destroyed")]
    [Tooltip("If true, remaining enemies spawned by this gate are killed when the gate is destroyed.")]
    [SerializeField] private bool killSpawnedOnGateDestroyed = false;

    private readonly HashSet<Health> spawnedAlive = new HashSet<Health>();
    private Gate gate;
    private Coroutine spawnRoutine;
    private int nextPointIndex;

    private void Awake()
    {
        gate = GetComponent<Gate>();
    }

    public void BeginSpawning(Func<int> getZoneAliveCount, int zoneMaxConcurrentAlive, Action<Health> onEnemySpawned)
    {
        if (enemyPrefab == null) return;
        StopSpawning();
        spawnRoutine = StartCoroutine(SpawnLoop(getZoneAliveCount, zoneMaxConcurrentAlive, onEnemySpawned));
    }

    public void StopSpawning()
    {
        if (spawnRoutine != null)
        {
            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }

    public void HandleGateDestroyed()
    {
        StopSpawning();
        if (!killSpawnedOnGateDestroyed) return;

        // Copy to avoid modifying the set while Kill() triggers OnDie callbacks.
        List<Health> toKill = new List<Health>(spawnedAlive);
        spawnedAlive.Clear();

        foreach (Health enemy in toKill)
        {
            if (enemy != null && enemy.CurrentHealth > 0f)
            {
                enemy.Kill();
            }
        }
    }

    private IEnumerator SpawnLoop(Func<int> getZoneAliveCount, int zoneMaxConcurrentAlive, Action<Health> onEnemySpawned)
    {
        // Wait until the gate is actually breakable (works for both requireWavesClearedForGate = false and true).
        yield return new WaitUntil(() => gate == null || gate.IsBreakable);
        if (gate == null) yield break;

        if (initialDelay > 0f)
        {
            yield return new WaitForSeconds(initialDelay);
        }

        while (gate != null && gate.IsBreakable && (gate.Health == null || gate.Health.CurrentHealth > 0f))
        {
            for (int i = 0; i < batchCount; i++)
            {
                while (IsAtCapacity(getZoneAliveCount, zoneMaxConcurrentAlive))
                {
                    if (gate == null || !gate.IsBreakable) yield break;
                    yield return null;
                }

                if (gate == null || !gate.IsBreakable) yield break;

                SpawnOne(onEnemySpawned);

                if (spawnSpacing > 0f && i + 1 < batchCount)
                {
                    yield return new WaitForSeconds(spawnSpacing);
                }
            }

            yield return new WaitForSeconds(repeatInterval);
        }
    }

    private bool IsAtCapacity(Func<int> getZoneAliveCount, int zoneMaxConcurrentAlive)
    {
        spawnedAlive.RemoveWhere(e => e == null || e.CurrentHealth <= 0f);

        if (maxAliveFromGate > 0 && spawnedAlive.Count >= maxAliveFromGate)
        {
            return true;
        }

        if (zoneMaxConcurrentAlive > 0 && getZoneAliveCount != null && getZoneAliveCount() >= zoneMaxConcurrentAlive)
        {
            return true;
        }

        return false;
    }

    private void SpawnOne(Action<Health> onEnemySpawned)
    {
        GetSpawnPose(out Vector3 pos, out Quaternion rot);

        // Snap to nearest NavMesh so enemies never spawn stuck inside the gate collider.
        if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 3f, NavMesh.AllAreas))
        {
            pos = hit.position;
        }

        GameObject enemy = Instantiate(enemyPrefab, pos, rot);
        if (enemy.TryGetComponent<Health>(out var enemyHealth))
        {
            spawnedAlive.Add(enemyHealth);
            enemyHealth.OnDie += () => spawnedAlive.Remove(enemyHealth);
            onEnemySpawned?.Invoke(enemyHealth);
        }
    }

    private void GetSpawnPose(out Vector3 position, out Quaternion rotation)
    {
        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            for (int attempt = 0; attempt < spawnPoints.Length; attempt++)
            {
                Transform pt = spawnPoints[nextPointIndex % spawnPoints.Length];
                nextPointIndex++;
                if (pt != null)
                {
                    position = pt.position;
                    rotation = pt.rotation;
                    return;
                }
            }
        }

        position = transform.position + transform.forward * spawnForwardOffset;
        rotation = transform.rotation;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.85f);

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            foreach (Transform pt in spawnPoints)
            {
                if (pt == null) continue;
                Gizmos.DrawWireSphere(pt.position, 0.45f);
                Gizmos.DrawRay(pt.position, pt.forward * 1.1f);
            }
        }
        else
        {
            Vector3 fallbackPos = transform.position + transform.forward * spawnForwardOffset;
            Gizmos.DrawWireSphere(fallbackPos, 0.45f);
            Gizmos.DrawRay(fallbackPos, transform.forward * 1.1f);
        }
    }
}
