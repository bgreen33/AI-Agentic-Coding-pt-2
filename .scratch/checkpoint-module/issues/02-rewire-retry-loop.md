# 02 — Rewire the retry loop onto Checkpoint

**What to build:** Replace the two loose locals and the inline restore in
`Game.RunDragonFightWithRetry` with the `Checkpoint` module. No behaviour change —
the retry outcomes, retreat/defeat handling, prompt, and localization are
identical; only the snapshot's home moves.

**Blocked by:** 01 (the `Checkpoint` module must exist).

**Status:** ready-for-agent

- [ ] `RunDragonFightWithRetry` constructs one `Checkpoint checkpoint = new
      Checkpoint(player, dragon)` at combat entry, before the retry loop, and
      never re-captures.
- [ ] The `int dragonStartingHealth` local is removed; the standalone
      `Player checkpoint = player.Clone()` local is removed (subsumed by the
      module).
- [ ] The first attempt still fights the live `player` object.
- [ ] On defeat-and-retry, the two inline lines
      (`currentPlayer = checkpoint.Clone();` and
      `dragon.HealthPoints = dragonStartingHealth;`) become a single
      `currentPlayer = checkpoint.Restore(dragon);`.
- [ ] Retreat (pre-combat and mid-fight) and the "defeat prints once, then prompt"
      flow are unchanged; `Combat.StartCombat` still returns `bool` +
      `PlayerRetreated` (no `CombatOutcome` change here).
- [ ] The full suite passes with no test changes required beyond ticket 01.
