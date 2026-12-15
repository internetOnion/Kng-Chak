using System;
using UnityEngine;

namespace KngChak.Data
{
    /// <summary>How a modifier changes its stat.</summary>
    public enum ModifierOp
    {
        Add = 0,      // adds a flat amount, e.g. spear window +0.3 s
        Percent = 1,  // adds a percentage of the base, e.g. flame reach +20
    }

    /// <summary>
    /// One change to one stat, applied once per stack of the upgrade that holds it.
    /// final = (base + sum of Adds) × (1 + sum of Percents / 100), never below 0.
    /// </summary>
    [Serializable]
    public struct StatModifier
    {
        [field: SerializeField] public StatId Stat { get; private set; }
        [field: SerializeField] public ModifierOp Op { get; private set; }
        [field: SerializeField] public float Value { get; private set; }   // per stack; Percent is in percent (20 = +20%)

        public StatModifier(StatId stat, ModifierOp op, float value)
        {
            Stat = stat;
            Op = op;
            Value = value;
        }
    }
}
