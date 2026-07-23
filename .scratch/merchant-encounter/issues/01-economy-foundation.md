# 01 — Economy foundation: Gold/Armor state + stat display

**What to build:** The player begins the adventure with spendable Gold and a
visible protection stat. During character creation the player rolls for starting
Gold with the same "type roll" beat as the other stats, and both Gold and Armor
show up on the character sheet and in the combat header — so before any
merchant or dragon exists, the groundwork the rest of the feature reads from is
in place and demoable.

**Blocked by:** None — can start immediately.

**Status:** done

- [x] `Player` has `Gold`, `Armor` (default 0), and a `WeaponUpgraded` flag
- [x] Gold is rolled once at character creation as `d20 × 5` (range 5–100), prompted with the "type roll" beat
- [x] The Gold roll is exposed as a pure method that only sets `Gold`, so its range is testable without the console
- [x] Gold and Armor appear on the character sheet and in the combat header
- [x] New stat labels (`stats_gold`, `stats_armor`) and the gold-roll prompt (`roll_gold`) exist in all four languages
- [x] `PlayerTests` asserts the roll lands in [5, 100], is a multiple of 5, and mirrors onto `Gold`
