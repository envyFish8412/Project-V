

using Unity.FPS.Game;
using UnityEngine;

// Hands level results to the FPS GameFlowManager (win/lose scenes, fade, audio)
[RequireComponent(typeof(LevelFlowManager))]
public class GameResultHandler : MonoBehaviour
{
    private LevelFlowManager flow;

    private void Awake()
    {
        flow = GetComponent<LevelFlowManager>();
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

    private void HandleLevelVictory()
    {
        Debug.Log("[GameResult] LEVEL VICTORY");
        EventManager.Broadcast(Events.AllObjectivesCompletedEvent);
    }

    private void HandleGameVictory()
    {
        Debug.Log("[GameResult] GAME VICTORY - the war is over"); // TODO: ending screen
    }

    private void HandleGameOver()
    {
        Debug.Log("[GameResult] GAME OVER");
    }
}
