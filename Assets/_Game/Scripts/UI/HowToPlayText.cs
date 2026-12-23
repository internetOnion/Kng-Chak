using System.Globalization;
using KngChak.Data;
using KngChak.Flow;

namespace KngChak.UI
{
    /// <summary>
    /// The words of the How to Play screen. Every number comes from the config assets, so tuning the game keeps them right.
    /// </summary>
    public static class HowToPlayText
    {
        /// <summary>Action and how to do it, in this order on every device: with the fingers, or with the mouse.</summary>
        public static (string Action, string How)[] Controls(bool touch) => touch
            ? new[]
            {
                ("STEER", "Drag your left thumb"),
                ("BOOST", "Tap the right side"),
                ("BRAKE", "Lift your left thumb"),
                ("PAUSE", "Button at the top left"),
            }
            : new[]
            {
                ("STEER", "Move the mouse: the ship follows the cursor"),
                ("BOOST", "Left click"),
                ("BRAKE", "Hold right click"),
                ("PAUSE", "Esc, or the button\nat the top left"),
            };

        public static readonly string[] HeatSteps =
        {
            "Point your tail at a rock to heat it",
            "Turn around while it glows",
            "Boost into it",
        };

        public static string HeatNote(CombatConfig combat) =>
            $"A rock glows for {Number(combat.PrimeDuration)} seconds after the flame leaves it, and blinks before it cools down.";

        public static string HowTo(BreakKind kind) => kind switch
        {
            BreakKind.PushBreak => "Heat it, then boost into it",
            BreakKind.DiveBreak => "Slingshot into a cold rock",
            BreakKind.Perfect => "Heat it, then slingshot into it",
            _ => "Boost into a cold rock",
        };

        public static string Score(CombatConfig combat, BreakKind kind) => $"×{combat.ScoreFor(1, kind, 0)}";
        public static string Heal(CombatConfig combat, BreakKind kind) => combat.HealFor(kind) > 0 ? $"+{combat.HealFor(kind)}%" : "0";
        public static string Combo(BreakKind kind) => kind == BreakKind.Ram ? "RESETS" : "+1";

        public static string ComboNote(CombatConfig combat) =>
            $"Every {combat.ComboStepBreaks} combo breaks in a row add {Number(combat.ComboStepBonus)} to your score multiplier, up to ×{Number(combat.ComboMaxMultiplier)}.\n" +
            $"A cold break, a planet hit or {Number(combat.ComboWindow)} seconds without a combo break resets it.";

        public static (string Label, string Text)[] Orbit(ShipConfig ship) => new[]
        {
            ("ORBIT", "Fly close to the planet and the ship circles it by itself."),
            ("REFUEL", $"Fuel fills up {Number(ship.OrbitRefuelMultiplier)}× faster there."),
            ("FLAME", "It points away from the planet, heating rocks and holding them back."),
            ("SLINGSHOT", $"Steer away within {Number(ship.SlingshotWindow)} seconds for a free dive. Ready again after {Number(ship.SlingshotCooldown)} seconds."),
            ("LEAVE", $"After {Number(ship.OrbitHoldDelay)} seconds only a boost gets you out."),
        };

        /// <summary>What is special about breaking this rock.</summary>
        public static string RockNote(RockTypeDefinition rock)
        {
            string note = rock.PerfectOnly ? "PERFECT only" : rock.NeedsPrime ? "Heat it first" : "Breaks cold or hot";
            if (rock.PrimedSpeedFactor < 1f) note += "\nSlows when hot";
            if (rock.Clangs) note += "\nStuns you if cold";
            if (rock.SplitInto != null && rock.SplitCount > 0) note += $"\nSplits into {rock.SplitCount}";
            if (rock.BreakHeal > 0) note += $"\nHeals {rock.BreakHeal}%";
            return note;
        }

        public static string RockStats(RockTypeDefinition rock) => $"HIT {(rock.DamagePercent > 0 ? "−" : "")}{rock.DamagePercent}% · SCORE {rock.Score}";

        /// <summary>What to do in each of the boss's phases, in order.</summary>
        public static string[] InfernoSteps(InfernoConfig inferno) => new[]
        {
            $"Heat its {inferno.PlateOffsets.Length} plates, then boost into them",
            $"With {inferno.BurnOffPlates} plates left, it also throws rocks",
            $"Crack the core\nwith {inferno.Core.Sprites.Length} PERFECTs",
        };

        public static string InfernoNote(InfernoConfig inferno) =>
            $"If it reaches the planet, it does {inferno.ImpactDamage}% damage and bounces back. What you broke stays broken.\n" +
            "Boosting into a cold plate or core stuns you.";

        public static (string Label, string Text)[] Tips(ShipConfig ship) => new[]
        {
            ("PLANET", "Hot breaks and slingshots heal it. At 0% the run is over."),
            ("SHIELD", "Healing past 100% builds a shield."),
            ("FUEL", $"A boost uses {Number(ship.BoostCost)} of {Number(ship.FuelMax)}. Breaking a hot rock gives {Number(ship.PrimedBreakFuel)} back."),
            ("RADAR", "At the top right, it shows every rock. The orange arrow points to the most urgent one."),
            ("AIM ASSIST", "Bends a boost toward a rock. Turn it off in Settings."),
        };

        private static string Number(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
