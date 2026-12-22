using KngChak.Flow;
using UnityEngine;

namespace KngChak.Arena
{
    /// <summary>
    /// Ember's looks (#82), on the Planet prefab: the surface and buildings spin, the clouds spin faster, and the
    /// shield ring shows one plate for each percent of shield. The shadow stays still, so the light always comes from the top left.
    /// </summary>
    public class PlanetArt : MonoBehaviour
    {
        public const int Plates = 25;               // a full ring; the shield caps at 25%
        private const float PlateRadius = 12.4f;    // from the planet's centre

        [SerializeField] private Transform _surface;
        [SerializeField] private Transform _buildings;
        [SerializeField] private Transform _clouds;
        [SerializeField] private SpriteRenderer _plate; // hidden; the ring is made of copies

        [SerializeField] private float _spinDegPerSecond = 3f;
        [SerializeField] private float _cloudSpeed = 2f; // times the surface's spin

        private GameObject[] _ring;

        /// <summary>How many shield plates are showing.</summary>
        public int PlatesShown { get; private set; }

        private void OnEnable()
        {
            GameEvents.OnShieldChanged += ShowShield;
        }

        private void OnDisable()
        {
            GameEvents.OnShieldChanged -= ShowShield;
        }

        private void Update()
        {
            float step = _spinDegPerSecond * Time.deltaTime;
            _surface.Rotate(0f, 0f, step);
            _buildings.Rotate(0f, 0f, step);
            _clouds.Rotate(0f, 0f, step * _cloudSpeed);
        }

        /// <summary>Shows one plate for each percent of shield, clockwise from the top.</summary>
        public void ShowShield(int percent)
        {
            if (_ring == null) MakeRing();
            PlatesShown = Mathf.Clamp(percent, 0, Plates);
            for (int i = 0; i < Plates; i++) _ring[i].SetActive(i < PlatesShown);
        }

        private void MakeRing()
        {
            _ring = new GameObject[Plates];
            for (int i = 0; i < Plates; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, -360f / Plates * i);
                SpriteRenderer plate = Instantiate(_plate, _plate.transform.parent);
                plate.transform.localRotation = turn;
                plate.transform.localPosition = turn * Vector3.up * PlateRadius;
                _ring[i] = plate.gameObject;
            }
        }
    }
}
