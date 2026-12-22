using KngChak.Flow;
using UnityEngine;

namespace KngChak.Sandbox
{
    /// <summary>
    /// Sandbox preview of the planet art (#82): the surface and buildings spin, the clouds spin faster,
    /// and one shield plate shows for each percent of shield.
    /// </summary>
    public class SandboxPlanetArt : MonoBehaviour
    {
        [SerializeField] private Transform _surface;
        [SerializeField] private Transform _buildings;
        [SerializeField] private Transform _clouds;
        [SerializeField] private GameObject[] _shieldPlates;

        [SerializeField] private float _spinDegPerSecond = 3f;
        [SerializeField] private float _cloudSpeed = 2f; // times the surface's spin

        private void OnEnable()
        {
            GameEvents.OnShieldChanged += ShowShield;
            ShowShield(0);
        }

        private void OnDisable() => GameEvents.OnShieldChanged -= ShowShield;

        private void Update()
        {
            float step = _spinDegPerSecond * Time.deltaTime;
            _surface.Rotate(0f, 0f, step);
            _buildings.Rotate(0f, 0f, step);
            _clouds.Rotate(0f, 0f, step * _cloudSpeed);
        }

        private void ShowShield(int percent)
        {
            for (int i = 0; i < _shieldPlates.Length; i++) _shieldPlates[i].SetActive(i < percent);
        }
    }
}
