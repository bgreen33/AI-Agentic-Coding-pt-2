# ADR 0003: Healing Potion — a Buy-Many Consumable and a Health Ceiling

- **Status:** Accepted
- **Date:** 2026-08-05
- **Deciders:** Brailey Green

## Context

Once the dragon fight starts the player is locked into trading blows until one
side drops — HealthPoints only ever falls. There is no way to spend resources to
stay alive, so a bad run of the dragon's rolls is unrecoverable. At the same
time, the Merchant (ADR-0002) sells only permanent, buy-once upgrades (Armor,
Magical Weapon), so leftover Gold after shopping has nothing left to buy. The
game had **no consumable** and **no way to heal**.

We wanted a **Potion**: something the player buys from the Merchant, carries
several of, and drinks mid-fight to recover health — a genuine safety valve and
a second sink for Gold.

Two concepts the game did not have make this ADR-worthy:

- **No consumable.** Every purchasable so far is a buy-once effect tracked by an
  ownership flag (`Armor > 0`, `WeaponUpgraded`). A Potion is a *quantity that is
  spent*, which the ownership model cannot express.
- **No health ceiling.** HealthPoints only ever decreases, so there was no notion
  of "full" to heal back toward, and nothing stopping a heal from overshooting.

## Decision

Add a **Potion** consumable, backed by a new **MaxHealth** ceiling and a
combat-turn heal action.

**State (`Player`)**

- `MaxHealth`, locked once at character creation to the rolled `HealthPoints`, so
  `MaxHealth == starting HealthPoints`.
- `PotionCount` (int, default 0) — a spent quantity, deliberately *not* modeled
  through an `IsSold` ownership flag.
- `PotionHealAmount = 10`, a named constant like `ArmorProtection` /
  `WeaponDamageBonus`.

**Heal rule**

- A pure, string-returning `Player.UsePotion` (mirroring `Attack`): it clamps
  `HealthPoints = min(MaxHealth, HealthPoints + PotionHealAmount)`, decrements
  `PotionCount`, and is a no-op that returns a guard message with none left or at
  full health. The clamp mirrors ADR-0002's `max(1, damage − Armor)` floor — the
  codebase favors named, clamped combat math. Isolating the heal on the player
  lets its clamping and decrement be unit-tested without the combat console loop.

**Merchant (buy-many)**

- `Merchant.Item` gains a `Potion` member; price is a named constant
  `PotionPrice = 15`.
- `IsSold(Potion)` **always** returns false and `TryPurchase(Potion)` checks
  `CanAfford`, deducts `PotionPrice`, and increments `PotionCount` with **no**
  ownership flip. So the Potion is always listed, `UnsoldItems` always includes
  it, and it can be bought repeatedly. One clearly-commented "consumable, not
  buy-once" branch in each of `IsSold` / `TryPurchase` reuses the existing shop
  loop, afford logic, and localization plumbing rather than duplicating a
  parallel purchase path.

**Combat (a turn action)**

- The combat prompt gains `p` / `potion` alongside `a` / attack and `r` /
  retreat. Choosing `p`:
  - with **no Potions**: prints "no potions" and re-prompts — no heal, no dragon
    turn;
  - at **full health**: prints "already full" and re-prompts — the Potion is
    **not** consumed, no dragon turn;
  - otherwise: consumes one Potion, heals (clamped), prints the result, and
    **then the dragon attacks** — the heal replaces the player's attack.
  A Potion is only spent when it actually heals; the guards never cost a turn,
  matching how the shop and combat loops re-prompt on invalid input.

**Display & localization**

- `PotionCount` is shown on the character sheet (`DisplayStats`) and combat
  header (`GetCombatStatsDisplay`); HP is shown as `HealthPoints / MaxHealth` in
  both.
- Every new string (Potion menu line + price, purchase confirmation, the combat
  option in `attack_prompt`, the heal narration, "no potions", "already full",
  and the `stats_potions` label) is added to **all four** languages in
  `language_data.json`, upholding ADR-0001/0002.

## Consequences

### Positive

- The dragon fight has a real safety valve, and leftover Gold has a second sink.
- Purchase and heal logic stay pure and unit-testable; console I/O stays in
  `RunShop` / `StartCombat`.
- The combat loop is now action-driven (attack / potion / retreat chosen up
  front), which reads more clearly than the previous attack-then-confirm loop.

### Negative

- `Merchant.Item` now mixes two kinds of thing — buy-once upgrades and a
  buy-many consumable. The `Potion` special-case in `IsSold` / `TryPurchase` is
  the **single place** that distinction lives and must stay clearly commented.
- Because a Potion is never "sold", `UnsoldItems` is never empty, so the
  `merchant_sold_out` branch is now effectively unreachable (kept as a defensive
  guard).
- `stats_health` is a shared label; the `x / y` formatting lives at the call
  sites (player only), while the dragon still shows a bare HealthPoints.

### Verification performed

New tests plus additions to existing suites — all green (129 tests pass, up from
111):

- **Player:** `MaxHealth == starting HealthPoints` after `RollHealthPoints`; a
  heal from below max restores exactly 10 and decrements the count; a heal past
  max clamps to MaxHealth; a full-health heal and a zero-Potion heal are no-ops
  that leave HealthPoints and PotionCount unchanged.
- **Merchant:** `CanAfford(Potion)` at 14/15/16; `TryPurchase(Potion)` deducts 15
  and increments the count; a second purchase succeeds again (count 2, never
  `AlreadyOwned`); `IsSold(Potion)` is always false and `UnsoldItems` always
  contains it; an unaffordable Potion is a no-op.
- **Combat:** drinking heals and the dragon still takes its turn; the zero-Potion
  and full-health guards do not advance the dragon's turn (deterministic via
  dragon Strength 20 / player Agility 0).
- **Localization:** every new key resolves (no `[key]`) in all four languages.

## Alternatives Considered

**Buy-once boolean Potion.** Model the Potion like Armor/Weapon with an ownership
flag. Rejected — it caps the player at a single heal and cannot express a carried
supply; a consumable is fundamentally a quantity, not an on/off effect.

**Overheal (no cap).** Let a heal push HealthPoints above the starting value.
Rejected — it turns a safety valve into an unbounded power creep and removes the
fixed meaning of "full health". MaxHealth exists precisely to clamp this.

**Rolled/scaling heal.** Heal a `Die.Roll`-based or level-scaled amount. Rejected
— a scarce, paid-for Potion should be a *dependable* safety valve, not another
gamble; a fixed `PotionHealAmount` mirrors the other named combat constants.

**A "find" source for Potions.** Loot a Potion on a path instead of buying it.
Rejected for this pass — it dilutes the Gold sink the Merchant needs; left as a
deferred follow-up the design leaves room for.

**A free (no-turn) heal.** Let drinking heal without giving the dragon its swing.
Rejected — a free heal is strictly dominant and trivializes the fight; making the
heal replace the attack keeps it a real trade-off.

**Burning a Potion on misuse.** Consume the Potion (and/or spend the turn) when
the player picks `p` with none left or at full health. Rejected — it punishes a
wasted keypress; the guards re-prompt for free, matching how the shop and combat
loops already treat invalid input.
