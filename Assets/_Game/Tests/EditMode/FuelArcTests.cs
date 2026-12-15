using System.Collections.Generic;
using KngChak.UI;
using NUnit.Framework;

namespace KngChak.Tests
{
    public class FuelArcTests
    {
        private readonly List<float> _ticks = new List<float>();

        [Test]
        public void A_mark_at_every_boost_below_the_top_of_the_tank()
        {
            FuelArc.TickFractions(100f, 30f, _ticks);

            CollectionAssert.AreEqual(new[] { 0.3f, 0.6f, 0.9f }, _ticks, new FloatComparer());
        }

        [Test]
        public void Extra_Tank_adds_one_more_mark()
        {
            FuelArc.TickFractions(100f, 30f, _ticks);
            int before = _ticks.Count;

            FuelArc.TickFractions(130f, 30f, _ticks);   // FuelMax + one BoostCost

            Assert.AreEqual(before + 1, _ticks.Count);
            Assert.AreEqual(30f / 130f, _ticks[0], 1e-5f);
        }

        [Test]
        public void No_mark_on_the_very_end_of_the_arc()
        {
            FuelArc.TickFractions(90f, 30f, _ticks);   // exactly 3 boosts

            CollectionAssert.AreEqual(new[] { 1f / 3f, 2f / 3f }, _ticks, new FloatComparer());
        }

        [Test]
        public void Bad_config_draws_no_marks()
        {
            FuelArc.TickFractions(100f, 0f, _ticks);
            Assert.IsEmpty(_ticks);
            FuelArc.TickFractions(0f, 30f, _ticks);
            Assert.IsEmpty(_ticks);
        }

        private class FloatComparer : System.Collections.IComparer
        {
            public int Compare(object a, object b) =>
                System.Math.Abs((float)a - (float)b) < 1e-5f ? 0 : ((float)a).CompareTo((float)b);
        }
    }
}
