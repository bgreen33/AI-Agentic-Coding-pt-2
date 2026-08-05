# 02 — Merchant sells Potions (buy-many)

**What to build:** The Merchant stocks a Potion the player can buy with Gold —
and unlike the Armor and Magical Weapon, the Potion is buy-many: it never sells
out, and each purchase adds one to the player's supply. This gives leftover Gold
a real sink and stocks the player for the dragon fight.

**Blocked by:** 01 — Health cap + Potion inventory (needs `PotionCount`).

**Status:** done

- [x] `Merchant.Item` gains a `Potion` member and `PotionPrice = 15` (named constant)
- [x] `IsSold(Potion)` always returns false, so `UnsoldItems` always includes `Potion` and it is always listed on the menu — even after buying several
- [x] `TryPurchase(Potion)` checks `CanAfford`, then deducts 15 Gold and increments `PotionCount`, returning `Success` with no ownership flip; an unaffordable pick returns `CannotAfford` and mutates nothing
- [x] The special-casing is confined to a single, clearly-commented "consumable, not buy-once" branch in `IsSold` / `TryPurchase`; the shop loop, afford logic, and menu plumbing are reused, not duplicated
- [x] The shop menu shows a Potion line with its price and confirms the new Gold balance (and count) on purchase
- [x] Potion strings (menu line + price, purchase confirmation) exist in all four languages
- [x] `MerchantTests` covers: `CanAfford(Potion)` at 14/15/16; `TryPurchase(Potion)` deducts 15 and increments count; a second purchase succeeds again (count 2, never `AlreadyOwned`); `IsSold(Potion)` always false and `UnsoldItems` always contains `Potion`; unaffordable Potion is a no-op
