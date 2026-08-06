# Spec: Checkpoint module (deepen the retry snapshot)

Status: ready-for-agent

## Problem Statement

The **Checkpoint** is a named domain concept (`CONTEXT.md`) — the saved pre-fight
state, a deep-copied player plus the dragon's full HealthPoints — but it has no
module. It lives as two locals inside `Game.RunDragonFightWithRetry`
(`Player checkpoint`, `int dragonStartingHealth`) and a restore rule spelled out
inline in the console loop:

```csharp
currentPlayer = checkpoint.Clone();
dragon.HealthPoints = dragonStartingHealth;
```

Because the restore is loose console-loop code, it never crosses a test seam.
`Player.Clone()` is unit-tested in isolation, but the actual restore — *clone
again, and reset the dragon's HealthPoints together* — is verified only by reading.
The one invariant the feature most depends on ("each retry restores from an
untouched copy, and the same dragon heals to full") has no home and no test.

## Solution

Give the Checkpoint a **deep module**: a small interface (`new Checkpoint` +
`Restore`) over the whole capture-and-restore behaviour, tested through that
interface without the console.

- `new Checkpoint(player, dragon)` captures the fully-shopped state once, at
  combat entry.
- `Player Restore(Dragon dragon)` heals the same dragon back to its captured
  HealthPoints and returns a fresh player clone — the complete restore in one
  call, callable repeatedly with each call yielding a pristine player.

`Game.RunDragonFightWithRetry` holds one `Checkpoint` and calls `Restore` on each
retry; the two locals and the inline restore lines collapse into it. The retry
loop's control flow, the retreat/defeat handling, and localization are unchanged —
this is an internal deepening of the same ADR-0004 feature, not a behaviour change.

## Design Decisions

(Each decision below was resolved in a grilling session; recorded here so it is
not re-litigated.)

- **`Restore(dragon)` owns the dragon reset.** `Restore` takes the live `Dragon`,
  reassigns its `HealthPoints` to the captured value, and returns the fresh player
  clone — the whole restore invariant sits behind one call. Rejected: returning a
  result struct for the caller to apply the dragon HP (leaks the reset back to the
  caller), and holding a live `Dragon` reference in the Checkpoint (aliases a
  mutable session object for the fight's duration).

- **`Checkpoint` stores the captured dragon HealthPoints as a plain `int`, not a
  `Dragon`.** The constructor records `dragon.HealthPoints`; `Restore` re-applies
  it to whatever `Dragon` is passed in. No `Dragon` field, no new `Dragon` seam
  (consistent with ADR-0004).

- **Clone at capture, clone again on restore.** The constructor stores
  `player.Clone()` (decoupled from the live player); `Restore` returns
  `_snapshot.Clone()` — a fresh clone every call, so repeated retries each start
  pristine and no attempt can corrupt the checkpoint. (Carried unchanged from
  ADR-0004.)

- **First attempt fights the live player; only retries call `Restore`.** The
  checkpoint is captured at combat entry, then attempt 1 runs on the real `player`
  object. On defeat-and-retry, `Restore(dragon)` supplies the next attempt's
  player. Rejected: routing every attempt (including the first) through `Restore`
  — uniform, but the live player object is never fought and the first restore
  resets the dragon HP to a value it already holds.

- **`new Checkpoint(player, dragon)`, not a static factory.** The constructor
  does the deep clone and records the HP. Matches the codebase convention — `Combat`,
  `Merchant`, `Dragon` are all `new X(...)`; there are no static factories. Rejected:
  `Checkpoint.Capture(...)` (reads intent-first but breaks the house pattern).

- **`Player.Clone()` stays a public, unit-tested primitive; `Checkpoint`
  composes it.** Two seams: `Clone` is the deep-copy primitive tested at the
  `Player` level (its own internal seam), and `Checkpoint` is the capture/restore
  module tested at its own level. Rejected: absorbing `Clone` into `Checkpoint`
  (loses an independently reusable, already-tested primitive).

- **`Checkpoint` is a session-scoped local, held for the retry loop only.** It is
  constructed in `RunDragonFightWithRetry` and lives no longer than the fight.
  In-memory only; nothing persists to disk (consistent with ADR-0004).

## Testing Decisions

Tests assert external behaviour at the module interface — `new Checkpoint` +
`Restore` — never the console loop, matching how the rest of the codebase is
tested.

- **`CheckpointTests`** (new file `CYOATests/CheckpointTests.cs`, one class per
  module like `CombatTests` / `MerchantTests`), players built via the
  object-initializer seam (`new Player { … }`), a `Dragon` built via `new
  Dragon(new Die())`:
  - **Dragon HP reset**: damage the dragon after capture, call `Restore(dragon)`,
    assert `dragon.HealthPoints` is back to the captured value.
  - **Restored player fidelity**: the player returned by `Restore` carries the
    captured fields (delegates to `Clone`, so this is a light re-assertion).
  - **Repeated restore stays pristine**: mutate a restored player's HealthPoints /
    PotionCount, call `Restore` again, assert the second player is untouched by the
    first — the "clone again on restore" invariant.
  - **Snapshot isolation (aliasing regression at the Checkpoint level)**: after
    capture, mutate the original player and its `Weapon.MaxDamage` (as the Merchant
    enchant does); a subsequent `Restore` returns the pre-mutation state.

- **`PlayerTests` unchanged.** The existing `Clone()` tests stay — `Clone` is
  still public and still the deep-copy seam.

## Out of Scope

- **No behaviour change.** The retry loop's outcomes, retreat/defeat handling, the
  retry prompt, and localization are untouched. This is an internal deepening only.
- **No `CombatOutcome` change.** `Combat.StartCombat` still returns `bool` +
  `PlayerRetreated`; collapsing that into one outcome is a separate candidate
  (architecture review candidate 2), not part of this spec.
- **No new `Dragon` seam.** The dragon reset stays a plain `HealthPoints`
  reassignment inside `Restore`.
- **No persistence.** In-memory, session-scoped, as ADR-0004 already decided.

## Further Notes

- The domain term **Checkpoint** already exists in `CONTEXT.md`; this spec gives it
  a module without changing the glossary entry.
- ADR-0004's "In-memory only, session-scoped" bullet currently describes the
  checkpoint as "locals within the dragon-encounter flow." It is amended in place
  to describe the `Checkpoint` module (ticket 03) — same decision, refined
  structure, not a reversal, so no new ADR.
