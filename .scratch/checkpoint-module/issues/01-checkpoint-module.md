# 01 — The Checkpoint module

**What to build:** A deep module that owns capture-and-restore of the pre-fight
state, so the retry snapshot is a named, testable thing instead of loose locals.
Small interface (`new Checkpoint` + `Restore`) over the whole behaviour;
`Player.Clone()` is composed, not duplicated.

**Blocked by:** None — the module can be built and fully tested before anything
uses it.

**Status:** ready-for-agent

- [ ] `Checkpoint.cs` exists at the repo root (alongside `Combat.cs` /
      `Merchant.cs`).
- [ ] `new Checkpoint(Player player, Dragon dragon)` stores `player.Clone()` as a
      private snapshot and records `dragon.HealthPoints` as a private `int`. It
      holds no `Dragon` reference.
- [ ] `Player Restore(Dragon dragon)` reassigns `dragon.HealthPoints` to the
      captured value and returns `snapshot.Clone()` — a **fresh clone on every
      call**.
- [ ] `Checkpoint` composes `Player.Clone()`; the deep-copy logic is not
      duplicated inside `Checkpoint`. `Player.Clone()` stays public.
- [ ] The module is pure of console I/O, matching the convention of `Combat`'s
      testable pieces.
- [ ] `CYOATests/CheckpointTests.cs` (new file, one class) covers, via the
      object-initializer seam and `new Dragon(new Die())`:
  - [ ] **Dragon HP reset** — damage the dragon after capture, `Restore(dragon)`,
        assert `dragon.HealthPoints` is back to the captured value.
  - [ ] **Restored player fidelity** — the returned player carries the captured
        fields.
  - [ ] **Repeated restore stays pristine** — mutate a restored player, `Restore`
        again, assert the second player is untouched.
  - [ ] **Snapshot isolation** — after capture, mutate the original player and its
        `Weapon.MaxDamage`; a later `Restore` returns the pre-mutation state.
- [ ] The full suite passes.
