# 01 — Checkpoint paper trail (ADR-0004 + CONTEXT vocabulary)

**What to build:** The documentation groundwork that fixes the Checkpoint design
and vocabulary before any code or player-facing string uses it. Add an ADR
recording the accepted design and the alternatives it rejects, and add the
canonical **Checkpoint** term to the domain glossary so strings and code stay
consistent.

**Blocked by:** None — can start immediately.

**Status:** ready-for-agent

- [ ] `docs/adr/0004-checkpoint-retry.md` exists, following the format and tone of
      `docs/adr/0003-healing-potion.md`.
- [ ] The ADR records the accepted design: on defeat in the dragon fight, prompt
      to retry; on yes, restore the player to the fully-shopped pre-combat state
      (a deep-copied clone) and re-face the same Smolderfang healed to its rolled
      HealthPoints; unlimited retries; in-memory only.
- [ ] The ADR records the rejected alternatives with rationale: re-rolling a new
      dragon each retry, resuming the damaged dragon, resuming exactly where the
      player died, automatic (unprompted) retry, and a capped/lives-limited retry.
- [ ] The ADR notes the deep-copy-the-Weapon requirement (Merchant mutates
      `Weapon.MaxDamage` in place, so a shared reference would alias the snapshot).
- [ ] `CONTEXT.md` gains a **Checkpoint** entry: the saved pre-fight state, with
      "retry" as the plain-English verb, and an _Avoid_ list (save, save-state,
      savepoint, respawn).
