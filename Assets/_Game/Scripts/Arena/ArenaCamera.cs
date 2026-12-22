using KngChak.Data;
using KngChak.Ship;
using UnityEngine;

namespace KngChak.Arena
{
    [RequireComponent(typeof(Camera))]
    public class ArenaCamera : MonoBehaviour
    {
        [SerializeField] private ArenaConfig _arena;
        [SerializeField] private ShipController _ship;

        private Camera _cam;

        private void Awake() => _cam = GetComponent<Camera>();

        private void LateUpdate()
        {
            // CamView = world units from the screen centre to the NEARER edge, on any screen shape
            _cam.orthographicSize = _arena.CamView / Mathf.Min(1f, _cam.aspect);

            float halfH = _cam.orthographicSize;
            Vector2 look = LookPoint(_ship.transform.position, _arena, halfH * _cam.aspect, halfH);

            transform.position = new Vector3(look.x, look.y, transform.position.z); // pan only: no rotation, keep the camera's z
        }

        /// <summary>
        /// Where the camera looks for a ship at <paramref name="shipPos"/> (the planet is at 0,0):
        /// the planet up to CamNear, the ship from CamFar on, and a smooth blend in between.
        /// <paramref name="halfW"/> and <paramref name="halfH"/> are half the view's size in world units.
        /// </summary>
        public static Vector2 LookPoint(Vector2 shipPos, ArenaConfig arena, float halfW, float halfH)
        {
            // how far toward the ship to look: 0 = on the planet, 1 = on the ship
            float u = Mathf.InverseLerp(arena.CamNear, arena.CamFar, shipPos.magnitude);
            Vector2 look = shipPos * Mathf.SmoothStep(0f, 1f, u);

            // leash: keep at least CamPlanetShow of the planet's width on screen
            float r = arena.PlanetRadius;
            float keep = 2f * r * arena.CamPlanetShow;   // planet width that must stay visible
            look.x = Mathf.Clamp(look.x, -(halfW + r - keep), halfW + r - keep);
            look.y = Mathf.Clamp(look.y, -(halfH + r - keep), halfH + r - keep);
            return look;
        }
    }
}