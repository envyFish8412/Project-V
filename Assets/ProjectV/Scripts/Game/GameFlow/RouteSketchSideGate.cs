using UnityEngine;

/// Releases the optional lookout after the opening yard. Lookout enemies
/// only spawn when the player scouts the upper route and never gate the exit.
public sealed class RouteSketchSideGate : MonoBehaviour
{
    [SerializeField] LevelFlowManager flow;
    [SerializeField] GameObject sideGate;
    [SerializeField] Transform player;
    [SerializeField] Transform lookoutEntry;
    [SerializeField] GameObject lookoutEnemyPrefab;
    [SerializeField] Transform[] lookoutSpawns;
    bool unlocked;
    bool spawned;

    void OnEnable() { if (flow) flow.OnZoneCompleted += Release; }
    void OnDisable() { if (flow) flow.OnZoneCompleted -= Release; }

    void Release(int zone)
    {
        if (zone != 0) return;
        unlocked = true;
        if (sideGate) sideGate.SetActive(false);
    }

    void Update()
    {
        if (!unlocked || spawned || !flow || flow.State != LevelFlowManager.GameState.Playing ||
            !player || !lookoutEntry || !lookoutEnemyPrefab || lookoutSpawns == null)
            return;
        if ((player.position - lookoutEntry.position).sqrMagnitude > 16f) return;

        spawned = true;
        foreach (var point in lookoutSpawns)
            if (point) Instantiate(lookoutEnemyPrefab, point.position, point.rotation);
    }
}