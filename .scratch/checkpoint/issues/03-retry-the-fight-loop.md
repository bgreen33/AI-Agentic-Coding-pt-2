# 03 — Retry-the-fight loop

**What to build:** The end-to-end player experience. When the dragon fells the
player, the existing `"defeat"` message prints and then the game asks whether to
try again. Answering yes restores the player to exactly how they entered the
fight (a fresh clone of the checkpoint) and heals the same Smolderfang back to the
HealthPoints it had at combat entry, then drops straight back into the fight.
Answering no ends the game exactly as today. Retreating — at the pre-combat prompt
or mid-fight — never triggers the retry prompt. The player can retry as many times
as they like.

**Blocked by:** 01 (Checkpoint vocabulary fixed), 02 (`Player.Clone()`).

**Status:** ready-for-agent

- [ ] At combat entry, the fully-shopped player is captured as a `Clone()` and the
      dragon's current (full, rolled) `HealthPoints` is captured as an int — once,
      before the retry loop, never re-captured between attempts.
- [ ] On defeat, the `"defeat"` message prints once, then a localized retry prompt
      is shown; a final "no" does not re-print the defeat message.
- [ ] "Yes" restores from a **fresh clone** of the checkpoint (so repeated retries
      each start pristine) and reassigns the dragon's `HealthPoints` to the captured
      value, then re-enters combat directly — no re-narration, no re-shopping.
- [ ] "No" falls through to the existing end-of-game handling.
- [ ] Retreat at the pre-combat encounter prompt and mid-fight retreat
      (`Combat.PlayerRetreated`) bypass the retry prompt entirely; only a
      zero-HealthPoints defeat reaches it.
- [ ] Retries are unlimited — no lives counter, no "no retries left" state.
- [ ] `Game.IsValidRetryChoice(string?)` exists, mirrors the other `IsValid*`
      predicates, accepts the localized yes/no forms, and rejects empty /
      whitespace / unrelated input; `GameTests` covers it.
- [ ] The retry prompt and its invalid-input message are added to all four language
      sections of `language_data.json`; `MessagesTests` confirms both keys resolve
      in every language with no `[key]` fallback.
- [ ] No new field or method is added to `Dragon`; the dragon HP reset is a plain
      reassignment of the captured int. The full suite passes.
