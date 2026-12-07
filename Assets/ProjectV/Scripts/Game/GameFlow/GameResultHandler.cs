

using Unity.FPS.Game;
using UnityEngine;

// Hands level results to the FPS GameFlowManager (win/lose scenes, fade, audio)
[RequireComponent(typeof(LevelFlowManager))]
public class GameResultHandler : MonoBehaviour
{
    [SerializeField] private BoxCollider extractionZone;

    private LevelFlowManager flow;
    private Health extractionPlayer;
    private bool waitingForExtraction;

    private void Awake()
    {
        flow = GetComponent<LevelFlowManager>();
    }

    private void Start()
    {
        var artFlow = FindAnyObjectByType<Unity.FPS.Game.GameFlowManager>();
        if (artFlow != null) artFlow.UseCampaignResultNavigation = true;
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
        // The practice range owns the tutorial handoff and must not also trigger the win screen.
        if (TryGetComponent<TutorialPracticeRange>(out _)) return;
        if (extractionZone == null)
        {
            EventManager.Broadcast(Events.AllObjectivesCompletedEvent);
            return;
        }

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null && player.TryGetComponent(out extractionPlayer))
            waitingForExtraction = true;
    }

    private void Update()
    {
        if (!waitingForExtraction || Time.timeScale <= 0f ||
            extractionPlayer == null || extractionPlayer.CurrentHealth <= 0f) return;

        Vector3 playerCenter = extractionPlayer.transform.position + Vector3.up * .75f;
        if (!extractionZone.bounds.Contains(playerCenter)) return;

        waitingForExtraction = false;
        EventManager.Broadcast(Events.AllObjectivesCompletedEvent);
    }

    private void HandleGameVictory()
    {
        Debug.Log("[GameResult] GAME VICTORY - the war is over");
    }

    private void HandleGameOver()
    {
        Debug.Log("[GameResult] GAME OVER");
    }
}
