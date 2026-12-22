using System.Linq;
using KngChak.Arena;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class BackdropTests
    {
        private Backdrop _backdrop;

        [SetUp]
        public void SetUp() => _backdrop = Object.Instantiate(Resources.Load<Backdrop>(Backdrop.PrefabPath));

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_backdrop.gameObject);

        // the camera can be as far out as the arena edge
        [TestCase(16f / 9f)]
        [TestCase(20f / 9f)]
        [TestCase(21f / 9f)]
        [TestCase(4f / 3f)]
        public void Every_layer_covers_the_screen_everywhere(float aspect)
        {
            const float halfHeight = 35f;
            foreach (Vector2 cam in new[] { Vector2.zero, new Vector2(66f, 0f), new Vector2(-47f, 47f), new Vector2(0f, -66f) })
                for (float time = 0f; time < 90f; time += 15f)
                {
                    _backdrop.Follow(cam, halfHeight, aspect, time);
                    foreach (var layer in _backdrop.GetComponentsInChildren<SpriteRenderer>())
                    {
                        Bounds b = layer.bounds;
                        Assert.LessOrEqual(b.min.x, cam.x - halfHeight * aspect + 0.01f, layer.name);
                        Assert.GreaterOrEqual(b.max.x, cam.x + halfHeight * aspect - 0.01f, layer.name);
                        Assert.LessOrEqual(b.min.y, cam.y - halfHeight + 0.01f, layer.name);
                        Assert.GreaterOrEqual(b.max.y, cam.y + halfHeight - 0.01f, layer.name);
                    }
                }
        }

        [Test]
        public void Near_stars_slide_more_than_far_ones()
        {
            _backdrop.Follow(new Vector2(10f, 0f), 35f, 1.78f, 0f);

            float far = 10f - Layer("StarsFar").position.x, near = 10f - Layer("StarsNear").position.x;
            Assert.Greater(far, 0f);
            Assert.Greater(near, far);
        }

        [Test]
        public void Touching_the_edge_ripples_once_until_the_ship_leaves()
        {
            var edge = _backdrop.GetComponentInChildren<EdgeRipple>();
            edge.Tick(new Vector2(50f, 0f), 0.02f);
            Assert.IsFalse(edge.IsRippling);

            edge.Tick(new Vector2(66f, 0f), 0.02f);
            Assert.IsTrue(edge.IsRippling);

            edge.Tick(new Vector2(66f, 0f), 2f); // sliding along the edge
            Assert.IsFalse(edge.IsRippling);

            edge.Tick(new Vector2(60f, 0f), 0.02f);
            edge.Tick(new Vector2(66f, 0f), 0.02f);
            Assert.IsTrue(edge.IsRippling);
        }

        private Transform Layer(string layerName) => _backdrop.GetComponentsInChildren<Transform>().Single(t => t.name == layerName);
    }
}
