# Spec: Healing Potion

Status: done

## Problem Statement

As a player, once a fight with the dragon starts I am locked into trading blows
until one of us drops — my health only ever goes down. There is no way to spend
resources to stay alive, so a bad run of the dragon's rolls is unrecoverable and
my leftover Gold after shopping has nothing left to buy. The Merchant sells only
permanent, buy-once upgrades (Armor, Magical Weapon); there is no consumable in
the game and no way to heal.

## Solution

Add a **Potion**: a consumable I can buy from the Merchant, carry several of, and
drink during the dragon fight to restore health. Each Potion heals a fixed
amount, up to the health I started with — so it is a genuine safety valve, not a
way to grow unboundedly strong. Drinking one in combat is a real tactical choice:
it takes the place of my attack that round, so I heal but the dragon still gets
its swing. Potions give leftover Gold a second sink and give me a way to survive
a fight that is going badly.

## User Stories

1. As a player, I want a starting **MaxHealth** equal to the health I roll at
   creation, so that "full health" has a fixed meaning to heal back toward.
2. As a player, I want my health shown as `current / max`, so that I can see how
   much a heal could restore.
3. As a player, I want to buy a **Potion** from the Merchant for a small amount
   of Gold, so that my leftover Gold is worth something.
4. As a player, I want to buy **several** Potions across one or more visits, so
   that I can stock up for the fight.
5. As a player, I want each Potion purchase to deduct the correct Gold and
   increment my Potion count with a confirmation, so that I can track my supply.
6. As a player, I want the Potion to stay on the Merchant's menu no matter how
   many I have bought, so that it never "sells out" like the buy-once items.
7. As a player, I want my Potion count shown on my character sheet and in the
   combat header, so that I know how many I am carrying into the fight.
8. As a player in combat, I want a "use potion" option alongside attack and
   retreat, so that I can heal mid-fight.
9. As a player who drinks a Potion in combat, I want to restore a fixed amount of
   health, so that the heal is reliable when I am counting on it.
10. As a player, I want a heal to stop at my MaxHealth, so that I cannot overheal
    past where I started.
11. As a player who drinks a Potion instead of attacking, I want the dragon to
    still take its turn, so that healing is a real trade-off and not free.
12. As a player who picks "use potion" with none left, I want a clear message and
    to keep my turn, so that a wasted keypress does not cost me a swing.
13. As a player who picks "use potion" while already at full health, I want a
    clear message and to keep both my turn and the Potion, so that I never burn a
    scarce, paid-for Potion for nothing.
14. As a non-English player (Spanish, French, Italian), I want every Potion,
    MaxHealth, and heal string in my language, so that the feature does not break
    the game's full localization.

## Implementation Decisions

- **Consumable model, not buy-once.** `Player` gains `PotionCount` (int, default
  0). Unlike Armor/`WeaponUpgraded`, a Potion is a quantity that is spent, so it
  is deliberately *not* modeled through the Merchant's `IsSold` ownership flag.
- **New `MaxHealth` on `Player`**, set once at character creation to the rolled
  `HealthPoints`. Healing clamps: `HealthPoints = min(MaxHealth, HealthPoints +
  PotionHealAmount)`. This mirrors ADR-0002's explicit `max(1, damage − Armor)`
  floor — the codebase favors named, clamped combat math. See ADR-0003.
- **Fixed heal amount.** `PotionHealAmount = 10`, a named constant like
  `ArmorProtection` / `WeaponDamageBonus`. Chosen over a rolled heal so a scarce,
  paid-for Potion is a dependable safety valve, not another gamble.
- **Merchant sells Potions, buy-many.** `Merchant.Item` gains a `Potion` member,
  explicitly special-cased: `IsSold(Potion)` always returns `false` (so a Potion
  is always listed and `UnsoldItems` always includes it), and `TryPurchase(Potion)`
  checks `CanAfford`, then deducts `PotionPrice` and increments `PotionCount`,
  returning `Success` with **no** ownership flip. Price is a named constant
  `PotionPrice = 15`. One clearly-commented "consumable, not buy-once" branch
  reuses the existing shop loop, afford logic, and localization plumbing rather
  than duplicating a parallel purchase path.
- **Use in combat as a turn action.** The combat prompt gains `p` / `potion`
  alongside `a` / attack and `r` / retreat. Choosing `p`:
  - with no Potions: prints a "no potions" message and **re-prompts** — no heal,
    no dragon turn;
  - at full health (`HealthPoints == MaxHealth`): prints an "already full"
    message and **re-prompts** — the Potion is **not** consumed, no dragon turn;
  - otherwise: consumes one Potion (`PotionCount--`), heals (clamped to
    MaxHealth), prints the heal result, and **then the dragon attacks** — the
    heal replaces the player's attack that round.
  A Potion is only spent when it actually heals; guards never cost a turn,
  matching how the shop and combat loops re-prompt on invalid input instead of
  penalizing.
- **Isolated, testable heal.** The heal is a pure, string-returning method on the
  player (mirroring `Attack`) so its clamping and count decrement are unit-tested
  without driving the combat console loop.
- **Stat displays.** `PotionCount` is shown on the character sheet
  (`DisplayStats`) and in the combat header (`GetCombatStatsDisplay`); HP is shown
  as `HealthPoints / MaxHealth` in both.
- **Localization.** Every new string — Potion menu line and price, purchase
  confirmation, the combat "use potion" option, the heal narration, "no potions",
  "already full", and the Potion / MaxHealth stat labels — is added to all four
  language sections of `language_data.json`, per ADR-0001/0002.

## Testing Decisions

As with the Merchant, tests assert **external behavior at the highest existing
seam** — the pure Potion/Merchant API and the string-returning heal — never the
console loop or private helpers.

- **Potion purchase** (added to `MerchantTests`): `CanAfford(Potion)` around the
  15-Gold boundary (14/15/16); `TryPurchase(Potion)` deducts 15 and increments
  `PotionCount`; a second purchase succeeds again (buy-many — count goes to 2,
  never `AlreadyOwned`); `IsSold(Potion)` is always false and `UnsoldItems`
  always contains `Potion` even after purchases; an unaffordable Potion returns
  `CannotAfford` and mutates nothing.
- **Heal rule** (added to `PlayerTests`): healing from below max restores exactly
  `PotionHealAmount` and decrements `PotionCount`; a heal that would exceed
  MaxHealth clamps to MaxHealth; healing at full health is a no-op that leaves
  both `HealthPoints` and `PotionCount` unchanged; healing with zero Potions is a
  no-op. `MaxHealth == starting HealthPoints` immediately after creation
  (regression guard).
- **Combat potion turn** (added to `CombatTests`/`DragonTests` as fits the seam):
  drinking in combat heals and the dragon still takes its turn; the zero-potion
  and full-health guards do not advance the dragon's turn. Assertions are made
  deterministic the same way the armor tests are (force hits via dragon
  Strength 20 / player Agility 0 where a landed hit is needed).
- **Localization** (added to `MessagesTests`): every new key resolves (no `[key]`
  fallback) in all four languages, via the existing supported-languages loop.

## Out of Scope

- **No "find" source.** Potions are Merchant-only this pass; a loot/find beat on a
  path is a deferred follow-up that this design leaves room for.
- **No after-combat use.** The game ends on the dragon fight's outcome, so there
  is no between-encounters surface; Potions are used in combat only.
- **No rolled or scaling heal, no potion tiers**, and no other consumables.
- **No overheal** — healing never exceeds MaxHealth; there is no temporary or
  bonus health.
- **No selling, refunding, or Potion price variation** by race/occupation.
- **No persistence** of Potions or Gold across separate playthroughs.

## Further Notes

- This feature introduces the project's first **consumable** and its first
  **health ceiling** (`MaxHealth`); rationale and rejected alternatives (buy-once
  boolean Potion, overheal, rolled heal, a "find" source, a free heal, and
  burning a Potion on misuse) are recorded in
  `docs/adr/0003-healing-potion.md`.
- Domain vocabulary (**Potion**, **MaxHealth**) is fixed in `CONTEXT.md`. Note
  that "Potion" must not be called elixir/remedy/tonic/"healing item", and
  "MaxHealth" is the starting HealthPoints ceiling — distinct from the current
  HealthPoints value.
- The Merchant's `Item` enum now holds two *kinds* of thing (permanent buy-once
  vs. consumable buy-many); the `Potion` special-case in `IsSold`/`TryPurchase`
  is the one place that distinction lives and must stay clearly commented.
