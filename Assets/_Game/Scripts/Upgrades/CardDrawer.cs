using System;
using System.Collections.Generic;
using KngChak.Data;

namespace KngChak.Upgrades
{
    /// <summary>
    /// Draws the cards offered after a wave. For each slot:
    /// 1. Candidates: every pool card that isn't maxed and isn't already in this offer.
    /// 2. If any candidate is from a family not yet in the offer, or is General, pick only from those.
    /// 3. Every remaining candidate has the same chance.
    /// 4. Fewer cards (or none) when the pool runs out.
    /// </summary>
    public static class CardDrawer
    {
        public static List<UpgradeDefinition> Draw(UpgradePool pool, RunUpgrades owned, int count, Random random)
        {
            var offer = new List<UpgradeDefinition>(count);
            if (pool == null || pool.Upgrades == null) return offer;

            var families = new HashSet<UpgradeFamily>();
            var candidates = new List<UpgradeDefinition>();
            var preferred = new List<UpgradeDefinition>();

            for (int slot = 0; slot < count; slot++)
            {
                candidates.Clear();
                preferred.Clear();
                foreach (var card in pool.Upgrades)
                {
                    if (card == null || offer.Contains(card) || candidates.Contains(card)) continue;
                    if (owned != null && owned.IsMaxed(card)) continue;
                    candidates.Add(card);
                    if (card.Family == UpgradeFamily.General || !families.Contains(card.Family))
                        preferred.Add(card);
                }
                if (candidates.Count == 0) break;

                var from = preferred.Count > 0 ? preferred : candidates;
                var pick = from[random.Next(from.Count)];
                offer.Add(pick);
                families.Add(pick.Family);
            }
            return offer;
        }
    }
}
