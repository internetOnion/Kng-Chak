using System.Collections.Generic;
using System.Reflection;
using KngChak.Combat;
using KngChak.Data;
using KngChak.Flow;
using KngChak.Rocks;
using KngChak.Ship;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace KngChak.Tests
{
    public class ShipRamTests
    {
        private const float BlinkTime = 0.8f;
        private const float MaxSpeed = 22f;
        private const int RockScore = 100;
        private static readonly Vector2 Flying = new Vector2(3f, 22f); // the ship's speed before a hit

        private readonly List<Object> _made = new List<Object>();
        private ShipController _ship;
        private ShipRam _ram;
        private string _savedPrefix;

        [SetUp]
        public void SetUp()
        {
            // the aim assist reads the player's setting: never touch the real one
            _savedPrefix = Settings.KeyPrefix;
            Settings.KeyPrefix = "kc.test.";
            Settings.Clear();

            var combat = Make(ScriptableObject.CreateInstance<CombatConfig>());
            SetField(combat, "<HitBlinkTime>k__BackingField", BlinkTime);
            SetField(combat, "<SpearWindow>k__BackingField", 0.6f);
            SetField(combat, "<RockBumpSpeed>k__BackingField", 12f);
            SetField(combat, "<RockBumpTime>k__BackingField", 0.25f);
            SetField(combat, "<ClangStunTime>k__BackingField", 0.6f);
            SetField(combat, "<AimAssistConeDeg>k__BackingField", 30f);
            SetField(combat, "<AimAssistRange>k__BackingField", 10f);
            SetField(combat, "<AimAssistTurnRate>k__BackingField", 120f);
            SetField(combat, "<AimAssistMaxBendDeg>k__BackingField", 20f);

            var go = Make(new GameObject("Ship"));
            _ship = go.AddComponent<ShipController>(); // faces +Y (transform.up)
            _ram = go.AddComponent<ShipRam>();
            SetField(_ram, "_config", combat);
            var shipConfig = Make(ScriptableObject.CreateInstance<ShipConfig>());
            SetField(shipConfig, "<MaxSpeed>k__BackingField", MaxSpeed);
            SetField(_ship, "_config", shipConfig);
            SetField(_ship, "_arena", Make(ScriptableObject.CreateInstance<ArenaConfig>()));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _made) if (o != null) Object.DestroyImmediate(o);
            _made.Clear();
            Settings.Clear();
            Settings.KeyPrefix = _savedPrefix;
        }

        // a rock 5 units away, this many degrees clockwise of the nose (the ship faces +Y)
        private Rock MakeRockOffNose(float degrees) =>
            MakeRock(new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * 5f);

        private float NoseOffBy(Rock rock) =>
            Mathf.Abs(Vector2.SignedAngle(_ship.Facing, rock.transform.position - _ship.transform.position));

        [Test]
        public void Aim_assist_turns_the_spear_toward_a_rock_slightly_off_the_nose()
        {
            StartBoost();
            var rock = MakeRockOffNose(10f);

            _ram.AssistAim(new[] { rock }, 0.05f); // 120°/s for 0.05 s = 6°

            Assert.AreEqual(4f, NoseOffBy(rock), 0.01f);
            _ram.AssistAim(new[] { rock }, 0.5f);  // never turns past the rock
            Assert.AreEqual(0f, NoseOffBy(rock), 0.01f);
        }

        [Test]
        public void Aim_assist_picks_the_nearest_rock_in_the_cone()
        {
            StartBoost();
            var far = MakeRock(new Vector2(-1f, 8f));
            var near = MakeRockOffNose(10f);

            _ram.AssistAim(new[] { far, near }, 1f);

            Assert.AreEqual(0f, NoseOffBy(near), 0.01f);
        }

        [TestCase(true, false, 10f, 5f)]   // assist off in the settings
        [TestCase(false, true, 10f, 5f)]   // soft nose, no spear
        [TestCase(true, true, 40f, 5f)]    // outside the 30° cone
        [TestCase(true, true, 10f, 12f)]   // out of range
        public void Aim_assist_leaves_the_raw_aim(bool spear, bool assistOn, float degrees, float distance)
        {
            if (spear) StartBoost();
            Settings.AimAssist = assistOn;
            var rock = MakeRock(new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad)) * distance);

            _ram.AssistAim(new[] { rock }, 1f);

            Assert.IsTrue(_ship.Facing == Vector2.up, $"nose turned to {_ship.Facing}");
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Aim_assist_hits_a_rock_off_the_nose_in_a_full_boost(bool holdDirection)
        {
            Assert.Less(ClosestApproach(holdDirection, Vector2.up), 0.5f);
            Settings.AimAssist = false;
            Assert.Greater(ClosestApproach(holdDirection, Vector2.up), 1.5f);
        }

        [Test]
        public void Steering_away_beats_the_aim_assist()
        {
            // the rock is 10° right of the nose, the player steers hard left once the boost is going
            ClosestApproach(true, Vector2.left);

            Assert.AreEqual(0f, Vector2.Angle(_ship.Facing, Vector2.left), 0.1f);
        }

        // Boosts up at 60 fps past a rock 10 units away and 10° off the nose, running the ship and the spear
        // in their real order. Returns how close the ship got to the rock's centre.
        private float ClosestApproach(bool holdDirection, Vector2 heldAfterStart)
        {
            const float dt = 1f / 60f;
            SetField(_ship, "_config", Make(ScriptableObject.CreateInstance<ShipConfig>()));
            SetField(_ship, "_arena", Make(ScriptableObject.CreateInstance<ArenaConfig>()));
            SetShip(nameof(ShipController.Fuel), 100f);
            _ship.AimBend = 0f;
            var start = new Vector2(0f, 20f); // inside the arena, clear of the planet
            _ship.transform.SetPositionAndRotation(start, Quaternion.identity);
            var rock = MakeRock(start + new Vector2(Mathf.Sin(10f * Mathf.Deg2Rad), Mathf.Cos(10f * Mathf.Deg2Rad)) * 10f);

            float closest = float.MaxValue;
            for (int frame = 0; frame < 30; frame++) // a bit past the 0.45 s boost
            {
                Vector2 held = frame == 0 ? Vector2.up : heldAfterStart;
                _ship.Step(holdDirection, held, 1f, frame == 0, false, dt);
                _ram.TickSpear(dt);
                _ram.AssistAim(new[] { rock }, dt);
                closest = Mathf.Min(closest, Vector2.Distance(_ship.transform.position, rock.transform.position));
            }
            SetShip(nameof(ShipController.IsBoosting), false);
            _ram.TickSpear(1f); // spear back in, ready for another run
            return closest;
        }

        [Test]
        public void Aim_assist_skips_an_unprimed_iron_for_a_breakable_rock_behind_it()
        {
            StartBoost();
            var iron = MakeRock(new Vector2(-0.5f, 4f), needsPrime: true, clangs: true);

            _ram.AssistAim(new[] { iron }, 1f);
            Assert.IsTrue(_ship.Facing == Vector2.up, $"nose turned to {_ship.Facing}");

            var rock = MakeRockOffNose(10f);
            _ram.AssistAim(new[] { iron, rock }, 1f);
            Assert.AreEqual(0f, NoseOffBy(rock), 0.01f);
        }

        [Test]
        public void Aim_assist_turns_toward_a_primed_iron()
        {
            StartBoost();
            var iron = MakeRock(new Vector2(-0.5f, 4f), needsPrime: true, clangs: true);
            iron.Prime(6f);

            _ram.AssistAim(new[] { iron }, 1f);

            Assert.AreEqual(0f, NoseOffBy(iron), 0.01f);
        }

        [Test]
        public void Rock_in_front_of_the_spear_breaks()
        {
            StartBoost();
            var rock = MakeRock(new Vector2(0f, 1f));

            _ram.Ram(rock);

            Assert.IsTrue(rock.IsBroken);
        }

        [Test]
        public void Front_break_raises_RockBroken_and_scores_the_rock()
        {
            StartBoost();
            var rock = MakeRock(new Vector2(0.5f, 1f));
            int broken = 0;
            var scores = new List<int>();
            System.Action<BreakKind, RockTypeDefinition, Vector2> onBroken = (_, _, _) => broken++;
            System.Action<int> onScore = scores.Add;
            GameEvents.OnRockBroken += onBroken;
            GameEvents.OnScoreAdded += onScore;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockBroken -= onBroken;
                GameEvents.OnScoreAdded -= onScore;
            }

            Assert.AreEqual(1, broken);
            CollectionAssert.AreEqual(new[] { RockScore }, scores);
        }

        [Test]
        public void Rock_behind_the_ship_makes_it_blink_and_survives()
        {
            StartBoost();
            SetShip(nameof(ShipController.Velocity), Flying);
            var rock = MakeRock(new Vector2(0f, -1f));

            _ram.Ram(rock);

            Assert.IsFalse(rock.IsBroken);
            AssertFliesOnBlinking();
            Assert.IsTrue(_ship.IsBoosting); // the hit doesn't cut the boost
        }

        [Test]
        public void Unprimed_armored_rock_in_front_makes_the_ship_blink()
        {
            StartBoost();
            SetShip(nameof(ShipController.Velocity), Flying);
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true);

            _ram.Ram(rock);

            Assert.IsFalse(rock.IsBroken);
            AssertFliesOnBlinking();
        }

        [Test]
        public void Spearing_unprimed_iron_clangs_blinks_and_stuns()
        {
            StartBoost();
            SetShip(nameof(ShipController.Velocity), Vector2.up * 46f);
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true, clangs: true);
            int clangs = CountClangs(() => _ram.Ram(rock));

            Assert.IsFalse(rock.IsBroken);
            Assert.AreEqual(1, clangs);
            Assert.IsTrue(_ship.IsStunned);
            Assert.IsFalse(_ram.IsSpearOut); // the clang blunts the spear
            Assert.IsTrue(_ship.IsBlinking);
            Assert.IsFalse(_ship.IsBoosting); // the stun cuts the boost
            Assert.That(_ship.Velocity.y, Is.EqualTo(MaxSpeed).Within(1e-4f)); // drifts on at cruise speed, not thrown back
            var slide = (Vector2)typeof(Rock).GetMethod("FlingStep", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(rock, new object[] { 0.1f });
            Assert.AreEqual(Vector2.zero, slide); // the iron doesn't move: only the soft nose knocks rocks away
        }

        [Test]
        public void Spearing_unprimed_comet_only_blinks()
        {
            StartBoost();
            SetShip(nameof(ShipController.Velocity), Flying);
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true); // needs prime but doesn't clang
            int clangs = CountClangs(() => _ram.Ram(rock));

            Assert.AreEqual(0, clangs);
            Assert.IsFalse(_ship.IsStunned);
            AssertFliesOnBlinking();
        }

        [TestCase(true, false, 1)]  // spear on a cold rock: say what to do
        [TestCase(true, true, 0)]   // heated: it just breaks
        [TestCase(false, false, 0)] // soft nose: the player wasn't trying to break it
        public void Only_spearing_a_cold_rock_asks_for_heat(bool spear, bool primed, int expected)
        {
            if (spear) StartBoost();
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true);
            if (primed) rock.Prime();
            int asked = 0;
            System.Action<Vector2> onTooCold = _ => asked++;
            GameEvents.OnRockTooCold += onTooCold;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockTooCold -= onTooCold;
            }

            Assert.AreEqual(expected, asked);
        }

        [Test]
        public void Soft_nose_on_iron_does_not_clang()
        {
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true, clangs: true);
            int clangs = CountClangs(() => _ram.Ram(rock));

            Assert.AreEqual(0, clangs);
            Assert.IsFalse(_ship.IsStunned);
        }

        [Test]
        public void Primed_iron_breaks_without_a_clang()
        {
            StartBoost();
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true, clangs: true);
            rock.Prime();
            int clangs = CountClangs(() => _ram.Ram(rock));

            Assert.IsTrue(rock.IsBroken);
            Assert.AreEqual(0, clangs);
            Assert.IsFalse(_ship.IsStunned);
        }

        [Test]
        public void New_run_clears_the_stun_and_the_blink()
        {
            _ship.Stun(0.6f);
            _ship.Blink(BlinkTime);

            // OnEnable doesn't run in edit-mode tests, so call the RunStarted handler directly
            typeof(ShipController).GetMethod("ResetForRun", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_ship, null);

            Assert.IsFalse(_ship.IsStunned);
            Assert.IsFalse(_ship.IsBlinking);
        }

        [Test]
        public void Primed_armored_rock_in_front_breaks()
        {
            StartBoost();
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: true);
            rock.Prime();

            _ram.Ram(rock);

            Assert.IsTrue(rock.IsBroken);
        }

        [Test]
        public void Already_broken_rock_does_nothing()
        {
            var rock = MakeRock(new Vector2(0f, -1f));
            rock.Break(BreakKind.Ram);
            int scored = 0;
            System.Action<int> onScore = _ => scored++;
            GameEvents.OnScoreAdded += onScore;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnScoreAdded -= onScore;
            }

            Assert.AreEqual(0, scored);
            Assert.AreEqual(Vector2.zero, _ship.Velocity);
        }

        [TestCase(false, false, BreakKind.Ram)]
        [TestCase(true, false, BreakKind.PushBreak)]
        [TestCase(false, true, BreakKind.DiveBreak)]
        [TestCase(true, true, BreakKind.Perfect)]
        public void Break_reports_kind_type_and_position(bool primed, bool diving, BreakKind expected)
        {
            StartBoost(diving);
            var rock = MakeRock(new Vector2(0.5f, 1f));
            if (primed) rock.Prime();
            var events = new List<(BreakKind, RockTypeDefinition, Vector2)>();
            System.Action<BreakKind, RockTypeDefinition, Vector2> onBroken = (k, t, p) => events.Add((k, t, p));
            GameEvents.OnRockBroken += onBroken;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockBroken -= onBroken;
            }

            CollectionAssert.AreEqual(new[] { (expected, rock.RockType, new Vector2(0.5f, 1f)) }, events);
        }

        [TestCase(false, false, 100, new int[0])]
        [TestCase(true, false, 200, new[] { 3 })]
        [TestCase(false, true, 200, new[] { 2 })]
        [TestCase(true, true, 300, new[] { 4 })]
        public void Break_scores_and_heals_by_kind(bool primed, bool diving, int score, int[] heals)
        {
            StartBoost(diving);
            var rock = MakeRock(new Vector2(0f, 1f));
            if (primed) rock.Prime();
            var scores = new List<int>();
            var healed = new List<int>();
            System.Action<int> onScore = scores.Add;
            System.Action<int> onHeal = h => { if (h > 0) healed.Add(h); }; // a plain ram asks for 0, which the planet ignores
            GameEvents.OnScoreAdded += onScore;
            GameEvents.OnPlanetHealRequested += onHeal;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnScoreAdded -= onScore;
                GameEvents.OnPlanetHealRequested -= onHeal;
            }

            CollectionAssert.AreEqual(new[] { score }, scores);
            CollectionAssert.AreEqual(heals, healed);
        }

        [TestCase(false, false, BreakKind.Ram)]
        [TestCase(true, false, BreakKind.PushBreak)]
        [TestCase(false, true, BreakKind.DiveBreak)]
        [TestCase(true, true, BreakKind.Perfect)]
        public void Late_hit_after_the_burst_keeps_the_kind_the_spear_came_out_for(bool primed, bool diving, BreakKind expected)
        {
            StartBoost(!diving); // an earlier burst of the other sort must not leak into this one
            SetShip(nameof(ShipController.IsBoosting), false);
            _ram.TickSpear(0.1f);
            StartBoost(diving);
            SetShip(nameof(ShipController.IsBoosting), false); // the burst is over, the spear is still out
            _ram.TickSpear(0.55f);
            Assert.IsTrue(_ram.IsSpearOut);
            var rock = MakeRock(new Vector2(0f, 1f));
            if (primed) rock.Prime();
            var kinds = new List<BreakKind>();
            System.Action<BreakKind, RockTypeDefinition, Vector2> onBroken = (k, _, _) => kinds.Add(k);
            GameEvents.OnRockBroken += onBroken;
            try
            {
                _ram.Ram(rock);
            }
            finally
            {
                GameEvents.OnRockBroken -= onBroken;
            }

            CollectionAssert.AreEqual(new[] { expected }, kinds);
        }

        [Test]
        public void The_break_that_reaches_a_combo_step_already_scores_with_it()
        {
            var chain = _ship.gameObject.AddComponent<ComboChain>();
            SetField(chain, "_config", Make(ScriptableObject.CreateInstance<CombatConfig>()));
            typeof(ComboChain).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(chain, null);
            var scores = new List<int>();
            System.Action<int> onScore = scores.Add;
            GameEvents.OnScoreAdded += onScore;
            try
            {
                StartBoost();
                for (int i = 0; i < 5; i++)
                {
                    var rock = MakeRock(new Vector2(0f, 1f));
                    rock.Prime();
                    _ram.Ram(rock);
                }
                _ram.Ram(MakeRock(new Vector2(0f, 1f))); // a plain ram ends the chain, so it gets no bonus
            }
            finally
            {
                GameEvents.OnScoreAdded -= onScore;
                typeof(ComboChain).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(chain, null);
            }

            CollectionAssert.AreEqual(new[] { 200, 200, 200, 200, 300, 100 }, scores);
        }

        [TestCase(0, 1f)]
        [TestCase(4, 1f)]
        [TestCase(5, 1.5f)]
        [TestCase(10, 2f)]
        [TestCase(20, 3f)]
        [TestCase(99, 3f)] // capped
        public void Combo_multiplier_goes_up_in_steps(int count, float multiplier)
        {
            var config = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Game/Data/CombatConfig.asset");

            Assert.AreEqual(multiplier, config.ComboMultiplier(count), 1e-5f);
        }

        [TestCase(BreakKind.Ram, 200, 0)]
        [TestCase(BreakKind.PushBreak, 400, 3)]
        [TestCase(BreakKind.DiveBreak, 400, 2)]
        [TestCase(BreakKind.Perfect, 600, 4)]
        public void Config_gives_score_and_heal_per_kind(BreakKind kind, int score, int heal)
        {
            var config = Make(ScriptableObject.CreateInstance<CombatConfig>());

            Assert.AreEqual(score, config.ScoreFor(200, kind, 0));
            Assert.AreEqual(heal, config.HealFor(kind));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Soft_nose_knocks_the_rock_away_and_blinks(bool primed)
        {
            SetShip(nameof(ShipController.Velocity), Flying);
            var rock = MakeRock(new Vector2(0f, 1f));
            if (primed) rock.Prime();

            _ram.Ram(rock);

            Assert.IsFalse(rock.IsBroken);
            AssertFliesOnBlinking();
            var slide = (Vector2)typeof(Rock).GetMethod("FlingStep", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(rock, new object[] { 0.1f });
            Assert.That(slide.y, Is.EqualTo(1.2f).Within(1e-4f)); // away from the ship at RockBumpSpeed
        }

        [Test]
        public void Soft_nose_does_nothing_while_the_ship_blinks()
        {
            _ram.Ram(MakeRock(new Vector2(0f, 1f)));
            var second = MakeRock(new Vector2(0f, 1f));

            _ram.Ram(second);

            var slide = (Vector2)typeof(Rock).GetMethod("FlingStep", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(second, new object[] { 0.1f });
            Assert.AreEqual(Vector2.zero, slide);
        }

        [Test]
        public void Spear_still_breaks_rocks_while_the_ship_blinks()
        {
            _ram.Ram(MakeRock(new Vector2(0f, 1f)));
            Assert.IsTrue(_ship.IsBlinking);
            StartBoost();
            var rock = MakeRock(new Vector2(0f, 1f));

            _ram.Ram(rock);

            Assert.IsTrue(rock.IsBroken);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Boosting_while_still_on_a_rock_breaks_it_unless_it_is_armored(bool armored)
        {
            var rock = MakeRock(new Vector2(0f, 1f), needsPrime: armored, clangs: armored);
            var hitCircle = rock.gameObject.AddComponent<CircleCollider2D>();
            _ram.Ram(rock); // the soft touch
            StayOn(hitCircle);
            Assert.IsFalse(rock.IsBroken);

            StartBoost();
            int clangs = CountClangs(() => StayOn(hitCircle));

            Assert.AreEqual(!armored, rock.IsBroken);
            Assert.AreEqual(0, clangs);
        }

        [Test]
        public void Blink_hides_and_shows_the_ship_then_leaves_it_shown()
        {
            var sprite = _ship.gameObject.AddComponent<SpriteRenderer>();
            typeof(ShipController).GetField("_sprite", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_ship, sprite);
            _ship.transform.position = new Vector2(0f, 20f); // clear of the planet

            _ship.Blink(BlinkTime);
            Assert.IsFalse(sprite.enabled); // the hit shows at once

            int changes = 0;
            bool shown = false;
            for (int frame = 0; frame < 60; frame++) // 1 s, a bit past the blink
            {
                _ship.Step(false, Vector2.zero, 0f, false, false, 1f / 60f);
                if (sprite.enabled != shown) changes++;
                shown = sprite.enabled;
            }

            Assert.AreEqual(7, changes); // 4 times hidden in 0.8 s
            Assert.IsFalse(_ship.IsBlinking);
            Assert.IsTrue(sprite.enabled);
        }

        [Test]
        public void Spear_lasts_the_window_then_goes_soft_until_the_next_boost()
        {
            Assert.IsFalse(_ram.IsSpearOut);

            StartBoost();
            Assert.IsTrue(_ram.IsSpearOut);

            _ram.TickSpear(0.5f);
            Assert.IsTrue(_ram.IsSpearOut);
            _ram.TickSpear(0.2f); // still boosting, but the window is over
            Assert.IsFalse(_ram.IsSpearOut);

            SetShip(nameof(ShipController.IsBoosting), false);
            _ram.TickSpear(0.1f);
            StartBoost();
            Assert.IsTrue(_ram.IsSpearOut);
        }

        [Test]
        public void A_hit_does_not_restart_the_window()
        {
            StartBoost();
            _ram.TickSpear(0.5f);
            _ram.Ram(MakeRock(new Vector2(0f, -1f))); // back hit; the boost goes on

            _ram.TickSpear(0.2f);

            Assert.IsFalse(_ram.IsSpearOut);
        }

        [Test]
        public void New_run_starts_with_the_soft_nose()
        {
            StartBoost();

            // OnEnable doesn't run in edit-mode tests, so call the RunStarted handler directly
            typeof(ShipRam).GetMethod("ResetForRun", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_ram, null);

            Assert.IsFalse(_ram.IsSpearOut);
        }

        private void StartBoost(bool slingshot = false)
        {
            // not serialized, so SetField can't reach it
            typeof(ShipController).GetField("_burstIsSlingshot", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_ship, slingshot);
            SetShip(nameof(ShipController.IsBoosting), true);
            _ram.TickSpear(0f);
        }

        // the hit left the ship's speed alone and only made it blink
        private void AssertFliesOnBlinking()
        {
            Assert.AreEqual(Flying, _ship.Velocity);
            Assert.IsTrue(_ship.IsBlinking);
        }

        // physics doesn't run in edit-mode tests, so call the trigger handler directly
        private void StayOn(Collider2D rock) =>
            typeof(ShipRam).GetMethod("OnTriggerStay2D", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_ram, new object[] { rock });

        // these have private setters
        private void SetShip(string property, object value) =>
            typeof(ShipController).GetProperty(property).SetValue(_ship, value);

        private static int CountClangs(System.Action act)
        {
            int clangs = 0;
            System.Action onClang = () => clangs++;
            GameEvents.OnRockClanged += onClang;
            try
            {
                act();
            }
            finally
            {
                GameEvents.OnRockClanged -= onClang;
            }
            return clangs;
        }

        private Rock MakeRock(Vector2 position, bool needsPrime = false, bool clangs = false)
        {
            var type = Make(ScriptableObject.CreateInstance<RockTypeDefinition>());
            SetField(type, "<NeedsPrime>k__BackingField", needsPrime);
            SetField(type, "<Clangs>k__BackingField", clangs);
            SetField(type, "<PushMass>k__BackingField", 1f);
            SetField(type, "<Score>k__BackingField", RockScore);

            var go = Make(new GameObject("Rock"));
            go.transform.position = position;
            go.AddComponent<SpriteRenderer>(); // Rock tints its sprite, as on the prefab
            var rock = go.AddComponent<Rock>();
            SetField(rock, "_rockType", type);
            return rock;
        }

        private T Make<T>(T obj) where T : Object
        {
            _made.Add(obj);
            return obj;
        }

        private static void SetField(Object target, string name, object value)
        {
            var so = new SerializedObject(target);
            var prop = so.FindProperty(name);
            Assert.IsNotNull(prop, $"no serialized field {name} on {target.GetType().Name}");
            switch (value)
            {
                case int i: prop.intValue = i; break;
                case float f: prop.floatValue = f; break;
                case bool b: prop.boolValue = b; break;
                case Object o: prop.objectReferenceValue = o; break;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
