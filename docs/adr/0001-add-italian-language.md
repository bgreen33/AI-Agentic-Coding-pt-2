# ADR 0001: Add Italian as a Fourth Supported Language

- **Status:** Accepted
- **Date:** 2026-07-19
- **Deciders:** Brailey Green

## Context

The game shipped with three languages — English, Spanish, and French — served
from `language_data.json` through the `Messages` class. We wanted to add Italian.

The existing localization design made this a data change rather than a code
change. `Messages` resolves text in three stages:

1. **Input normalization** — `raceMap` / `occupationMap` accept language-native
   input (`elfo`, `guerrero`) and map it to canonical English values (`Elf`,
   `Fighter`).
2. **Canonical logic** — game rules compare against those canonical values.
   `Player.RollStrength` checks `Race == "Halfling"`; `AssignWeaponByOccupation`
   switches on `"fighter"`, `"magician"`, and so on.
3. **Display translation** — `displayRaceMap` / `displayOccupationMap` /
   `displayWeaponMap` convert canonical values back into the player's language
   for output.

Because rules operate only on canonical English, a new language cannot reach the
game logic. That confines the blast radius of this change to data plus two
one-line code edits.

One constraint was not obvious from the code: `Messages` validates the requested
language against a `SupportedLanguages` allowlist and throws on anything else.
A language added to the JSON alone would be rejected at construction time.

## Decision

Add Italian as a fourth language.

**Changes made:**

| File | Change |
|---|---|
| `language_data.json` | New `"Italian"` section: all 69 dictionary keys plus the five lookup maps |
| `Messages.cs` | `"Italian"` added to `SupportedLanguages` |
| `Game.cs` | Menu option `4. Italiano`; `switch` maps `"4"` to `"Italian"` |

**Supporting choices:**

- **Input terms are Italian, canonical values are not.** `umano`, `elfo`,
  `nano`, `mezzuomo` and `guerriero`, `mago`, `ladro`, `arciere` all normalize
  to the same canonical English values used by the other three languages. No
  game logic was touched.

- **Unaccented ASCII.** Italian text omits diacritics (`agilita`, not
  `agilità`; `Qual e`, not `Qual è`). This follows the established convention —
  Spanish uses `dano` for `daño`, French uses `Apres` for `Après` — which
  appears to be deliberate protection against console encoding problems on
  Windows terminals. Consistency with the existing file was judged more
  valuable than orthographic correctness.

- **"Mezzuomo" for Halfling.** The standard Italian tabletop RPG translation.

## Consequences

### Positive

- Adding a fifth language is now a well-documented, three-file operation.
- The `SupportedLanguages` allowlist means an unsupported language fails at
  startup with a clear message rather than a `KeyNotFoundException` deep in
  `ReadDictionary`.
- Verified working: 0 build warnings, all 94 existing tests pass, and full
  playthroughs in Italian exercised character creation, stats display, combat,
  the victory ending, and the defeat ending.

### Negative

- **Italian has no automated test coverage.** `MessagesTests.cs` asserts that
  known strings load for English, Spanish, and French; there is no Italian
  equivalent. The suite proves Italian did not *break* anything, not that
  Italian is correct. Its correctness currently rests on a one-time manual
  parity check and manual playthroughs. This is the main follow-up.
- Language support is now defined in three places that must stay in sync — the
  JSON, `SupportedLanguages`, and the `Game.cs` menu. Adding a language while
  forgetting one of the three fails at runtime rather than compile time.
- The unaccented-ASCII convention means Italian text is not orthographically
  correct. Revisit if the project ever confirms UTF-8 console output.

### Verification performed

A parity script compared the Italian section against English and confirmed:
69/69 dictionary keys with no additions or omissions; identical `{0}`/`{1}`/`{2}`
placeholder sets per key; `raceMap` and `occupationMap` producing the same
canonical value set; display maps keyed on those canonical values; and no
non-ASCII characters.

## Alternatives Considered

**Do nothing.** Three languages already satisfied the assignment. Rejected
because the marginal cost was low and adding a language exercises the
localization design, which was the point of the exercise.

**Hard-code Italian strings in the C# rather than the JSON.** Rejected — it
would have bypassed `Messages` entirely and contradicted the existing design.

**Use accented Italian text.** Rejected for consistency with the Spanish and
French sections, as described above. This is reversible if console encoding is
verified.

**Drop the `SupportedLanguages` allowlist and read available languages from the
JSON keys.** This would collapse three sync points to two and is arguably the
better long-term design. Deferred — it widens the scope of what was meant to be
an additive change, and the allowlist provides an explicit, greppable statement
of what the game supports. Worth revisiting if a fifth language is added.
