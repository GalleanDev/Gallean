# Implementation Plan: Ukrainian Localization

**Branch**: `feat/ukrainian-localization` | **Date**: 2026-12-13 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-ukrainian-localization/spec.md`

## Summary

Complete the Ukrainian localization of player-facing interface and game content.
Reuse the existing language selection, text catalog, and localized game-data
structure. Audit source and Ukrainian entries, translate missing or incomplete
text, and validate key, identifier, placeholder, and formatting preservation.
Do not change gameplay behavior or add a new localization system.

## Technical Context

**Language/Version**: C# / .NET 11 (`global.json` pins SDK 11.0.100)

**Primary Dependencies**: Existing Avalonia client, client text catalog, and
Rise of the Elves game-data projects; no new dependencies planned

**Storage**: Embedded client text catalogs and shipped game-data files;
the existing game settings retain the selected interface language

**Testing**: `dotnet test`; focused client text-catalog and scenario-data tests;
manual language and content review

**Target Platform**: Windows, Linux, and macOS desktop clients

**Project Type**: Desktop game

**Performance Goals**: No perceptible change to startup, language switching, or
in-game text display; reuse current loading and lookup paths

**Constraints**: Preserve exact source keys and game-data identifiers, field
shape, substitutions, and formatting markers. Keep other languages and gameplay
rules unchanged. Avoid case-insensitive key handling.

**Scale/Scope**: The client interface catalog and player-facing content in the
supported Rise of the Elves data, including global text and scenario summaries
and events. Of 114 Ukrainian game-data JSON files, the audit flagged 101 for
review: `Globals/Tglobal.json` and 100 scenario event files. Exact paths are
recorded in the feature specification.

## Constitution Check

The generated constitution is still the unratified Spec Kit template, so it
defines no project-specific gates. The following project and feature constraints
are used for this plan:

- **PASS** — Extend existing Ukrainian language support rather than introducing
  another language-selection or text-loading mechanism.
- **PASS** — Keep the work limited to localization content and focused
  localization validation; no gameplay or other-language behavior changes.
- **PASS** — Preserve ordinal text-key matching, stable game-data identifiers,
  optional fields, substitutions, and formatting markers.
- **PASS** — Use the repository's existing .NET test projects and CI test flow;
  no new runtime dependency is planned.

## Project Structure

### Documentation (this feature)

```text
specs/001-ukrainian-localization/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── localization-ui.md
├── checklists/
│   └── requirements.md
└── tasks.md
```

### Source Code (repository root)

```text
src/
├── Gallean.Client/
│   ├── Translations/
│   │   └── ua.json
│   ├── Game/
│   │   └── TextCatalogLoader.cs
│   └── Screens/Settings/
│       ├── LanguageFormatter.cs
│       └── LanguageIconResolver.cs
├── Gallean.Client.Tests/
│   └── TextCatalogLoaderTests.cs
├── Gallean.Entities.GameData/
│   └── RiseOfTheElves/Languages/ua/
│       ├── Globals/
│       └── Scens/
└── Gallean.Engine.Scenarios.Tests/
    └── ScenarioFileDatabaseLoaderTests.cs
```

**Structure Decision**: Keep localized values in the existing client catalog
and game-data locale tree. Add only focused tests in the existing test projects
if the audit identifies a validation gap. Keep planning and validation documents
under this feature directory; phase-two tasks are generated separately.

## Post-Design Constitution Check

The design introduces no new runtime dependency, persistence format, or
localization mechanism. It retains existing language selection and content
loading, with tests and review focused on translation completeness and
compatibility. No project-specific constitutional rule is violated.

- **PASS** — No gameplay, unrelated locale, or public data-contract changes are
  planned.
- **PASS** — Existing catalog and scenario-data conventions remain in use.
- **PASS** — Validation extends existing tests only where a concrete coverage
  gap is found.
