# Handoff: Checkpoint Feature — Codebase Exploration

Status: exploration complete, requirements discussion in progress (no spec yet, no code written)

## Goal

A **simple checkpoint feature so a player's progress isn't lost when the player
loses**. The player only ever "loses" during the dragon fight. Today, losing
ends the program with a printed "defeat" line and discards the entire run.

This document captures the codebase exploration so the design/spec discussion
can continue without re-exploring.

---

## 1. What player/game state currently exists

All of a "run" lives on one `Player` object (`Player.cs:5-30`):

| Field | Line | Represents | Rolled at creation | Changed by shopping | Changed in combat |
|---|---|---|---|---|---|
| `Name` (string) | 5 | Character name | yes | — | — |
| `Race` (string) | 6 | Race (canonical, e.g. "Halfling") | yes | — | — |
| `Occupation` (string) | 7 | Occupation (drives weapon) | yes | — | — |
| `Strength` (int) | 9 | attack-hit threshold | yes | — | — |
| `Agility` (int) | 10 | dodge threshold | yes | — | — |
| `HealthPoints` (int) | 11 | current HP | yes | — | falls (`Dragon.cs:101`), rises via potion (`Player.cs:304`) |
| `MaxHealth` (int) | 16 | HP ceiling, locked to rolled HP | yes | — | heal clamps to it |
| `Gold` (int) | 18 | currency, d20x5 | yes | deducted (`Merchant.cs:72,82,91`) | — |
| `Armor` (int) | 19 | flat damage reduction (0 default) | starts 0 | set to 3 (`Merchant.cs:73`) | — |
| `WeaponUpgraded` (bool) | 20 | weapon enchanted flag | starts false | set true (`Merchant.cs:93`) | — |
| `PotionCount` (int) | 24 | consumable qty | starts 0 | incremented (`Merchant.cs:83`) | decremented (`Player.cs:301`) |
| `Weapon` (Weapon?) | 30 | weapon object reference | assigned by occupation (`Player.cs:90-107`) | its `MaxDamage` mutated in place (`Merchant.cs:92`) | — |
| `_die` (Die) | 3 | private readonly RNG | — | — | — |
| `PotionHealAmount` | 28 | `const int = 10` (not instance state) | — | — | — |

State splits three ways: **rolled at creation**, **changed by shopping**,
**changed in combat**. Armor and PotionCount start at zero-defaults, not rolled.

**`Weapon` (`Weapon.cs`)** is a separate mutable object (`Type`, `MaxDamage`,
`AsciiArt`, all settable). The merchant enchant mutates `MaxDamage` **in place**
on the shared instance (`Merchant.cs:92`) — it does not create a new Weapon.

**`Dragon` (`Dragon.cs`):** `Name` ("Smolderfang"), `Strength`, `Agility`,
`HealthPoints` (all d20-rolled once in ctor), `Weapon` ("claws"), private `_die`.
Its `HealthPoints` is mutated during combat (`Player.cs:273`). One instance is
created in `StartGame` (`Game.cs:13`) and reused for the session.

**`Combat` (`Combat.cs:1-15`):** references `player`/`dragon`/`messages` + a
`PlayerRetreated` bool. Constructed fresh per fight (`Game.cs:165`). No durable
state.

**`Merchant` (`Merchant.cs:6-28`):** references `player`/`messages` + price/effect
constants (`ArmorPrice=60`, `WeaponPrice=40`, `PotionPrice=15`,
`ArmorProtection=3`, `WeaponDamageBonus=5`). **Holds no sold-state of its own.**

## 2. What happens when the player loses

1. Dragon's swing: `damageTaken = max(1, damage - Armor)`,
   `player.HealthPoints -= damageTaken`, clamped to 0 (`Dragon.cs:100-104`).
2. Each player action ends with the dragon swinging via
   `DragonSwingFellsPlayer()` (`Combat.cs:84-88`), returning
   `player.HealthPoints <= 0`.
3. In `StartCombat`, the attack branch (`Combat.cs:72`) and potion branch
   (`Combat.cs:59`) `return false` when felled. `false` = did not win.
4. `HandleDragonEncounter`: `bool playerWon = combat.StartCombat()`
   (`Game.cs:166`). `PlayerRetreated` is false on death, so it falls to
   `EndGame(false, false, messages)` (`Game.cs:174`).
5. `EndGame` prints the `"defeat"` message (`Game.cs:97-98`).
6. Control returns to `StartGame` where `running=false` and
   `inAdventureMenu=false` were already set on the north path (`Game.cs:74-75`).
   Both loops exit, `StartGame` returns, process ends.

**State discarded: everything.** The `Player` (+ its mutated `Weapon`, and the
Dragon's reduced HP) are locals that go out of scope. **No retry, no continue.**

## 3. Where the current game state is stored

- The `Player` instance is a **local variable** in the `choice == "1"` branch of
  `StartGame`'s menu loop (`Game.cs:46`). Scope = one adventure iteration. Passed
  by reference into `Merchant`, `HandleDragonEncounter` -> `Combat`; no one holds
  it beyond the call stack.
- The `Dragon` is created once at `StartGame` top (`Game.cs:13`), shared for the
  session.
- `Messages` created once (`Game.cs:29`), threaded everywhere.
- **Nothing is `static`; nothing is persisted.** The only file I/O is
  `Messages.ReadDictionary` reading `language_data.json` (read-only,
  `Messages.cs:43-66`). ADR-0003 / potion spec explicitly state "no persistence
  across separate playthroughs" (`.scratch/potion/spec.md:136`).
- Ownership is entirely stack-based; on `StartGame` return everything is GC'd.

## 4. What would need to be captured for a checkpoint

Snapshot every mutable `Player` field:

- `Name`, `Race`, `Occupation` (strings, fixed after creation — copy by value)
- `Strength`, `Agility`, `MaxHealth` (ints, fixed after creation)
- `HealthPoints`, `Gold`, `Armor`, `PotionCount` (the varying ints)
- `WeaponUpgraded` (bool)
- **`Weapon` — the tricky one.** Reference type whose `MaxDamage` is mutated in
  place (`Merchant.cs:92`). A shallow reference copy would alias — a later
  enchant would retroactively change the checkpoint. A faithful snapshot must
  **deep-copy the Weapon** (clone `Type`/`MaxDamage`/`AsciiArt`).

**Merchant "sold" state lives on the Player, not the Merchant.** `IsSold` derives
ownership from `player.Armor > 0` (armor) and `player.WeaponUpgraded` (weapon)
(`Merchant.cs:41-49`); potions are never "sold" (`Merchant.cs:45-46`). A fresh
Merchant is made each visit (`Game.cs:64-66`). **Consequence: capturing `Armor`,
`WeaponUpgraded`, `Weapon.MaxDamage`, and `PotionCount` on the Player fully
captures shop state** — no separate merchant snapshot needed.

Whether to also snapshot the **Dragon's HealthPoints** is a design decision (see
§6).

## 5. Existing code / patterns to reuse

- **Object-initializer construction is the established seam.** Tests build
  players without the console via `new Player { Name=..., HealthPoints=... }`
  (`CYOATests/PlayerTests.cs:73`, `CYOATests/MerchantTests.cs:12-22`). Restore can
  populate a Player the same way — no new constructor needed. All relevant fields
  have public get/set.
- **Pure, console-free mutation methods** already exist and are unit-tested
  (`RollGold`, `RollHealthPoints`, `UsePotion`, `TryPurchase`). A snapshot/restore
  method on `Player` fits this convention and is testable the same way.
- **Named-constant convention** (`PotionHealAmount`, `ArmorProtection`,
  `PotionPrice`) — follow suit for any checkpoint constant.
- **`.scratch/<slug>/spec.md` + ADR pattern** (`.scratch/potion/spec.md`,
  `docs/adr/0003-*.md`) is the team's spec format — mirror it (Problem / Solution
  / User Stories / Implementation Decisions / Testing / Out of Scope).
- **Localization plumbing** (`Messages.GetMessage`, four language sections in
  `language_data.json`) — any new player-facing string must be added to all four
  languages (ADR-0001/0002, potion spec §Localization).
- **`Weapon` is a plain 3-field data class** — trivial to clone for a deep
  snapshot.

## 6. Open design questions to resolve before writing the spec

1. **Where is the checkpoint captured?** Loss only happens in the dragon fight,
   after shopping is over. Natural point: **right before combat starts**
   (entering `HandleDragonEncounter` `Game.cs:147`, or before
   `Combat.StartCombat`), snapshotting the post-shopping player. One-shot at
   combat entry vs. continuous?
2. **Weapon deep vs. shallow copy.** Merchant mutates `Weapon.MaxDamage` in place;
   a shallow copy aliases. Spec must call for a deep copy. **Most likely
   implementation bug.**
3. **Does the Dragon reset on retry?** One Dragon instance (`Game.cs:13`), HP
   reduced during the fight. A naive retry faces a partially-damaged dragon.
   Decide: fresh full-HP dragon vs. resume damaged.
4. **The `_die` RNG.** `Player._die` / `Dragon._die` are `private readonly`
   self-constructed. A restored Player gets a new `_die` — fine functionally, but
   no deterministic-seed seam if reproducible retries were ever wanted.
5. **Restore mechanism / control flow.** Today a loss unwinds out and ends the
   program. A checkpoint needs new control flow so that after "defeat" the player
   is re-seated with the snapshot and re-enters combat — `running`/
   `inAdventureMenu` are currently both forced false on the north path
   (`Game.cs:74-75`).
6. **Snapshot ownership/lifetime.** Nothing is static/persisted today. Decide:
   in-memory object held by `Game` for the session (simplest, matches "no
   cross-playthrough persistence") vs. written to disk (larger scope, no existing
   write infrastructure).
7. **Retries / potion refund.** Restoring the pre-fight snapshot brings back full
   HealthPoints and the pre-fight PotionCount — effectively refunding potions/HP
   spent in the failed attempt. Confirm that is the intended "progress isn't lost"
   semantics vs. resuming exactly where you died.

## Relevant files

`Game.cs`, `Player.cs`, `Combat.cs`, `Dragon.cs`, `Merchant.cs`, `Weapon.cs`,
`Messages.cs`, `Program.cs`, `CONTEXT.md`, `docs/adr/0003-healing-potion.md`,
`.scratch/potion/spec.md`, and test seams in `CYOATests/PlayerTests.cs` /
`CYOATests/MerchantTests.cs`.

---

## Discussion state (open, not yet decided)

Leaning proposal (not confirmed): snapshot the fully-equipped Player right before
combat (deep-copying the Weapon), and on defeat restore it and re-face a fresh
full-HP dragon — all in-memory, no save files.

Undecided with the user:
- Retry flow: restore + fresh dragon vs. restore + offer choice vs. resume
  damaged dragon.
- Whether retry drops the player back *earlier* (path choice / re-shop) rather
  than just re-fighting.
- Process scope: full spec + ADR + CONTEXT.md entry, spec-only-then-pause, or
  just code it.
