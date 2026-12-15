# Research: Ukrainian Localization

**Date**: 2026-12-13

## Existing Localization Support

**Decision**: Complete the existing Ukrainian locale instead of introducing a
new localization system.

**Evidence**:

- `Language.Ukrainian` is already part of the shared language enumeration.
- The settings view already has a Ukrainian display name and language icon.
- The UI catalog is loaded for the selected interface language.
- `Gallean.Client.Tests/TextCatalogLoaderTests.cs` includes Ukrainian catalog,
  key-completeness, and placeholder checks.

**Rationale**: Selection, display, and text loading already follow the project's
normal language path. Reusing these paths avoids a second source of truth and
protects existing behavior.

**Alternatives considered**: Adding a separate Ukrainian-specific loader or
duplicating the language selector was rejected because the current language
infrastructure already supports Ukrainian.

## Game-Data Coverage

**Decision**: Audit all player-facing Ukrainian game-data values against their
source records, including global text, scenario summaries, and scenario events.
Translate missing or incomplete values in context.

**Evidence**:

- Ukrainian game data is organized under the existing `RiseOfTheElves` locale
  tree, separated into global and scenario content.
- The 2026-12-13 content search found Russian-specific letters in
  `Globals/Tglobal.json` and all 100 scenario event files in the ranges
  `S106SC0000`–`S142SC0000` and `S200SC0000`–`S262SC0000`. Sampled rows contain
  Russian descriptions and dialogue. This is an audit signal for each file,
  not proof that every row is untranslated: proper names and intentionally
  invariant terms must be reviewed in context.
- The same search found no Russian-specific letters in the UI catalog,
  `Globals/Tleader.json`, `Scens/Sinfo.json`, or event files
  `S095SC0000`–`S105SC0000`. That scan alone is not a translation-quality
  sign-off for those files.
- The scenario summary includes defeat messages as well as titles, descriptions,
  objectives, and briefings.

**Rationale**: Checking only the visible scenario summary can miss event
dialogue and outcome text encountered during play. A source-to-locale audit
covers the full user-facing scope without translating identifiers or unused
technical values. The remaining-file inventory is recorded in
`specs/001-ukrainian-localization/spec.md`.

**Alternatives considered**: Restricting the work to scenario summaries was
rejected because the feature specification includes in-game dialogue and
outcome messages. Blind replacement of every Russian-looking word was rejected
because it can corrupt proper names and established terminology.

## Data and Formatting Compatibility
<|channel>thought
<channel|>## Data and Formatting Compatibility

**Decision**: Preserve source keys, identifiers, field sets, optional values,
substitutions, and control/formatting markers exactly where they are required.

**Evidence**:

- The client catalog completeness test compares keys using ordinal string
  equality.
- Existing client tests verify representative translations and positional
  placeholders.
- Game-data scenario tests load and validate the shipped scenario records.

**Rationale**: Some source keys differ only by letter case, and scenario text
  can contain markers or fragments consumed by the game. Translation must not
  merge keys, alter record identity, or break text rendering.

**Alternatives considered**: Case-insensitive key normalization and broad
  schema changes were rejected because they can change existing lookup and
  game-data behavior.

**Invariant List (Do Not Translate/Modify)**:
- **Proper Names**: All character names, faction names (e.g., "Террани", "Айс-Мар", "Бетрезен", "Мортис").
- **Game Terminology**: "Різновид", "Запаморочення", "Сценарій", "Брифінг", "Вітання", "Поразка", "Перемога".
- **Technical Markers**: `\n`, `\t`, `[PLAYER_1]`, `[PLAYER_2]`, `[QTY_CITIES]`, `[MAP_SIZE]`.
- **Identifiers**: All `TXT_ID`, `ID_OBJECT`, `ID_STRING` keys.
- **Source Keys**: Exact matching for `ua.json` keys (case-sensitive).

**Rationale**: Preserving these ensures the game logic, UI layout, and script execution remain intact while providing localized text.

## Validation Approach

**Decision**: Reuse the existing test suites and add only focused checks for
localization gaps not already covered. Supplement automated checks with a
player-facing review of representative screens and scenarios.

**Evidence**:

- CI runs `dotnet test` on Windows, Linux, and macOS using the SDK selected by
  `global.json`.
- Client tests cover UI catalog key completeness and placeholders.
- Scenario-data tests already exercise loading of Rise of the Elves data.

**Rationale**: Existing tests protect current catalog and data-loading contracts.
Targeted additions should focus on measurable gaps, such as untranslated
player-facing entries or mismatched markers, rather than duplicating existing
coverage.

**Alternatives considered**: Replacing the project test flow with a separate
localization tool was rejected; no new dependency is needed for this work.

## Resolved Unknowns

- The client platform, language-selection flow, catalog loader, and supported
  test projects are established in the repository.
- No new runtime technology, persistence format, or external service is
  required.
- Missing translations use the application's existing fallback behavior; this
  feature does not redefine fallback policy.
