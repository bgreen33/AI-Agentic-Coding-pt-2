# ADR 0004: Checkpoint — Retry the Dragon Fight

- **Status:** Accepted
- **Date:** 2026-08-05
- **Deciders:** Brailey Green

## Context

The dragon fight is the only place a player can lose, and it turns on the
dragon's rolls as much as the player's. Today a loss prints a single `"defeat"`
line and the program ends: the rolled character and every Merchant purchase —
Armor, the Magical Weapon, Potions, leftover Gold — are locals that go out of
scope and are discarded (see the Checkpoint handoff and `Game.cs`). A player who
built a character and shopped carefully has no way to take another swing at the
fight without starting a brand-new game from scratch.

We wanted a **Checkpoint**: a snapshot of the fully-shopped character taken the
moment the dragon fight begins, so that on defeat the player can *retry* the same
fight instead of losing the whole run to one bad run of the dragon's dice. The
scope is deliberately narrow — "retry the fight," not "resume the run" and not a
save system.

## Decision

Add a **Checkpoint**: at combat entry, snapshot the player by value and record
the dragon's starting HealthPoints; on defeat, prompt to retry, and on "yes"
restore from the snapshot and re-enter the same fight.

**Capture point — combat entry, once.**

- The Checkpoint is taken once, at the moment the player commits to the fight
  (choosing attack at the dragon-encounter prompt, immediately before combat).
  This is the fully-shopped, undamaged state. It is captured **once before the
  retry loop and never re-captured between attempts**, so every retry restores
  the same pristine starting state.

**`Player.Clone()` — a deep copy.**

- A new pure, console-free `Player.Clone()` returns a new `Player` carrying every
  field by value — `Name`, `Race`, `Occupation`, `Strength`, `Agility`,
  `HealthPoints`, `MaxHealth`, `Gold`, `Armor`, `WeaponUpgraded`, `PotionCount` —
  and a **new `Weapon` instance** copying `Type`, `MaxDamage`, and `AsciiArt`.
- The deep copy of the Weapon is **mandatory**: the Merchant enchant mutates
  `Weapon.MaxDamage` **in place** on the shared instance (`Merchant.cs`), so a
  shared reference in the snapshot would be retroactively altered by a later
  enchant. `Clone()` is the single place this deep-copy logic lives, mirroring the
  pure, console-free convention of `UsePotion` / `RollGold` / `RollHealthPoints`.

**Clone at capture, clone again on restore.**

- The retry loop holds one pristine checkpoint clone taken at combat entry. On
  each restore it re-enters the fight with a *fresh clone of that checkpoint*, so
  a second (or third, …) failed attempt still restores from an untouched copy — no
  attempt can alias or corrupt the checkpoint.

**Dragon reset — a plain int reassignment. No new Dragon seam.**

- The single `Dragon` instance is created once at game start and is only ever
  damaged inside combat, so at combat entry it is at its full rolled HP. The
  Checkpoint records that integer at capture time; restoring reassigns the
  dragon's `HealthPoints` back to it. The dragon's rolled `Strength`, `Agility`,
  and identity are never touched, so the retry is the same Smolderfang healed to
  full. **No new field or method is added to `Dragon`.**

**Retry is prompted, unlimited, and lives in the dragon-encounter flow.**

- On defeat, the existing `"defeat"` message prints once, then a new retry prompt
  asks whether to try again. The retry loop wraps the combat call: capture the
  checkpoint once before the loop; run the fight; on defeat, print defeat and
  prompt; on "yes," restore (fresh player clone + dragon HP) and loop back into
  the fight; on "no," fall through to the existing end-of-game handling. There is
  no attempt limit and no lives counter. A final "no" does not re-print the defeat
  message. A win — first attempt or retry — is handled exactly as today.

**Retry prompt validation is a public predicate.**

- A new `Game.IsValidRetryChoice(string?)` mirrors the existing
  `IsValidMenuChoice` / `IsValidPathChoice` / `IsValidCombatChoice` predicates: it
  accepts the yes/no forms (`y`/`yes`, `n`/`no`, case- and whitespace-insensitive)
  and rejects empty, whitespace, and unrelated input. It is the tested seam for
  the prompt; the console loop that calls it reuses the codebase's established
  "re-prompt on invalid input" pattern.

**Retreat never triggers a retry.**

- A retreat at the pre-combat encounter prompt and a mid-fight retreat
  (`Combat.PlayerRetreated`) are not defeat and are handled exactly as today —
  they bypass the retry prompt entirely. Only a fight that ends with the player at
  zero HealthPoints reaches the retry prompt.

**In-memory only, session-scoped.**

- The checkpoint clone and the captured dragon HP live in a small `Checkpoint`
  module (`Checkpoint.cs`) — constructed at combat entry via
  `new Checkpoint(player, dragon)` and held as a local for the duration of the
  retry loop, with `Restore(dragon)` healing the same dragon back to full and
  returning a fresh player clone. It holds no `Dragon` reference (the dragon's HP
  is stored as a plain int), so no new `Dragon` seam is introduced. Nothing is
  written to disk and nothing persists across separate playthroughs, consistent
  with ADR-0003 and the potion spec's out-of-scope note.

**Localization.**

- The retry prompt (`retry_prompt`) and its invalid-input message (`retry_invalid`)
  are added to **all four** languages in `language_data.json`, upholding
  ADR-0001/0002.

## Consequences

### Positive

- A bad run of the dragon's dice no longer erases the whole run; losing becomes a
  fight the player can learn and take another swing at.
- Snapshot/restore logic stays pure and unit-testable (`Player.Clone()`), and
  console I/O stays in the dragon-encounter loop.
- No new `Dragon` seam and no save infrastructure — the feature is a small,
  in-memory addition to the existing encounter flow.

### Negative

- The deep-copy of the `Weapon` is the single most likely implementation bug: the
  Merchant mutates `Weapon.MaxDamage` in place, so a shallow reference copy would
  alias the snapshot. The Weapon-aliasing regression test guards this directly.
- The dragon-encounter method now owns a retry loop and holds two locals (the
  checkpoint clone and the captured dragon HP) for the fight's duration, where it
  previously ran combat once and returned.

### Verification performed

New tests plus additions to existing suites — all green:

- **Player:** a clone carries every field by value; the clone's `Weapon` is a
  distinct instance with equal `Type` / `MaxDamage` / `AsciiArt`; the
  Weapon-aliasing regression — mutating the original's `Weapon.MaxDamage` (as the
  enchant does) leaves the clone unchanged, and vice versa; a null-Weapon player
  clones without error.
- **Game:** `IsValidRetryChoice` accepts `y`/`yes`/`n`/`no` (short, long, cased,
  padded) and rejects empty, whitespace, and unrelated input.
- **Localization:** `retry_prompt` and `retry_invalid` resolve (no `[key]`) in all
  four languages.

## Alternatives Considered

**Re-roll a new dragon each retry.** Face a freshly-rolled Smolderfang of varying
difficulty on every attempt. Rejected — a retry should be *the same fair fight*
the player just lost, not a new gamble on the dragon's rolled stats; re-rolling
turns "learn this fight" into "hope for an easier dragon."

**Resume the damaged dragon.** Re-enter facing the dragon at whatever HP it had
when the player fell. Rejected — the player's HP, Potions, and gear are restored
to full, so a partially-damaged dragon would make the retry strictly easier than
the original fight and quickly trivialize it. The dragon heals back to its rolled
HealthPoints so the retry is identical.

**Resume exactly where you died.** Continue the fight from the losing position
(current HP, spent Potions). Rejected — that is "resume a losing position," not a
fresh attempt; a retry that starts one swing from death is no safety valve. The
Checkpoint is the pre-fight state, restored whole.

**Automatic (unprompted) retry.** Silently restart the fight on defeat. Rejected —
it removes the player's clean way out; a player who is done should be able to stop.
The retry is always prompted, and "no" ends the game as today.

**Capped / lives-limited retry.** Allow only N retries, then game over. Rejected —
a lives counter adds state and a "no retries left" failure mode for no design
gain; the goal is "progress isn't lost to a bad fight," which unlimited,
player-controlled retries serve directly.

**Retry that re-shops or resumes the run.** Drop the player back at the path
choice to revisit the Merchant. Rejected — that is "resume the run," a larger
scope; the dragon fight is the only loss point, so the Checkpoint restores
straight into the fight, not into the path choice. Recorded here and in the spec's
Out of Scope.
