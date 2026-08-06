# 02 — `Player.Clone()` deep copy

**What to build:** A pure, console-free way to snapshot a Player by value, so the
Checkpoint can hold a pristine copy of the fully-shopped character. The snapshot
must survive later in-place mutation of the shared Weapon (the Merchant enchant
raises `Weapon.MaxDamage` on the shared instance), so the clone carries its own
Weapon.

**Blocked by:** None — can start immediately.

**Status:** ready-for-agent

- [ ] `Player.Clone()` returns a new `Player` carrying every field by value:
      `Name`, `Race`, `Occupation`, `Strength`, `Agility`, `HealthPoints`,
      `MaxHealth`, `Gold`, `Armor`, `WeaponUpgraded`, `PotionCount`.
- [ ] The clone's `Weapon` is a **new instance** copying `Type`, `MaxDamage`, and
      `AsciiArt`; a Player with a null Weapon clones without error.
- [ ] `Clone()` is pure and console-free, matching the convention of `UsePotion` /
      `RollGold` / `RollHealthPoints`.
- [ ] `PlayerTests` covers: field-by-field fidelity; the clone's Weapon is a
      distinct instance with equal fields; and the **Weapon-aliasing regression** —
      after cloning, mutating the original's `Weapon.MaxDamage` (as the enchant
      does) leaves the clone's `Weapon.MaxDamage` unchanged, and vice versa.
- [ ] Tests build players via the object-initializer seam (`new Player { … }`),
      no console involved, and the full suite passes.
