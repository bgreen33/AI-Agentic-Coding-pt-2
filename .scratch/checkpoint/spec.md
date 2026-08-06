# Spec: Checkpoint (Retry the Dragon Fight)

Status: ready-for-agent

## Problem Statement

As a player, I build a character — I roll my stats, travel south to the Merchant,
and spend my Gold on Armor, a Magical Weapon, and Potions — and then travel north
to fight the dragon. The dragon fight is the only place I can lose, and it turns
on the dragon's rolls as much as mine. When I lose, the game prints a single
"defeat" line and ends. Everything I built — my rolled character and every
purchase I made — is thrown away, and I have no way to try the fight again without
starting a brand-new game from scratch. A single bad run of the dragon's dice
erases the whole run, which makes losing feel punishing rather than like a fight I
can learn and take another swing at.

## Solution

Add a **Checkpoint**: a snapshot of my fully-equipped character taken the moment
the dragon fight begins. When the dragon fells me, instead of the game just
ending, it tells me I was defeated and asks whether I want to try again. If I say
yes, I am restored to exactly how I entered the fight — full HealthPoints, every
Potion, all my Gold and gear — and I re-face the same dragon, Smolderfang, healed
back to full so the fight is fair and identical. I can keep trying as many times
as I like until I win or choose to stop. If I say no, the game ends the way it
does today. My progress — the character I built — is never lost to a bad fight.

## User Stories

1. As a player who is felled by the dragon, I want to be told I was defeated and
   then asked whether to try again, so that losing is not automatically the end of
   my run.
2. As a defeated player, I want answering "yes" to drop me straight back into the
   dragon fight, so that I can take another swing without ceremony.
3. As a defeated player, I want answering "no" to end the game exactly as it does
   today, so that I always have a clean way out.
4. As a player who retries, I want my HealthPoints restored to what they were when
   the fight began, so that a fresh attempt is a real fresh start and not a
   continuation of a losing position.
5. As a player who retries, I want every Potion I was carrying when the fight
   began to be back in my supply, so that Potions I drank in the failed attempt
   are not permanently gone.
6. As a player who retries, I want my Gold, Armor, Magical Weapon, and all my
   rolled stats to be exactly as they were at the start of the fight, so that the
   character I built is fully preserved.
7. As a player who retries, I want to re-face the same dragon — Smolderfang, with
   the same rolled Strength, Agility, and maximum HealthPoints — healed back to
   full, so that the retry is the same fair fight and not a different or partly
   damaged opponent.
8. As a player, I want to retry as many times as I want, so that I can keep
   learning the fight until I win.
9. As a player who wins on a retry, I want the victory to be treated exactly like
   a first-attempt victory, so that there is no penalty for having needed more
   than one try.
10. As a player who bought and enchanted my weapon before a later attempt, I want
    my earlier checkpoint to be unaffected by later changes to my weapon, so that
    restoring always gives me the weapon exactly as it was when the fight began.
11. As a player who retreats from the dragon — either at the pre-fight prompt or
    mid-fight — I want no retry prompt, so that retreating stays a deliberate exit
    and is never confused with being defeated.
12. As a player who types something other than yes or no at the retry prompt, I
    want to be asked again rather than have a stray keypress end my game or force a
    retry, so that a typo never costs me the choice.
13. As a non-English player (Spanish, French, Italian), I want the retry prompt and
    its invalid-input message in my language, so that the feature does not break
    the game's full localization.
14. As a player, I do not want my checkpoint to survive beyond the current game, so
    that the feature stays a within-run safety valve and does not introduce save
    files or cross-playthrough persistence.

## Implementation Decisions

- **Scope is "retry the fight," not "resume the run."** The Checkpoint restores
  the player to the pre-combat, fully-shopped state and re-enters the dragon fight
  directly. It does not return the player to the path choice to re-shop, and it
  does not resume a partially-completed fight. Rejected alternatives (resume at
  the path choice, resume exactly where you died) are recorded in ADR-0004.

- **Capture point: combat entry.** The Checkpoint is taken once, at the moment the
  player commits to the fight (choosing attack at the dragon-encounter prompt,
  immediately before combat begins). This is the fully-shopped, undamaged state.
  It is captured once before the retry loop, never re-captured between attempts, so
  every retry restores the same pristine starting state.

- **`Player.Clone()` produces a deep copy.** A new pure, console-free method on
  `Player` returns a new `Player` carrying every field by value — `Name`, `Race`,
  `Occupation`, `Strength`, `Agility`, `HealthPoints`, `MaxHealth`, `Gold`,
  `Armor`, `WeaponUpgraded`, `PotionCount` — and a **new `Weapon` instance** that
  copies `Type`, `MaxDamage`, and `AsciiArt`. The deep copy of the Weapon is
  mandatory: the Merchant enchant mutates `Weapon.MaxDamage` in place on the shared
  instance, so a shared reference in the snapshot would be retroactively altered by
  a later enchant. `Clone()` is the one place this deep-copy logic lives.

- **Clone at capture and clone again on restore.** The retry loop holds one
  pristine checkpoint clone taken at combat entry. On each restore it re-enters the
  fight with a *fresh clone of that checkpoint*, so a second (or third, …) failed
  attempt still restores from an untouched copy — no attempt can alias or corrupt
  the checkpoint.

- **The Dragon's starting HealthPoints is captured as a plain int, alongside the
  player clone.** The single `Dragon` instance is created once at game start and is
  only ever damaged inside combat, so at combat entry it is at its full rolled HP.
  The Checkpoint records that integer at capture time; restoring reassigns the
  dragon's `HealthPoints` back to it. The dragon's rolled `Strength`, `Agility`,
  and identity are never touched, so the retry is the same Smolderfang healed to
  full. **No new field or method is added to `Dragon`.**

- **Retry is prompted, unlimited, and lives in the dragon-encounter flow.** On
  defeat, the existing `"defeat"` message prints once, then a new retry prompt asks
  the player to try again. The retry loop wraps the combat call: capture the
  checkpoint once before the loop; run the fight; on defeat, print defeat and
  prompt; on "yes," restore (fresh player clone + dragon HP) and loop back into the
  fight; on "no," fall through to the existing end-of-game handling. There is no
  attempt limit and no lives counter. A final "no" does not re-print the defeat
  message.

- **Retry prompt validation is a public predicate.** A new
  `Game.IsValidRetryChoice(string?)` mirrors the existing
  `IsValidMenuChoice` / `IsValidPathChoice` / `IsValidCombatChoice` predicates and
  accepts the localized yes/no forms (e.g. `y`/`yes` and `n`/`no`). It is the
  tested seam for prompt input; the console loop that calls it reuses the
  codebase's established "re-prompt on invalid input" pattern.

- **Retreat never triggers a retry.** A retreat at the pre-combat encounter prompt
  and a mid-fight retreat (`Combat.PlayerRetreated`) are not defeat and are handled
  exactly as today — they bypass the retry prompt entirely. Only a fight that ends
  with the player at zero HealthPoints reaches the retry prompt.

- **In-memory only, session-scoped.** The checkpoint clone and the captured dragon
  HP are locals within the dragon-encounter flow, held only for the duration of the
  retry loop. Nothing is written to disk and nothing persists across separate
  playthroughs, consistent with ADR-0003 and the potion spec's out-of-scope note.

- **Localization.** The retry prompt and its invalid-input message are added to all
  four language sections of `language_data.json`, per ADR-0001/0002. The predicate
  recognizes the localized affirmative/negative inputs so non-English players can
  answer in their language.

## Testing Decisions

Tests assert **external behavior at the highest existing seam** — the pure
object-level API — never the console loop or private helpers. This matches how the
potion feature and the rest of the codebase are tested: pure, string-or-value
returning methods and public predicates are exercised directly; the interactive
console loops are not driven in tests.

- **`Player.Clone()`** (added to `PlayerTests`, alongside the `RollGold` /
  `RollHealthPoints` / `UsePotion` tests): a clone carries every player field by
  value (assert each of `Name`, `Race`, `Occupation`, `Strength`, `Agility`,
  `HealthPoints`, `MaxHealth`, `Gold`, `Armor`, `WeaponUpgraded`, `PotionCount`);
  the clone's `Weapon` is a **distinct instance** with equal `Type` / `MaxDamage` /
  `AsciiArt`; and the **Weapon-aliasing regression** — after cloning, mutating the
  original's `Weapon.MaxDamage` (as the Merchant enchant does) leaves the clone's
  `Weapon.MaxDamage` unchanged, and vice versa. A player with a null Weapon clones
  without error. Players are constructed via the established object-initializer
  seam (`new Player { … }`), no console involved.

- **`Game.IsValidRetryChoice(string?)`** (added to `GameTests`, alongside the
  existing `IsValidMenuChoice` / `IsValidPathChoice` / `IsValidCombatChoice`
  tests): accepts the affirmative and negative forms (including short and long,
  and case/whitespace variants), and rejects empty, whitespace, and unrelated
  input.

- **Restore semantics**: covered by the `Clone()` tests (restoring re-enters with a
  fresh clone, so "restore fidelity" is exactly "clone fidelity") plus a small
  assertion that reassigning the captured integer returns the dragon's
  `HealthPoints` to its starting value. No new Dragon seam is introduced, so no new
  Dragon test surface is required beyond confirming HP can be set back.

- **Localization** (added to `MessagesTests` via the existing supported-languages
  loop): the new retry-prompt and invalid-retry keys resolve in all four languages
  with no `[key]` fallback.

## Out of Scope

- **No re-shopping on retry.** Retry re-enters the fight directly; it does not
  return the player to the path choice to visit the Merchant again.
- **No resume-mid-fight.** The checkpoint is the pre-fight state; a retry never
  resumes a partially-damaged fight or a partially-damaged dragon.
- **No attempt limit or lives system.** Retries are unlimited; there is no "no
  retries left" state.
- **No checkpoint anywhere but the dragon fight.** The dragon fight is the only
  loss point, so it is the only capture point. Paths, shopping, and character
  creation get no checkpoint.
- **No disk persistence.** The checkpoint is in-memory and does not survive the
  process; there is no save file and no cross-playthrough persistence.
- **No new dragon.** A retry re-faces the same rolled Smolderfang; it does not
  re-roll a fresh dragon of varying difficulty.
- **No deterministic-seed / reproducible-RNG seam.** Restored objects keep the
  existing self-constructed `Die`; reproducible retries are not a goal.

## Further Notes

- Introduces the domain term **Checkpoint** (the saved pre-fight state; the
  player-facing action is to *retry* from it), fixed in `CONTEXT.md`. _Avoid_:
  save, save-state, savepoint, respawn.
- Design rationale and rejected alternatives (new dragon, resume-damaged dragon,
  resume-where-you-died, automatic retry, capped retries) are recorded in
  `docs/adr/0004-checkpoint-retry.md`.
- The deep-copy of the `Weapon` in `Clone()` is the single most likely
  implementation bug: the Merchant mutates `Weapon.MaxDamage` in place, so a shallow
  reference copy would alias. The Weapon-aliasing regression test guards this
  directly.
- The retry loop reuses the existing "print defeat, then decide" surface: the
  `"defeat"` message still prints once on every loss; only the follow-on prompt and
  loop are new.
