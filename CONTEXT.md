# Choose Your Own Adventure Game

A text-based console RPG. The player creates a character, travels a branching
path, and either meets a merchant (south) or fights a dragon (north). This
glossary fixes the vocabulary the game's code and docs should use for its
domain concepts.

## Language

**Merchant**:
The non-player character the player meets by traveling south. Runs a shop where
unsold items can be bought once each with Gold.
_Avoid_: Shopkeeper, vendor, trader, store.

**Gold**:
The player's currency, rolled once at character creation. The only thing spent
at the Merchant.
_Avoid_: Money, coins, currency, cash.

**Armor**:
A flat protection value on the player. When a landed attack deals damage, Armor
is subtracted from it (never below 1 damage). Distinct from the dodge/defense
roll, which avoids a hit entirely.
_Avoid_: Defense, protection stat, mitigation, shield. (Note: "defense roll"
already refers to the existing Agility-based dodge — do not overload it.)

**Magical Weapon**:
The player's existing occupation weapon after the Merchant enchants it — its
`MaxDamage` is raised and its type is re-flavored as magical. Not a separate
weapon or an extra weapon slot.
_Avoid_: Enchanted weapon (as a distinct item), upgrade, new weapon.

**Buy-once**:
The rule that each shop item (Armor, Magical Weapon) can be purchased at most
once per game. Sold items are excluded from later Merchant visits.
_Avoid_: One-time, single-use, non-repeatable.

**Potion**:
A consumable the player buys from the Merchant with Gold, buy-many (it never
sells out and each purchase adds one to `PotionCount`). Drinking one in the
dragon fight restores a fixed `PotionHealAmount`, clamped to MaxHealth, and
replaces that round's attack. The project's first consumable — distinct from the
buy-once upgrades.
_Avoid_: Elixir, remedy, tonic, healing item.

**MaxHealth**:
The player's starting-HealthPoints ceiling, locked once at character creation to
the rolled HealthPoints. Healing never carries HealthPoints above it. Distinct
from the current HealthPoints value, which falls in combat and rises when a
Potion is drunk.
_Avoid_: Max HP, health cap, total health, overheal ceiling.

**Checkpoint**:
The saved pre-fight state of the fully-shopped player, captured once the moment
the dragon fight begins (a deep-copied `Player.Clone()`, alongside the dragon's
starting HealthPoints as a plain int). When the dragon fells the player, they may
_retry_ from it — restored to exactly how they entered the fight, re-facing the
same Smolderfang healed to full. In-memory only; it does not survive the run. The
player-facing verb is to _retry_.
_Avoid_: Save, save-state, savepoint, respawn.
