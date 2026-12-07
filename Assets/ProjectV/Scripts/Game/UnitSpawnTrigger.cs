using UnityEngine;

[RequireComponent(typeof(Collider))]
public class UnitSpawnTrigger : MonoBehaviour
{
    [SerializeField] private GameObject unitPrefab;
    [SerializeField] private Transform spawnPoint;
    [SerializeField, Min(1)] private int count = 1;
    [SerializeField] private bool triggerOnce = true;

    bool triggered;

    void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    void OnTriggerEnter(Collider other)
    {
        if (triggered || unitPrefab == null || !other.CompareTag("Player")) return;
        triggered = triggerOnce;

        Transform point = spawnPoint != null ? spawnPoint : transform;
        for (int i = 0; i < count; i++)
            Instantiate(unitPrefab, point.position, point.rotation);
    }
}
