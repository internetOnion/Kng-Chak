# Upgrade cards: implementation spec

> **Deferred.** Upgrade cards are on hold for now: a run has no upgrade picks, and each wave leads straight into the next. The card values below were balanced for 12 waves (11 picks), so rebalance them before picking this up again. With 3 waves there are only 2 picks. Healing has changed since too: a PERFECT now heals 4% (it was 6%), so Firebreak's +2 counts for more, and clearing a wave already heals 10%.
>
> **What exists already:** `GameFlow` has the `UpgradePick` state, and opens the card screen through `IUpgradePick` once one is registered. The upgrade system and the card screen are in open PRs (#108 and #122), not on `main`. The mechanics in #19, #47, #59 and #61 are finished without their cards, so those cards still need to be added.

How we build the upgrade cards in Unity. The design (which upgrades exist and what they do) is in the [design doc](https://docs.google.com/document/d/1-vzbE6LcHQEDjmcx1szRkzakfpakmHI4E8A8iBscnC0/edit), under Design details → Upgrades. This file covers how the code works.

Issues: #76 (system and data), #77 (card screen), #75 (run flow). Each mechanic issue adds its own card (see [Adding a card](#adding-a-card)).

## Goals

1. **Run only.** Upgrades last for one run and reset on `RunStarted`. Nothing is saved.
2. **Config assets never change.** `ShipConfig`, `CombatConfig` and the other config assets hold base values. Upgrades are applied on top of them while the game runs.
3. **A new card is data, not new code.** Once a mechanic reads its value through the upgrade system, its card is just an asset.
4. **Works without the system.** In a sandbox with no upgrade manager, every value is its base value, so nothing breaks.
5. **Testable.** The maths and the card draw are plain C# classes with EditMode tests, like `ShipRamTests`.

## How it fits together

```
Wave cleared ─► GameFlow enters UpgradePick (time frozen)
                     │
                     ▼
              UpgradeManager.DrawOffer()  ──uses──►  CardDrawer (pool, what's owned, random)
                     │
                     ▼
              UpgradeCardScreen shows the cards ─► player taps one
                     │
                     ▼
              UpgradeManager.Take(card) ─► RunUpgrades adds a stack
                     │                     GameEvents.UpgradeTaken(card)
                     ▼
              GameFlow back to Playing ─► wave director starts the next wave (#49)

Any gameplay script:  value = Upgrades.Stats.Apply(StatId.FlameReach, _config.FlameReach)
```

## Every upgrade changes a stat

Each upgrade changes one or more **stats**. A stat is a named number that gameplay code reads, such as flame reach or spear window. Even the odd ones are stats:

- **Extra Tank** changes `ExtraBoostSegments` (base 0). `ShipController` works out max fuel as `FuelMax + ExtraBoostSegments × BoostCost`. That way Extra Tank always adds exactly one boost's worth, even if someone retunes `BoostCost`.
- **Shockwave** changes `ShockwaveRadius` (base 0). Combat code only runs the shockwave when the radius is above 0.

### Modifiers

A modifier is one change to one stat: a stat, an operation and a value.

| Operation | Meaning | Example |
|---|---|---|
| `Add` | Adds a flat amount | Spear window +0.3 s |
| `Percent` | Adds a percentage of the base | Flame reach +20% |

**Formula:** `final = (base + sum of Adds) × (1 + sum of Percents / 100)`, never below 0.

Percentages add up rather than multiply: two stacks of +20% make +40%, not +44%. That's easier to read on a card and easier to balance. Two stacks of Quick Release (−30%) give 40% of the base cooldown.

### The 10 upgrades as data

Values are per stack. They are starting values for the playtest (#90).

| Upgrade | Family | Stat | Op | Per stack | Max stacks | Card added in |
|---|---|---|---|---|---|---|
| Long Hose | Flame | `FlameReach` | Percent | +20 | 2 | #98 |
| Wide Nozzle | Flame | `FlameCone` | Percent | +30 | 2 | #98 |
| Sticky Heat | Flame | `PrimeDuration` | Add | +3 s | 2 | #61 |
| Tempered Tip | Spear | `SpearWindow` | Add | +0.3 s | 2 | #59 |
| Extra Tank | Spear | `ExtraBoostSegments` | Add | +1 | 2 | #76 |
| Shockwave | Spear | `ShockwaveRadius` | Add | +4 | 1 | #62 |
| Quick Release | Orbit | `SlingshotCooldown` | Percent | −30 | 2 | #47 |
| Long Dive | Orbit | `SlingshotSpeed` | Percent | +20 | 2 | #47 |
| Firebreak | Orbit | `PerfectHeal` | Add | +2 | 2 | #62 |
| Shield Plating | General | `ShieldCap` | Add | +10 | 1 | #63 |

## Data (`Scripts/Data`, namespace `KngChak.Data`)

### `StatId` (enum)

```csharp
public enum StatId
{
    FlameReach = 0,
    FlameCone = 1,
    PrimeDuration = 2,
    SpearWindow = 3,
    ExtraBoostSegments = 4,
    ShockwaveRadius = 5,
    SlingshotCooldown = 6,
    SlingshotSpeed = 7,
    PerfectHeal = 8,
    ShieldCap = 9,
}
```

Every entry has a fixed number. Unity saves enums in assets as numbers, so **only add new entries at the end and never renumber or remove one**, or existing upgrade assets will point at the wrong stat.

### `StatModifier` (serializable struct)

| Field | Type | |
|---|---|---|
| `Stat` | `StatId` | Which stat |
| `Op` | `ModifierOp` (`Add`, `Percent`) | How it changes |
| `Value` | `float` | Per stack |

### `UpgradeDefinition` (ScriptableObject)

Menu: **Kng Chak → Upgrade**. Assets go in `Data/Upgrades/`, named `Upgrade_<Name>` (for example `Upgrade_ExtraTank`).

| Field | Type | |
|---|---|---|
| `DisplayName` | `string` | Card title, e.g. "Extra Tank" |
| `Description` | `string` | Card effect line, e.g. "+1 boost of fuel" |
| `Family` | `UpgradeFamily` (`Flame`, `Spear`, `Orbit`, `General`) | Card colour and the draw rule |
| `Icon` | `Sprite` | Card icon (art phase 3) |
| `MaxStacks` | `int`, 1 or 2 | 1 means "once" |
| `Modifiers` | `StatModifier[]` | Applied once per stack |

### `UpgradePool` (ScriptableObject)

Menu: **Kng Chak → Upgrade Pool**. One asset for now: `Data/Upgrades/UpgradePool_Main`.

| Field | Type | Default | |
|---|---|---|---|
| `Upgrades` | `UpgradeDefinition[]` | | Cards that can be drawn |
| `CardsPerPick` | `int` | 3 | |
| `LastPickAfterWave` | `int` | 2 | No pick after wave 3: the Inferno starts straight away |
| `EmptyPoolHeal` | `int` | 5 | Planet heal (%) instead of a pick when every card is maxed |

## Runtime (`Scripts/Upgrades`, namespace `KngChak.Upgrades`)

This is a new folder owned by area 4.

### `RunUpgrades` (plain C# class)

Holds what has been picked this run, and does the maths.

```csharp
public float Apply(StatId stat, float baseValue);   // base value from the caller's config
public int Stacks(UpgradeDefinition upgrade);
public bool IsMaxed(UpgradeDefinition upgrade);
public void Take(UpgradeDefinition upgrade);        // throws if already maxed
public IReadOnlyDictionary<UpgradeDefinition, int> Owned { get; }
public void Reset();
```

The caller passes in the base value, so `RunUpgrades` doesn't need to know about any config asset.

### `CardDrawer` (plain C# class)

```csharp
public List<UpgradeDefinition> Draw(UpgradePool pool, RunUpgrades owned, int count, System.Random random);
```

Rules, for each card slot:

1. **Candidates:** every card in the pool that isn't maxed and isn't already in this offer.
2. **Prefer new families:** if any candidate is from a family not yet in this offer, or is `General`, pick only from those. Otherwise pick from all candidates.
3. **Pick evenly:** every candidate has the same chance. So Shield Plating comes up about as often as any single card, not one time in four.
4. **Return fewer cards** if there aren't enough candidates. Return an empty list if every card is maxed.

The `System.Random` is created once per run from a seed. The seed is logged on `RunStarted`, so a bug report with the seed can replay the same offers. The tests pass a fixed seed.

### `UpgradeManager` (MonoBehaviour, one in the scene)

- Owns the run's `RunUpgrades`, the `UpgradePool` and the random generator.
- On `RunStarted`: resets the upgrades and makes a new seed.
- `DrawOffer()`: returns the cards to show.
- `Take(card)`: adds a stack and raises `GameEvents.UpgradeTaken(card)`.
- **Static access for gameplay code:** `Upgrades.Stats` returns the scene's `RunUpgrades`. When there's no `UpgradeManager` in the scene, it returns an empty `RunUpgrades`, so every `Apply` gives the base value. Sandboxes keep working.

Rocks are prefabs spawned at runtime and can't hold a reference to a scene object, so gameplay code uses the static `Upgrades.Stats` instead of a serialized reference. It works the same way as `GameEvents`.

### Reading a stat in gameplay code

```csharp
// before
float reach = _config.FlameReach;
// after
float reach = Upgrades.Stats.Apply(StatId.FlameReach, _config.FlameReach);
```

Read the value when you use it. The lookup is a small dictionary, so reading it every frame is fine. If a script caches a value, refresh it on `GameEvents.OnUpgradeTaken`.

## Events (`GameEvents`)

| Event | Parameter | Raised by | Listeners |
|---|---|---|---|
| `UpgradeTaken` | `UpgradeDefinition` | `UpgradeManager.Take` | HUD (owned upgrades strip, later), audio, scripts that cache values |

## Game flow (#75)

- **New state:** `GameFlow.State.UpgradePick`. Time is frozen, like the other non-playing states (`Time.timeScale = 0`).
- **After a wave is cleared:**
  - Wave ≤ `LastPickAfterWave` (1–2) → `UpgradePick`.
  - Wave 3 → the Inferno (#54). No pick.
  - Endless waves after the Inferno (#55) → straight on to the next wave. No pick.
- **Entering `UpgradePick`:** call `DrawOffer()`.
  - **One or more cards:** show the card screen.
  - **No cards** (every card maxed): heal the planet by `EmptyPoolHeal`, show a short "Fully upgraded +5%" message, then go straight back to `Playing`.
- **After the player picks:** `Take(card)` → `Playing` → tell the wave director to start the next wave.
- **Version 1 has no skip and no reroll.** Add them later only if the playtest asks for them.

## Card screen (#77, `Scripts/UI`)

`UpgradeCardScreen` (the panel) and `UpgradeCardView` (one card), built with uGUI and TextMeshPro like the HUD.

**Layout (landscape)**
- A heading at the top: "WAVE 2 CLEARED" in Atomic Age.
- 1 to 3 cards in a row, centred on screen, away from the corners where the thumbs rest.
- Each card shows:
  - its family colour: Flame orange, Spear white-gold, Orbit blue, General neutral (the art guide gives the exact colours);
  - its icon;
  - its name in Jost SemiBold;
  - its effect line;
  - its stacks: pips (`●○` means "1 of 2 taken, this would be the 2nd"), or a **ONCE** tag.
- Each card is at least about 2 cm tall on a phone, so it's easy to tap with a thumb.

**Input**
- **One tap picks a card.** No confirm button, to keep runs fast.
- **Taps are ignored for 0.6 s after the cards appear** (unscaled time). The player's thumbs are usually still on the screen when the wave ends, and a stray tap would pick a card by accident. This uses the same idea as GameFlow's `_tapDelay`.
- **A pick happens on release, over the same card where the press started.** Sliding off the card cancels it.
- Use `Pointer.current` (touch and mouse), like GameFlow.

**Motion**
- Cards deal in over about 0.3 s, and the picked card pulses before the screen closes.
- Use unscaled time, because time is frozen during the pick.

## Adding a card

For each mechanic that has an upgrade (#47, #59, #61, #62, #63, #98):

1. If the stat is new, add it to the end of `StatId` with the next number.
2. Read the value through `Upgrades.Stats.Apply(StatId.X, _config.X)` instead of `_config.X`.
3. Create the asset `Data/Upgrades/Upgrade_<Name>` with its family, stacks and modifiers from the table above.
4. Add it to `UpgradePool_Main`.
5. Add a test that taking the upgrade changes the value you read.

## Tests (`Tests/EditMode`)

**`RunUpgradesTests`**
- `Add` and `Percent` follow the formula, and Percents add up (+20% twice is ×1.4).
- The result never goes below 0.
- `Take` past `MaxStacks` throws, and `IsMaxed` is true at the cap.
- `Reset` clears everything.
- An empty `RunUpgrades` returns the base value for every stat.

**`CardDrawerTests`** (fixed seed)
- No card appears twice in one offer.
- A maxed card is never offered.
- With cards left in 3 families, all 3 families are offered.
- A `General` card doesn't stop a second card of another family from being offered.
- When only 2 cards are left, 2 are offered. When none are left, the offer is empty.
- The same seed gives the same offers.

## Files

| File | Issue |
|---|---|
| `Scripts/Data/StatId.cs`, `StatModifier.cs`, `UpgradeDefinition.cs`, `UpgradePool.cs` | #76 |
| `Scripts/Upgrades/RunUpgrades.cs`, `CardDrawer.cs`, `UpgradeManager.cs`, `Upgrades.cs` (static access) | #76 |
| `Scripts/Flow/GameEvents.cs`: `UpgradeTaken` | #76 |
| `Scripts/Flow/GameFlow.cs`: `UpgradePick` state | #75 |
| `Scripts/UI/UpgradeCardScreen.cs`, `UpgradeCardView.cs`, card prefab | #77 |
| `Data/Upgrades/Upgrade_ExtraTank.asset`, `UpgradePool_Main.asset` | #76 |
| `Tests/EditMode/RunUpgradesTests.cs`, `CardDrawerTests.cs` | #76 |

## Open decisions

These are the defaults this spec uses. Change them here if the team decides otherwise.

| Question | Default here |
|---|---|
| A pick after wave 3, before the Inferno? | No: picks after waves 1–2 only |
| Picks between endless waves (#55)? | No |
| Percent stacks: add up or multiply? | Add up |
| Shield Plating's chance | The same as any other card |
| Skip or reroll? | Neither in version 1 |
| When every card is maxed | Heal 5% instead |
| Pause during the pick, with no time limit? | Yes |
