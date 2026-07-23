# ADR 0002: Merchant Encounter, Gold Economy, and Armor Combat Rule

- **Status:** Accepted
- **Date:** 2026-07-22
- **Deciders:** Brailey Green

## Context

The south path was a dead end — it printed `south_path_narrative` and looped
back to the path menu. We wanted travelling south to lead to a **Merchant** who
sells a **Magical Armor** or a **Magical Weapon**.

The existing game had none of the concepts this feature needs:

- **No economy.** There is no currency anywhere in the code or tests, so "buy"
  had nothing to spend.
- **No protection concept.** The only way a combatant avoids damage is the
  defense roll (`d20 ≤ Agility` dodges entirely; otherwise the *full* weapon
  damage lands). There was no damage-reduction step to increase.
- **A single weapon slot.** The player carries one occupation weapon whose
  `MaxDamage` drives `Die.Roll(MaxDamage)`.

So the feature introduces three new domain concepts at once — a Merchant, Gold,
and Armor — and one of them (Armor) changes combat math. That combination is
what makes this ADR-worthy: the choices are hard to reverse (Player state and
`Dragon.Attack` both change), surprising (Armor reduces flat damage in a game
that otherwise resolves damage avoidance by dodge roll), and the result of real
trade-offs.

## Decision

Add a Merchant on the south path, backed by a Gold economy and an Armor combat
rule.

**Economy**

- `Player.Gold`, rolled once at character creation as `Die.Roll(20) × 5` →
  **5–100**, using the same interactive "type `roll`" beat as the other stats.
- Prices are named constants: **Armor = 60 gold**, **Magical Weapon = 40 gold**.

**Items**

- **Magical Armor** sets `Player.Armor = 3` (flat). `Dragon.Attack` changes so a
  landed hit deals `max(1, damage − Armor)` — the player always loses at least
  1 HP, never 0 or negative.
- **Magical Weapon** enchants the *existing* occupation weapon in place:
  `MaxDamage += 5`, `Type` re-flavored as magical, and a `WeaponUpgraded` flag
  set. No new weapon or weapon slot.

**Interaction**

- Travelling south prints the existing arrival narrative, then opens the shop.
- The shop is a **buy-each-once loop**: it lists every *unsold* item with its
  price plus a **Leave** option. An unaffordable pick shows a "can't afford"
  message and stays in the shop; invalid input re-prompts. A player can leave
  with **both** items only by rolling ~100 gold (60 + 40).
- The Merchant **persists across repeat south trips**, re-offering only unsold
  items. Whenever any item is still unsold the wares and prices are shown (even
  if the player can't currently afford them — transparency over hiding); the
  "nothing for you" line appears only once **both** items have been bought. The
  player then returns to the path menu and can travel north to fight the dragon
  with the upgrades.

**Structure**

- A new `Merchant` class parallel to `Combat`: a thin console `RunShop()` loop,
  plus pure `CanAfford` / `TryPurchase` methods that return an outcome (success
  / can't-afford / already-owned) and mutate the player. Console I/O stays out
  of the testable logic, matching how `Combat` isolates `StartCombat` from
  `GetCombatStatsDisplay` and the string-returning `Attack` methods.
- `Player` gains `Gold`, `Armor` (default 0), and a `WeaponUpgraded` flag. Gold
  and Armor are shown in both the character sheet (`DisplayStats`) and the
  combat header (`GetCombatStatsDisplay`).

**Localization**

- Every new player-facing string (merchant greeting, shop menu, item names and
  prices, purchase confirmations, can't-afford, sold-out, and the Gold/Armor
  stat labels) is added to **all four languages** in `language_data.json`,
  upholding the standard set by ADR-0001.

## Consequences

### Positive

- The south path is now meaningful and feeds back into the dragon fight.
- Combat gains a second, testable defensive axis (flat reduction) distinct from
  the dodge roll, without removing the dodge roll.
- Purchase logic is pure and unit-testable; console I/O stays in `RunShop`.

### Negative

- `Dragon.Attack`'s damage-application block now has two clamps to keep in
  sync — the new `max(1, damage − Armor)` floor and the existing
  `if (player.HealthPoints < 0)` guard.
- Language support must stay in sync across the JSON, `SupportedLanguages`, and
  now a larger set of keys; a missing key surfaces as a visible `[key]` string.
- Leftover Gold has no other sink, so a high roll can leave unused currency.

### Verification performed

New `MerchantTests.cs` plus additions to `PlayerTests` / `DragonTests` /
`MessagesTests` — all green (111 tests pass, up from 91), and manual
playthroughs confirmed the shop, buy-once rejection, persistent re-offer, and
the "magical" weapon (MaxDamage 12 → 17) in the combat header:

- Gold roll lands in 5–100.
- `CanAfford` around each price boundary (39/40/41, 59/60/61).
- `TryPurchase(weapon)`: gold −40, `MaxDamage += 5`, `WeaponUpgraded == true`.
- `TryPurchase(armor)`: gold −60, `Armor == 3`.
- Buy-once: a second purchase of an owned item is a no-op (state unchanged).
- Can't-afford: purchase is a no-op.
- Re-offer excludes owned items; a declined-but-affordable item remains offered.
- Combat: landed hit with `Armor = 3` reduces HP by `damage − 3`; `damage ≤ 3`
  costs exactly 1 HP; `Armor = 0` reproduces today's behavior (regression).
- Every new message key resolves (no `[key]`) in all four languages.

## Alternatives Considered

**Free one-time choice instead of Gold.** Offer armor *or* weapon at no cost.
Rejected — it discards the economy entirely; we chose Gold so affordability is a
real decision the player and tests can exercise.

**Armor as an Agility boost (better dodge).** Reuses the existing defense roll
with zero new combat math. Rejected — thematically backwards ("plate mail makes
you nimbler") and it overlaps with the Agility bonus Elves/Halflings already get.

**Replace the weapon with a fixed magical weapon (`MaxDamage 15`).** Rejected as
unfair across classes (a thief gains +9, a fighter only +3, with a possible
downgrade edge case) and it would need new display-map entries in all four
languages. A flat `+5` enchant treats every occupation equally.

**Merchant appears once, first south trip only.** Rejected — declining an item
once would lose it forever, which punishes a player saving Gold. Persisting the
Merchant reuses the same sold/unsold state that buy-once already requires.

**Unlimited purchases.** Rejected — with the south loop and a `+5`-per-buy
weapon, this is an infinite-damage exploit. Buy-once caps it.
