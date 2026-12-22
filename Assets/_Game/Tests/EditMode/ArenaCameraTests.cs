using System.Reflection;
using KngChak.Arena;
using KngChak.Data;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    /// <summary>
    /// Where the camera looks as the ship flies out: the planet up to CamNear, the ship from CamFar on.
    /// </summary>
    public class ArenaCameraTests
    {
        private const float Near = 15f;
        private const float Far = 30f;
        private const float PlanetRadius = 10f;
        private const float PlanetShow = 0.35f;
        private const float Wide = 1000f; // a view so big that the planet leash never pulls

        private static readonly Vector2 Direction = new Vector2(0.6f, -0.8f); // length 1

        private ArenaConfig _arena;

        [SetUp]
        public void SetUp()
        {
            _arena = ScriptableObject.CreateInstance<ArenaConfig>();
            Set("CamNear", Near);
            Set("CamFar", Far);
            Set("PlanetRadius", PlanetRadius);
            Set("CamPlanetShow", PlanetShow);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_arena);

        [TestCase(0f)]
        [TestCase(10f)]
        [TestCase(Near)]
        public void Looks_at_the_planet_when_the_ship_is_near(float distance) =>
            Assert.AreEqual(0f, Look(distance).magnitude, 1e-3f);

        [TestCase(Far)]
        [TestCase(50f)]
        public void Looks_at_the_ship_when_it_is_far(float distance) =>
            Assert.AreEqual(0f, Vector2.Distance(Direction * distance, Look(distance)), 1e-3f);

        [Test]
        public void Looks_halfway_to_the_ship_midway_between_near_and_far()
        {
            float mid = (Near + Far) / 2f;
            Assert.AreEqual(0f, Vector2.Distance(Direction * mid / 2f, Look(mid)), 1e-3f);
        }

        [Test]
        public void Moves_out_smoothly_between_near_and_far()
        {
            const float step = 0.1f;
            float last = Look(Near).magnitude;
            for (float distance = Near + step; distance < Far; distance += step)
            {
                float now = Look(distance).magnitude;
                Assert.Greater(now, last, $"went back at {distance}");
                Assert.Less(now - last, 0.5f, $"jumped at {distance}");
                last = now;
            }
        }

        [TestCase(1f, 0f)]
        [TestCase(-1f, 0f)]
        [TestCase(0f, 1f)]
        [TestCase(0f, -1f)]
        public void Keeps_part_of_the_planet_on_screen(float x, float y)
        {
            const float halfW = 60f, halfH = 35f;
            var side = new Vector2(x, y);

            Vector2 look = ArenaCamera.LookPoint(side * 200f, _arena, halfW, halfH);

            // from the planet's far side to the screen edge that is cutting it off
            float half = x != 0f ? halfW : halfH;
            float visible = PlanetRadius + half - Vector2.Dot(look, side);
            Assert.AreEqual(2f * PlanetRadius * PlanetShow, visible, 1e-3f);
        }

        private Vector2 Look(float distance) => ArenaCamera.LookPoint(Direction * distance, _arena, Wide, Wide);

        private void Set(string property, float value)
        {
            var field = typeof(ArenaConfig).GetField($"<{property}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"no {property} on ArenaConfig");
            field.SetValue(_arena, value);
        }
    }
}
