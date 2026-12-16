using KngChak.Data;
using UnityEngine;

namespace KngChak.Flow
{
    /// <summary>
    /// Counts what happened in this run for the results screen: wave reached, score, rocks broken and PERFECTs.
    /// Call Attach to listen to GameEvents and Detach to stop; the handlers are public so tests can drive them.
    /// </summary>
    public class RunStats
    {
        public int Wave { get; private set; }
        public int Score { get; private set; }
        public int Breaks { get; private set; }
        public int Perfects { get; private set; }

        public void Attach()
        {
            Detach();
            GameEvents.OnRunStarted += Reset;
            GameEvents.OnWaveStarted += WaveStarted;
            GameEvents.OnScoreAdded += ScoreAdded;
            GameEvents.OnRockBroken += RockBroken;
        }

        public void Detach()
        {
            GameEvents.OnRunStarted -= Reset;
            GameEvents.OnWaveStarted -= WaveStarted;
            GameEvents.OnScoreAdded -= ScoreAdded;
            GameEvents.OnRockBroken -= RockBroken;
        }

        // Wave is left alone: WaveDirector starts wave 1 from the same RunStarted event,
        // so WaveStarted(1) may already have arrived.
        public void Reset()
        {
            Score = Breaks = Perfects = 0;
        }

        public void WaveStarted(int wave) => Wave = wave;

        public void ScoreAdded(int points) => Score += points;

        public void RockBroken(BreakKind kind, RockTypeDefinition type, Vector2 position)
        {
            Breaks++;
            if (kind == BreakKind.Perfect) Perfects++;
        }
    }
}
