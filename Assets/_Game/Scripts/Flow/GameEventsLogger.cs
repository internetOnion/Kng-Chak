using KngChak.Data;
using UnityEngine;

namespace KngChak.Flow
{
    /// <summary>
    /// Debug-only listener that logs all GameEvents to the console.
    /// Attach to any GameObject in the test scene to verify the hub works.
    /// Remove (or disable) before shipping.
    /// </summary>
    public class GameEventsLogger : MonoBehaviour
    {
        void OnEnable()
        {
            GameEvents.OnRockBroken += LogRockBroken;
            GameEvents.OnRockPrimed += LogRockPrimed;
            GameEvents.OnRockLanded += LogRockLanded;
            GameEvents.OnScoreAdded += LogScoreAdded;
            GameEvents.OnPlanetHit += LogPlanetHit;
            GameEvents.OnWaveStarted += LogWaveStarted;
            GameEvents.OnWaveCleared += LogWaveCleared;
            GameEvents.OnGameOver += LogGameOver;
            GameEvents.OnRunStarted += LogRunStarted;
            GameEvents.OnPlanetHPChanged += LogPlanetHPChanged;
        }

        void OnDisable()
        {
            GameEvents.OnRockBroken -= LogRockBroken;
            GameEvents.OnRockPrimed -= LogRockPrimed;
            GameEvents.OnRockLanded -= LogRockLanded;
            GameEvents.OnScoreAdded -= LogScoreAdded;
            GameEvents.OnPlanetHit -= LogPlanetHit;
            GameEvents.OnWaveStarted -= LogWaveStarted;
            GameEvents.OnWaveCleared -= LogWaveCleared;
            GameEvents.OnGameOver -= LogGameOver;
            GameEvents.OnRunStarted -= LogRunStarted;
            GameEvents.OnPlanetHPChanged -= LogPlanetHPChanged;
        }

        void LogRockBroken(BreakKind kind, RockTypeDefinition rockType, Vector2 position) =>
            Debug.Log($"[GameEvents] RockBroken ({kind}, {(rockType != null ? rockType.DisplayName : "no type")}, {position})");
        void LogRockPrimed() => Debug.Log("[GameEvents] RockPrimed");
        void LogRockLanded() => Debug.Log("[GameEvents] RockLanded");
        void LogScoreAdded(int points) => Debug.Log($"[GameEvents] ScoreAdded ({points})");
        void LogPlanetHit(int damage) => Debug.Log($"[GameEvents] PlanetHit ({damage})");
        void LogWaveStarted(int waveNumber) => Debug.Log($"[GameEvents] WaveStarted ({waveNumber})");
        void LogWaveCleared() => Debug.Log("[GameEvents] WaveCleared");
        void LogGameOver() => Debug.Log("[GameEvents] GameOver");
        void LogRunStarted() => Debug.Log("[GameEvents] RunStarted");
        void LogPlanetHPChanged(int hp) => Debug.Log($"[GameEvents] PlanetHPChanged ({hp})");
    }
}
