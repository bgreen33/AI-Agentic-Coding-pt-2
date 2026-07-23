# 02 — Armor changes combat

**What to build:** A player who has protection takes less damage from the
dragon. When a dragon hit lands, the player's Armor reduces the damage that
gets through, but a hit always costs at least 1 health — armor is protection,
not invulnerability. This is a new defensive axis, separate from the existing
Agility dodge roll (which avoids a hit entirely).

**Blocked by:** 01 — Economy foundation (needs `Player.Armor`).

**Status:** done

- [x] A landed dragon hit deals `max(1, damage − Armor)` to the player
- [x] The existing "health never drops below zero" clamp still holds
- [x] The damage message reports the reduced amount actually taken
- [x] With no armor (Armor 0) combat behaves exactly as before — regression guard
- [x] `DragonTests` covers the armor rule deterministically by forcing hits (dragon Strength 20 always hits, player Agility 0 never dodges): overwhelming armor costs exactly 1; Armor 3 keeps loss in [1, 9]; Armor 0 keeps loss in [1, 12]
