using Unity.VisualScripting;
using UnityEngine;

public class Spawner : MonoBehaviour
{

    public GameObject prefabToSpawn;
    public bool isSpawnning;


    [Tooltip("Time in seconds between spawn applications.")]
    [Min(0.01f)] public float spawnInterval = 0.2f;

    private float nextSpawnTime;

    private void FixedUpdate()
    {
        if (spawnInterval <= 0f) return;

        if (Time.time < nextSpawnTime) return;
        nextSpawnTime = Time.time + Mathf.Max(0.01f, spawnInterval);

        spawnObject(prefabToSpawn);
    }

    void spawnObject(GameObject obj)
    {
        Instantiate(
            obj,
            transform.position,
            transform.rotation
        );
    }

}
