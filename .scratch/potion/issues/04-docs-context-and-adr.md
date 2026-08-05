# 04 — Domain docs: CONTEXT glossary + ADR 0003

**What to build:** Record the vocabulary and the decision, the way the Merchant
feature did. The Potion introduces the project's first consumable and its first
health ceiling, so both the ubiquitous language and the rationale (with the
alternatives rejected during grilling) get written down.

**Blocked by:** None for drafting; finalize alongside 01–03 so the docs match
what shipped.

**Status:** done

- [x] `CONTEXT.md` gains a **Potion** entry (consumable, buy-many at the Merchant, heals `PotionHealAmount`, clamps to MaxHealth) with an avoid-list (elixir, remedy, tonic, healing item)
- [x] `CONTEXT.md` gains a **MaxHealth** entry (the starting-HealthPoints ceiling; distinct from the current HealthPoints value) with an avoid-list
- [x] `docs/adr/0003-healing-potion.md` records the decision: consumable model, `MaxHealth` cap, buy-many merchant special-case, combat-as-turn-action, fixed `PotionHealAmount`, and the verification performed
- [x] The ADR's Alternatives Considered captures each rejected option: buy-once boolean Potion, overheal (no cap), rolled heal, a "find" source, a free (no-turn) heal, and burning a Potion on misuse
- [x] The ADR notes the consequence that `Merchant.Item` now mixes buy-once and buy-many kinds, with the special-case as the single place that distinction lives
