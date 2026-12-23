using UnityEngine;

namespace KngChak.Data
{
    /// <summary>
    /// The waves of one emergency call, in the order they are played.
    /// The position in the list is the wave number, so the first wave is wave 1.
    /// WaveDirector plays it.
    /// </summary>
    [CreateAssetMenu(fileName = "RunDefinition", menuName = "Kng Chak/Run Definition")]
    public class RunDefinition : ScriptableObject
    {
        [field: SerializeField] public WaveDefinition[] Waves { get; private set; } = new WaveDefinition[0];
        [field: SerializeField] public EndlessConfig Endless { get; private set; } // the waves after a win, when the player keeps going; empty: the run has none
    }
}
