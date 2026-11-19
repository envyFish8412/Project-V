

using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(GameFlowManager))]
public class GameResultHandler : MonoBehaviour
{
    [Tooltip("Seconds after Game Over before the level restarts from the first zone.")]
    [Min(0f)] public float restartDelay = 2f;

    [Header("Do not change")]
    [SerializeField] bool restartPending;
    [SerializeField] float restartTime;

    private GameFlowManager flow;

    private void Awake()
    {
        flow = GetComponent<GameFlowManager>();
    }

    private void OnEnable()
    {
        flow.OnLevelVictory += HandleLevelVictory;
        flow.OnGameVictory += HandleGameVictory;
        flow.OnGameOver += HandleGameOver;
    }

    private void OnDisable()
    {
        flow.OnLevelVictory -= HandleLevelVictory;
        flow.OnGameVictory -= HandleGameVictory;
        flow.OnGameOver -= HandleGameOver;
    }

    private void Update()
    {
        if (!restartPending || Time.time < restartTime) return;
        restartPending = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void HandleLevelVictory()
    {
        Debug.Log("[GameResult] LEVEL VICTORY"); // TODO: victory screen
    }

    private void HandleGameVictory()
    {
        Debug.Log("[GameResult] GAME VICTORY - the war is over"); // TODO: ending screen
    }

    private void HandleGameOver()
    {
        Debug.Log($"[GameResult] GAME OVER - restarting level in {restartDelay}s"); // TODO: game over screen
        restartPending = true;
        restartTime = Time.time + restartDelay;
    }
}
