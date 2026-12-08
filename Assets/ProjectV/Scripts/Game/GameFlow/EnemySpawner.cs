using System;
using System.Collections;
using Unity.FPS.Game;
using UnityEngine;

/// Placed directly at a spawn location as a child of an EncounterZone.
/// The GameObject's transform IS the spawn point; EncounterZone discovers all child spawners automatically.
public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy")]
    public GameObject enemyPrefab;
    [Min(1)] public int count = 1;

    [Header("Timing")]
    [Tooltip("Which wave this spawner belongs to (spawners sharing a waveNumber run together).")]
    [Min(1)] public int waveNumber = 1;
    [Tooltip("Wait until alive enemies in the zone drop to or below this count before starting.")]
    [Min(0)] public int triggerWhenAliveAtMost = 0;
    [Tooltip("Delay after the wave triggers before this spawner spawns its first enemy.")]
    [Min(0f)] public float startDelay = 0f;
    [Tooltip("Seconds between each enemy spawned by this spawner (0 = all at once).")]
    [Min(0f)] public float spawnInterval = 0.7f;

    public IEnumerator SpawnRoutine(Func<int> getAliveCount, int maxConcurrentAlive, Action<Health> onEnemySpawned)
    {
        if (enemyPrefab == null || count <= 0) yield break;

        if (startDelay > 0f)
        {
            yield return new WaitForSeconds(startDelay);
        }

        for (int i = 0; i < count; i++)
        {
            while (maxConcurrentAlive > 0 && getAliveCount() >= maxConcurrentAlive)
            {
                yield return null;
            }

            GameObject enemy = Instantiate(enemyPrefab, transform.position, transform.rotation);
            if (enemy.TryGetComponent<Health>(out var enemyHealth))
            {
                onEnemySpawned?.Invoke(enemyHealth);
            }

            if (spawnInterval > 0f && i + 1 < count)
            {
                yield return new WaitForSeconds(spawnInterval);
            }
        }
    }

    private void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.35f, 0.2f, 0.75f);
        Gizmos.DrawWireSphere(transform.position, 0.45f);
        Gizmos.DrawRay(transform.position, transform.forward * 1.1f);
    }
}
