using KngChak.UI;
using NUnit.Framework;
using UnityEngine;

namespace KngChak.Tests
{
    public class RadarTests
    {
        private const float Range = 70f;    // arena 66 + 4 padding
        private const float Radius = 150f;  // 300 px radar

        [Test]
        public void Planet_centre_is_the_radar_centre()
        {
            Assert.AreEqual(Vector2.zero, Radar.WorldToRadar(Vector2.zero, Vector2.zero, Range, Radius));
        }

        [Test]
        public void World_distance_scales_to_the_radar()
        {
            Vector2 p = Radar.WorldToRadar(new Vector2(35f, 0f), Vector2.zero, Range, Radius);   // half the range

            Assert.AreEqual(75f, p.x, 1e-4f);
            Assert.AreEqual(0f, p.y, 1e-4f);
        }

        [Test]
        public void A_rock_past_the_range_sits_on_the_rim_in_its_direction()
        {
            Vector2 p = Radar.WorldToRadar(new Vector2(0f, -200f), Vector2.zero, Range, Radius);

            Assert.AreEqual(Radius, p.magnitude, 1e-3f);
            Assert.Less(p.y, 0f);
        }

        [Test]
        public void Zero_range_does_not_divide_by_zero()
        {
            Assert.AreEqual(Vector2.zero, Radar.WorldToRadar(new Vector2(5f, 5f), Vector2.zero, 0f, Radius));
        }
    }

    public class ThreatMarkerTests
    {
        private static readonly Vector2 Screen = new Vector2(1920f, 1080f);

        [Test]
        public void A_rock_inside_the_screen_is_on_screen()
        {
            Assert.IsTrue(ThreatMarker.IsOnScreen(new Vector2(960f, 540f), 10f, Screen));
        }

        [Test]
        public void A_rock_just_past_the_edge_still_shows_while_its_ring_overlaps()
        {
            Assert.IsTrue(ThreatMarker.IsOnScreen(new Vector2(1925f, 540f), 10f, Screen));
            Assert.IsFalse(ThreatMarker.IsOnScreen(new Vector2(1935f, 540f), 10f, Screen));
        }

        [Test]
        public void Chevron_sits_on_the_right_edge_for_a_rock_to_the_right()
        {
            ThreatMarker.EdgePoint(new Vector2(5000f, 540f), Screen, 100f, out Vector2 point, out Vector2 dir);

            Assert.AreEqual(1820f, point.x, 1e-3f);   // 1920 − inset
            Assert.AreEqual(540f, point.y, 1e-3f);
            Assert.AreEqual(Vector2.right, dir);
        }

        [Test]
        public void Chevron_hits_the_nearer_edge_on_a_diagonal()
        {
            // up and to the right at 45°: the top edge (540 − 100 = 440 px from centre) comes before the right one
            ThreatMarker.EdgePoint(new Vector2(960f + 3000f, 540f + 3000f), Screen, 100f, out Vector2 point, out _);

            Assert.AreEqual(980f, point.y, 1e-3f);          // 1080 − inset
            Assert.AreEqual(960f + 440f, point.x, 1e-3f);
        }

        [Test]
        public void Chevron_stays_inside_the_screen_for_a_rock_behind_the_corner()
        {
            ThreatMarker.EdgePoint(new Vector2(-4000f, -2500f), Screen, 100f, out Vector2 point, out _);

            Assert.GreaterOrEqual(point.x, 100f - 1e-3f);
            Assert.GreaterOrEqual(point.y, 100f - 1e-3f);
        }
    }
}
