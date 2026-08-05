# 03 — Use a Potion in combat

**What to build:** During the dragon fight the player can drink a Potion instead
of attacking. The combat prompt gains a "use potion" option next to attack and
retreat. Drinking heals (clamped to MaxHealth) and consumes a Potion, but the
dragon still takes its swing that round — healing replaces the attack, so it is a
real trade-off. Picking the option with none left, or while already at full
health, is guarded: a clear message, no turn spent, no Potion wasted.

**Blocked by:** 01 — Health cap + Potion inventory (heal method, `MaxHealth`,
`PotionCount`); 02 — Merchant sells Potions (so the player can actually have one
to use). Depends on the heal method from 01 being in place.

**Status:** done

- [x] The combat prompt accepts `p` / `potion` alongside `a` / `attack` and `r` / `retreat`
- [x] With no Potions, `p` prints a "no potions" message and re-prompts — no heal, no dragon turn
- [x] At full health, `p` prints an "already full" message and re-prompts — the Potion is not consumed, no dragon turn
- [x] Otherwise, `p` consumes one Potion, heals (clamped to MaxHealth), prints the heal result, and then the dragon attacks — the heal replaces the player's attack that round
- [x] `Game.IsValidCombatChoice` (and any equivalent guard) accepts the new option
- [x] The combat "use potion" option text and heal / guard narration exist in all four languages
- [x] Tests at the combat seam cover: drinking heals and the dragon still takes its turn; the zero-Potion and full-health guards do not advance the dragon's turn (deterministic via dragon Strength 20 / player Agility 0 where a landed hit is asserted)
