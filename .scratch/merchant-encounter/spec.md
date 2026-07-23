# Spec: Merchant Encounter on the South Path

Status: ready-for-agent

## Problem Statement

As a player, travelling south is a dead end — the game prints a "nothing
adventurous happens, you are bored" narrative and drops me back at the path
menu. Only the north path (the dragon) has any gameplay, so the branching
choice the game offers me is hollow: there is no reason to ever pick south, and
no way to prepare for the dragon fight before I take it on.

## Solution

Travelling south leads me to a **Merchant** who runs a small shop. Using
**Gold** I rolled at character creation, I can buy a **Magical Armor** (reduces
the damage I take) or a **Magical Weapon** (increases the damage I deal), then
head north and fight the dragon better equipped. The Merchant persists across
repeat south trips and re-offers whatever I haven't bought yet, so south becomes
a genuine, repeatable part of the adventure.

## User Stories

1. As a player, I want to roll for starting Gold during character creation, so
   that I begin the adventure with spending power like my other stats.
2. As a player, I want the Gold roll to use the same "type roll" beat as
   strength/agility/health, so that character creation feels consistent.
3. As a player, I want my Gold shown on my character sheet, so that I know what
   I can afford before I go shopping.
4. As a player, I want my Armor shown on my character sheet, so that I can see
   the protection I have bought.
5. As a player, I want travelling south to lead me to a Merchant, so that the
   south path is worth taking.
6. As a player, I want the Merchant to greet me and lay out his wares with
   prices, so that I understand my options.
7. As a player, I want to see each unsold item's price and effect, so that I can
   weigh armor against weapon.
8. As a player, I want to buy the Magical Armor for 60 Gold, so that the dragon's
   hits hurt me less.
9. As a player, I want to buy the Magical Weapon for 40 Gold, so that I deal more
   damage to the dragon.
10. As a player, I want a purchase to deduct the correct Gold and confirm my new
    balance, so that I can track my spending.
11. As a player, I want the Magical Armor to reduce each landed dragon hit by a
    flat amount, so that buying it visibly changes combat.
12. As a player, I want a landed hit to always cost me at least 1 health even
    with armor, so that armor is protection, not invulnerability.
13. As a player, I want the Magical Weapon to raise my existing weapon's maximum
    damage, so that I keep my occupation's identity while hitting harder.
14. As a player, I want my upgraded weapon shown as "magical" in my stats and in
    combat, so that I can see the enchantment took effect.
15. As a player, I want to buy both items in one visit if I can afford them, so
    that a lucky Gold roll is rewarded.
16. As a player, I want each item to be buy-once, so that I cannot stack the same
    upgrade repeatedly.
17. As a player who tries to re-buy an owned item, I want a clear "already
    bought" message and no change to my Gold or stats, so that I am not charged
    twice.
18. As a player who picks an item I cannot afford, I want a "not enough gold"
    message and to stay in the shop, so that I can choose something else or
    leave.
19. As a player, I want a "leave" option always available, so that I am never
    forced to buy.
20. As a player who enters an invalid choice at the shop, I want to be
    re-prompted rather than dropped out, so that a typo is harmless.
21. As a player, I want to leave the shop and return to the path menu, so that I
    can then travel north to the dragon.
22. As a player who travels south again, I want the Merchant to still be there
    offering only what I have not yet bought, so that I can come back to buy
    something I skipped.
23. As a player who has bought everything, I want the Merchant to tell me he has
    nothing left, so that revisits are not confusing.
24. As a player, I want the Merchant to reflect my purchases in the following
    dragon fight (more damage dealt, less damage taken), so that shopping
    matters.
25. As a non-English player (Spanish, French, Italian), I want every Merchant
    and Gold/Armor string in my language, so that the feature does not break the
    game's full localization.
26. As a player with no weapon in hand, I want the Merchant to decline to enchant
    rather than charge me, so that I am never charged for nothing.

## Implementation Decisions

- **New `Merchant` module**, parallel to `Combat`. Constructed from a `Player`
  and `Messages`. Exposes a thin console loop (`RunShop`) plus pure, testable
  operations: `PriceOf`, `IsSold`, `CanAfford`, `UnsoldItems`, and
  `TryPurchase`. `TryPurchase` returns an outcome — `Success`, `CannotAfford`,
  `AlreadyOwned`, or `NoWeapon` — and mutates the player. The console loop holds
  no economy logic; it only reads input and prints results, mirroring how
  `Combat.StartCombat` delegates to its pure pieces.
- **Prices and effects are named constants** on the Merchant: Armor 60 Gold,
  Weapon 40 Gold, Armor protection 3, Weapon damage bonus +5.
- **`Player` gains three fields**: `Gold`, `Armor` (default 0), and a
  `WeaponUpgraded` flag. The flag is explicit because "already enchanted" cannot
  be inferred from the weapon's maximum-damage number alone.
- **Gold roll** is `d20 × 5` (range 5–100), rolled once during character
  creation via a public `RollGold` that only sets `Gold`, so the range is
  testable without driving the console.
- **Magical Armor** sets `Player.Armor`. In combat, a landed dragon hit deals
  `max(1, damage − Armor)` — the reduction is applied where the dragon currently
  subtracts full damage, and the existing "never below zero health" clamp is
  preserved. This is a new defensive axis distinct from the existing Agility
  dodge roll (which avoids a hit entirely). See ADR-0002.
- **Magical Weapon** enchants the *existing* occupation weapon in place:
  maximum damage `+5` and `WeaponUpgraded` set. The weapon's canonical type is
  left unchanged so its translation lookup still resolves; the word "magical" is
  added at display time via a localized prefix. Flat `+5` was chosen over a
  fixed replacement weapon so every occupation gains equally (see ADR-0002).
- **Shop model**: buy-each-once loop. While any item is unsold, the shop lists
  every unsold item with its price plus a Leave option — even items the player
  cannot afford (transparency over hiding). An unaffordable pick is rejected in
  place; an owned item is excluded from the list. The "nothing for you" line
  appears only once **both** items are bought. This reconciled a tension found
  during implementation: an earlier "can't afford anything → dismiss" rule hid
  the wares from a poor player and was dropped in favour of transparency.
- **Persistence across visits**: the shop's sold/unsold state lives on the
  `Player`, so a fresh Merchant is created on each south trip yet re-offers only
  unsold items. No merchant-level state is retained between visits.
- **South-path wiring**: the south branch prints an arrival narrative (rewritten
  from the old "nothing happens" text to introduce the Merchant), runs the shop,
  then returns to the path menu so the player can go north.
- **Stat displays**: Gold and Armor are shown on both the character sheet and
  the combat header; the player's weapon name routes through the "magical"-aware
  display helper in the character sheet, the combat header, and the attack
  narration.
- **Localization**: all new strings (gold roll prompt, Gold/Armor labels, the
  "magical" prefix, and the full merchant vocabulary — greeting, balance, menu
  header, per-item lines, leave, purchase success, cannot-afford, already-owned,
  no-weapon, sold-out, farewell) are added to all four language sections of the
  language data, matching the standard set by ADR-0001.

## Testing Decisions

Good tests here assert **external behavior at the highest existing seam**, never
console wiring or private helpers. The console loop (`RunShop`) is intentionally
not tested directly — all economy behavior is reachable through the pure Merchant
API, so tests target that.

- **Merchant economy** (new `MerchantTests`): `CanAfford` at each price boundary
  (39/40/41, 59/60/61); `TryPurchase` success mutations (Gold deducted, armor
  set, weapon damage +5, `WeaponUpgraded` true); buy-once returns `AlreadyOwned`
  and leaves state unchanged; unaffordable returns `CannotAfford` and mutates
  nothing; missing weapon returns `NoWeapon` and keeps Gold; `UnsoldItems`
  excludes a purchased item while keeping a declined-but-unbought one. Prior art:
  `CombatTests` (constructs real `Player`/`Dragon`/`Messages`, asserts on public
  results).
- **Armor combat rule** (added to `DragonTests`): assertions are made
  deterministic by forcing every hit to land — a dragon with Strength 20 always
  hits and a player with Agility 0 never dodges. Overwhelming armor costs exactly
  1 health (floor); Armor 3 keeps loss within `[1, 9]`; Armor 0 reproduces the
  prior `[1, 12]` range (regression guard). Prior art: existing `DragonTests`
  `Attack_*` cases.
- **Gold roll** (added to `PlayerTests`): over many rolls, result is within
  `[5, 100]`, a multiple of 5, and mirrored onto `Gold`. Prior art: `DragonTests`
  range assertions on rolled stats.
- **Localization** (added to `MessagesTests`): every new key resolves (no `[key]`
  fallback) in all four languages, via a loop over the supported languages.
  Prior art: the existing `ReadDictionary_AllRequiredKeysExist*` tests.

## Out of Scope

- No other Gold sink — leftover Gold has no further use, and there is no
  selling, refunding, or haggling.
- No new items beyond the one armor and the one weapon upgrade; no consumables,
  potions, or stackable upgrades.
- No race/occupation variation in Gold amount or prices.
- The dragon does not gain armor; the reduction rule applies only to the player.
- No orthographically-perfect localization (the project uses unaccented ASCII by
  convention, per ADR-0001); the "magical" prefix is a simple pre-position and
  is not grammatically inflected per language.
- No persistence of Gold/purchases across separate playthroughs.

## Further Notes

- This feature introduces the project's first economy and its first
  damage-reduction combat rule; both rationale and rejected alternatives are
  recorded in `docs/adr/0002-merchant-encounter-and-economy.md`.
- Domain vocabulary (Merchant, Gold, Armor, Magical Weapon, Buy-once) is fixed in
  `CONTEXT.md`; note that "defense roll" already means the Agility dodge, so
  Armor must never be called "defense."
- The feature has already been implemented and verified against this spec: the
  full suite passes (111 tests, up from 91) and manual playthroughs confirmed the
  shop, buy-once rejection, persistent re-offer, and the magical weapon
  (maximum damage 12 → 17) appearing in the combat header.
