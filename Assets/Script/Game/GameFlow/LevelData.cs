using System;
using System.Collections.Generic;
using UnityEngine;

/// Defines a level: an ordered list of zones, each with its own waves and win/lose conditions.
[CreateAssetMenu(fileName = "LevelData", menuName = "Scriptable Objects/Level Data")]
public class LevelData : ScriptableObject
{
    public enum ZoneWinCondition
    {
        DestroyGate,   // Zone completes when the gate is destroyed.
        ClearAllWaves  // Zone completes as soon as every wave is wiped out (no gate needed).
    }

    [Serializable]
    public class Wave
    {
        public GameObject enemyPrefab;
        [Min(1)] public int count = 3;
    }

    [Serializable]
    public class Zone
    {
        public string zoneName = "Zone";

        [Header("Waves")]
        [Tooltip("The next wave starts after the previous one is wiped out.")]
        public List<Wave> waves = new List<Wave>();
        [Tooltip("Time to wait for the next wave")]
        [Min(0f)] public float delayBetweenWaves = 2f;
        [Tooltip("Time to look around before the first wave in this zone.")]
        [Min(0f)] public float initialWaveDelay;

        [Header("Win Condition")]
        public ZoneWinCondition winCondition = ZoneWinCondition.DestroyGate;
        public bool requireWavesClearedForGate = true;

        [Header("Lose Condition")]
        public bool failOnPlayerDeath = true;
    }

    public List<Zone> zones = new List<Zone>();

    [Tooltip("If true, completing this level is the final battle and triggers Game Victory.")]
    public bool isFinalBattle;
}
