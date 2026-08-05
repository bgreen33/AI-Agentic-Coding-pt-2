# 01 — Health cap + Potion inventory state + display

**What to build:** The groundwork the rest of the feature reads from — before any
Potion can be bought or drunk. The player gains a `MaxHealth` ceiling equal to
the health they roll at creation, a `PotionCount` starting at 0, and a pure heal
operation that restores a fixed amount clamped to MaxHealth. Health now displays
as `current / max` and the Potion count is visible, on both the character sheet
and the combat header — so the state is demoable before the Merchant or combat
wiring exists.

**Blocked by:** None — can start immediately.

**Status:** done

- [x] `Player` has `MaxHealth` and `PotionCount` (default 0)
- [x] `MaxHealth` is set to the rolled `HealthPoints` once at character creation, so `MaxHealth == starting HealthPoints`
- [x] A pure, string-returning heal method (mirroring `Attack`) heals `PotionHealAmount = 10` clamped to MaxHealth, decrements `PotionCount`, and is a no-op (no heal, no decrement) at full health or with zero Potions
- [x] Health shows as `HealthPoints / MaxHealth`, and `PotionCount` shows, on both the character sheet and the combat header
- [x] New stat labels (`stats_potions`, health-as-`x / y` handling) and the heal / "no potions" / "already full" narration keys exist in all four languages
- [x] `PlayerTests` covers: `MaxHealth == starting HealthPoints`; heal from below max restores exactly 10 and decrements count; a heal past max clamps to MaxHealth; full-health heal is a no-op leaving HP and count unchanged; zero-Potion heal is a no-op
