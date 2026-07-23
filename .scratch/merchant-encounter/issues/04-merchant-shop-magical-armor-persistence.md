# 04 — Merchant shop: the magical armor + persistence

**What to build:** The Merchant also sells Magical Armor, and he sticks around.
Buying armor gives the player protection that pays off in the dragon fight, and
travelling south again re-opens the shop offering only what the player hasn't
bought yet — until both items are gone, when the Merchant says he has nothing
left. A lucky Gold roll can leave the player with both items in a single visit.

**Blocked by:** 02 — Armor changes combat (armor must matter in the fight);
03 — Merchant shop (the shop and its loop exist).

**Status:** done

- [x] Buying armor deducts 60 Gold and sets `Player.Armor = 3` (named constant), so the dragon deals reduced damage afterward
- [x] Each item is buy-once; re-buying an owned item returns `AlreadyOwned` and leaves Gold and stats unchanged
- [x] A player who can afford both (≈100 Gold) can buy both in one visit
- [x] The Merchant persists across repeat south trips, re-offering only unsold items (sold/unsold state lives on the `Player`, so a fresh Merchant re-derives it)
- [x] The "nothing for you" sold-out line appears only once both items are bought — a player who simply can't afford anything still sees the wares and prices
- [x] `MerchantTests` covers the armor purchase mutation, buy-once for both items, and `UnsoldItems` excluding a purchased item while keeping a declined one
- [x] `MessagesTests` verifies every new merchant/economy key resolves (no `[key]` fallback) in all four languages
