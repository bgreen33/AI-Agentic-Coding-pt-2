# 03 — Merchant shop: the magical weapon

**What to build:** Travelling south leads the player to a Merchant who runs a
shop. The player can spend Gold to buy a Magical Weapon, which enchants their
existing occupation weapon so it hits harder and shows as "magical" in their
stats and in combat. This ticket stands up the whole shop — the greeting, the
priced menu, the leave option, invalid-input re-prompting, the "can't afford"
rejection, and buy-once — proven end-to-end through the weapon purchase.

**Blocked by:** 01 — Economy foundation (Gold to spend, `WeaponUpgraded` flag,
magical-name display).

**Status:** done

- [x] A `Merchant` module parallel to `Combat`: a thin `RunShop` console loop plus pure `CanAfford` / `TryPurchase` / `UnsoldItems`; `TryPurchase` returns `Success` / `CannotAfford` / `AlreadyOwned` / `NoWeapon`
- [x] Prices and effects are named constants (Weapon 40 Gold, damage bonus +5)
- [x] The south path prints an arrival narrative (rewritten from the old "nothing happens" text) then opens the shop, and returns to the path menu on leave
- [x] Buying the weapon deducts 40 Gold, raises the weapon's maximum damage by 5, sets `WeaponUpgraded`, and confirms the new balance
- [x] The weapon's canonical type is unchanged (translation still resolves); "magical" is added at display time via a localized prefix, shown on the sheet, in the combat header, and in attack narration
- [x] While any item is unsold the shop lists every unsold item with price plus Leave; unaffordable picks are rejected in place; invalid input re-prompts; an owned item is excluded
- [x] Buying with no weapon in hand returns `NoWeapon` and does not charge
- [x] Merchant strings (greeting, balance, menu header, item lines, leave, purchase-success, cannot-afford, already-owned, no-weapon, sold-out, farewell, `weapon_magical_prefix`) exist in all four languages
- [x] `MerchantTests` covers afford boundaries, the weapon purchase mutation, buy-once no-op, cannot-afford no-op, and the no-weapon guard
