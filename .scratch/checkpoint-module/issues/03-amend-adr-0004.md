# 03 — Amend ADR-0004 to record the Checkpoint module

**What to build:** Update ADR-0004 so its description of the checkpoint's home
matches the code. Same decision, refined structure — not a reversal, so no new
ADR and no `CONTEXT.md` change (the glossary already names the concept).

**Blocked by:** None — can be written alongside 01/02; should land in the same
change set.

**Status:** ready-for-agent

- [ ] The **"In-memory only, session-scoped"** decision in
      `docs/adr/0004-checkpoint-retry.md` is amended: the checkpoint clone and the
      captured dragon HealthPoints now live in a small `Checkpoint` module
      (`Checkpoint.cs`), constructed at combat entry and held for the retry loop —
      still in-memory, still session-scoped, still no new `Dragon` seam. It no
      longer describes them as bare "locals within the dragon-encounter flow."
- [ ] The amendment does not re-open or contradict any other ADR-0004 decision
      (capture point, deep-copy, unlimited prompted retry, retreat handling all
      stand).
- [ ] `CONTEXT.md` is unchanged.
