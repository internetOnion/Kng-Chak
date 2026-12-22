using UnityEngine;

namespace KngChak.Data
{
    [CreateAssetMenu(menuName = "Kng Chak/Arena Config")]
    public class ArenaConfig : ScriptableObject
    {
        [Header("Planet")]
        [field: SerializeField] public float PlanetRadius { get; private set; } = 10f;
        [field: SerializeField] public float OrbitBandTop { get; private set; } = 4.5f; // height above the surface; flying below it locks the ship into orbit
        [field: SerializeField] public float OrbitTrackHeight { get; private set; } = 2.6f; // height the locked ship circles at, and the lowest it can fly

        [Header("Arena")]
        [field: SerializeField] public float ArenaRadius { get; private set; } = 66f;
        [field: SerializeField] public float EdgeShowDist { get; private set; } = 8f;

        [Header("Camera")]
        [field: SerializeField] public float CamView { get; private set; } = 35f;
        [field: SerializeField] public float CamNear { get; private set; } = 15f; // ship closer than this to the planet's centre: camera stays on the planet
        [field: SerializeField] public float CamFar { get; private set; } = 30f; // ship farther than this: camera centres on the ship
        [field: SerializeField] public float CamPlanetShow { get; private set; } = 0.35f; // at least this fraction of the planet's width always stays on screen

        /// <summary>Top of the orbit band, from the planet's centre.</summary>
        public float OrbitRadius => PlanetRadius + OrbitBandTop;

        /// <summary>The track a locked ship follows, from the planet's centre.</summary>
        public float OrbitTrackRadius => PlanetRadius + OrbitTrackHeight;

        // Runs when a value is changed in the Inspector: keep values that only make sense together valid.
        private void OnValidate()
        {
            CamFar = Mathf.Max(CamFar, CamNear + 0.01f);   // the camera blend needs Near < Far
            OrbitTrackHeight = Mathf.Clamp(OrbitTrackHeight, 0f, OrbitBandTop); // the track lies inside the band
            CamPlanetShow = Mathf.Clamp01(CamPlanetShow);   // a fraction: 0 to 1
            EdgeShowDist = Mathf.Max(EdgeShowDist, 0.01f);  // the edge fade divides by this
        }
    }
}