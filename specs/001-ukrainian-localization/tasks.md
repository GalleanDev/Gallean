# Tasks: Українська локалізація

**Input**: Design documents from `specs/001-ukrainian-localization/`

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/localization-ui.md, quickstart.md

**Tests**: Automated tests are not requested for this feature. Validation is done with the existing test projects and direct file review.

**Organization**: Tasks are grouped by user story. Every file that must be re-checked and translated from Russian is listed explicitly, one task per file.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: US1, US2, US3
- Every task names its exact file path

## Path Conventions

- Client catalog: `src/Gallean.Client/Translations/`
- Game data: `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/`
- Tests: `src/Gallean.Client.Tests/`, `src/Gallean.Engine.Scenarios.Tests/`

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Confirm the audit inventory and the scan baseline before translating.

- [ ] T001 Confirm the audit inventory and file counts in `specs/001-ukrainian-localization/spec.md` match the actual `Languages/ua` tree
- [ ] T002 [P] Re-run the Russian-residue scan (`ы`, `ё`, `э`, `ъ`) over `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/` and record the current file list

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Rules that every translation task depends on.

**⚠️ CRITICAL**: No translation task may start before this phase is complete.

- [ ] T003 Define the invariant list: proper names, race/faction names, unit names, and markers that must stay unchanged, recorded in `specs/001-ukrainian-localization/research.md`
- [ ] T004 [P] Verify key coverage and placeholder integrity of `src/Gallean.Client/Translations/ua.json` against its source catalog
- [ ] T005 [P] Verify the scenario loader expectations for `Tscen.json` field shape in `src/Gallean.Engine.Scenarios.Tests/ScenarioFileDatabaseLoaderTests.cs`

**Checkpoint**: Translation rules and invariants are fixed; translation work can begin.

---

## Phase 3: User Story 1 - Select Ukrainian (Priority: P1) 🎯 MVP

**Goal**: The player can select Ukrainian and see Ukrainian interface text.

**Independent Test**: Open language settings, select Ukrainian, confirm the interface is Ukrainian and the choice survives a restart.

- [ ] T006 [US1] Verify Ukrainian is offered and labelled in the language settings view under `src/Gallean.Client/Screens/Settings/`
- [ ] T007 [US1] Verify the Ukrainian catalog is loaded for the selected language in `src/Gallean.Client/Game/TextCatalogLoader.cs`
- [ ] T008 [US1] Verify the selected language is persisted and restored across restarts

**Checkpoint**: Language selection works end to end.

---

## Phase 4: User Story 2 - Play in Ukrainian (Priority: P1)

**Goal**: All player-facing campaign, scenario, event, and outcome text is Ukrainian.

**Independent Test**: With Ukrainian selected, open a campaign, read the briefing, trigger an event, and read the victory and defeat messages.

### Global text

- [ ] T009 [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Globals/Tglobal.json`

### Scenario event text S106–S142 (37 files)

- [ ] T010 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S106SC0000/Tscen.json`
- [ ] T011 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S107SC0000/Tscen.json`
- [ ] T012 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S108SC0000/Tscen.json`
- [ ] T013 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S109SC0000/Tscen.json`
- [ ] T014 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S110SC0000/Tscen.json`
- [ ] T015 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S111SC0000/Tscen.json`
- [ ] T016 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S112SC0000/Tscen.json`
- [ ] T017 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S113SC0000/Tscen.json`
- [ ] T018 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S114SC0000/Tscen.json`
- [ ] T019 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S115SC0000/Tscen.json`
- [ ] T020 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S116SC0000/Tscen.json`
- [ ] T021 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S117SC0000/Tscen.json`
- [ ] T022 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S118SC0000/Tscen.json`
- [ ] T023 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S119SC0000/Tscen.json`
- [ ] T024 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S120SC0000/Tscen.json`
- [ ] T025 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S121SC0000/Tscen.json`
- [ ] T026 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S122SC0000/Tscen.json`
- [ ] T027 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S123SC0000/Tscen.json`
- [ ] T028 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S124SC0000/Tscen.json`
- [ ] T029 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S125SC0000/Tscen.json`
- [ ] T030 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S126SC0000/Tscen.json`
- [ ] T031 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S127SC0000/Tscen.json`
- [ ] T032 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S128SC0000/Tscen.json`
- [ ] T033 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S129SC0000/Tscen.json`
- [ ] T034 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S130SC0000/Tscen.json`
- [ ] T035 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S131SC0000/Tscen.json`
- [ ] T036 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S132SC0000/Tscen.json`
- [ ] T037 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S133SC0000/Tscen.json`
- [ ] T038 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S134SC0000/Tscen.json`
- [ ] T039 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S135SC0000/Tscen.json`
- [ ] T040 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S136SC0000/Tscen.json`
- [ ] T041 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S137SC0000/Tscen.json`
- [ ] T042 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S138SC0000/Tscen.json`
- [ ] T043 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S139SC0000/Tscen.json`
- [ ] T044 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S140SC0000/Tscen.json`
- [ ] T045 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S141SC0000/Tscen.json`
- [ ] T046 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S142SC0000/Tscen.json`

### Scenario event text S200–S262 (63 files)

- [ ] T047 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S200SC0000/Tscen.json`
- [ ] T048 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S201SC0000/Tscen.json`
- [ ] T049 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S202SC0000/Tscen.json`
- [ ] T050 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S203SC0000/Tscen.json`
- [ ] T051 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S204SC0000/Tscen.json`
- [ ] T052 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S205SC0000/Tscen.json`
- [ ] T053 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S206SC0000/Tscen.json`
- [ ] T054 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S207SC0000/Tscen.json`
- [ ] T055 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S208SC0000/Tscen.json`
- [ ] T056 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S209SC0000/Tscen.json`
- [ ] T057 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S210SC0000/Tscen.json`
- [ ] T058 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S211SC0000/Tscen.json`
- [ ] T059 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S212SC0000/Tscen.json`
- [ ] T060 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S213SC0000/Tscen.json`
- [ ] T061 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S214SC0000/Tscen.json`
- [ ] T062 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S215SC0000/Tscen.json`
- [ ] T063 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S216SC0000/Tscen.json`
- [ ] T064 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S217SC0000/Tscen.json`
- [ ] T065 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S218SC0000/Tscen.json`
- [ ] T066 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S219SC0000/Tscen.json`
- [ ] T067 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S220SC0000/Tscen.json`
- [ ] T068 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S221SC0000/Tscen.json`
- [ ] T069 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S222SC0000/Tscen.json`
- [ ] T070 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S223SC0000/Tscen.json`
- [ ] T071 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S224SC0000/Tscen.json`
- [ ] T072 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S225SC0000/Tscen.json`
- [ ] T073 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S226SC0000/Tscen.json`
- [ ] T074 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S227SC0000/Tscen.json`
- [ ] T075 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S228SC0000/Tscen.json`
- [ ] T076 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S229SC0000/Tscen.json`
- [ ] T077 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S230SC0000/Tscen.json`
- [ ] T078 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S231SC0000/Tscen.json`
- [ ] T079 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S232SC0000/Tscen.json`
- [ ] T080 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S233SC0000/Tscen.json`
- [ ] T081 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S234SC0000/Tscen.json`
- [ ] T082 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S235SC0000/Tscen.json`
- [ ] T083 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S236SC0000/Tscen.json`
- [ ] T084 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S237SC0000/Tscen.json`
- [ ] T085 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S238SC0000/Tscen.json`
- [ ] T086 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S239SC0000/Tscen.json`
- [ ] T087 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S240SC0000/Tscen.json`
- [ ] T088 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S241SC0000/Tscen.json`
- [ ] T089 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S242SC0000/Tscen.json`
- [ ] T090 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S243SC0000/Tscen.json`
- [ ] T091 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S244SC0000/Tscen.json`
- [ ] T092 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S245SC0000/Tscen.json`
- [ ] T093 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S246SC0000/Tscen.json`
- [ ] T094 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S247SC0000/Tscen.json`
- [ ] T095 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S248SC0000/Tscen.json`
- [ ] T096 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S249SC0000/Tscen.json`
- [ ] T097 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S250SC0000/Tscen.json`
- [ ] T098 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S251SC0000/Tscen.json`
- [ ] T099 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S252SC0000/Tscen.json`
- [ ] T100 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S253SC0000/Tscen.json`
- [ ] T101 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S254SC0000/Tscen.json`
- [ ] T102 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S255SC0000/Tscen.json`
- [ ] T103 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S256SC0000/Tscen.json`
- [ ] T104 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S257SC0000/Tscen.json`
- [ ] T105 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S258SC0000/Tscen.json`
- [ ] T106 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S259SC0000/Tscen.json`
- [ ] T107 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S260SC0000/Tscen.json`
- [ ] T108 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S261SC0000/Tscen.json`
- [ ] T109 [P] [US2] Translate remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S262SC0000/Tscen.json`

### Scenario summaries and leader text

- [ ] T110 [US2] Re-check and translate any remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/Sinfo.json`
- [ ] T111 [US2] Re-check and translate any remaining Russian text in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Globals/Tleader.json`

### Scenario event text S095–S105 (11 files, re-check only)

- [ ] T112 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S095SC0000/Tscen.json`
- [ ] T113 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S096SC0000/Tscen.json`
- [ ] T114 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S097SC0000/Tscen.json`
- [ ] T115 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S098SC0000/Tscen.json`
- [ ] T116 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S099SC0000/Tscen.json`
- [ ] T117 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S100SC0000/Tscen.json`
- [ ] T118 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S101SC0000/Tscen.json`
- [ ] T119 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S102SC0000/Tscen.json`
- [ ] T120 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S103SC0000/Tscen.json`
- [ ] T121 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S104SC0000/Tscen.json`
- [ ] T122 [P] [US2] Re-check for Russian residue in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S105SC0000/Tscen.json`

**Checkpoint**: All player-facing game text is Ukrainian.

---

## Phase 5: User Story 3 - Read correctly formatted text (Priority: P2)

**Goal**: Substitutions, paragraph breaks, and formatting markers survive translation.

**Independent Test**: Review translated messages that contain variables, multiple paragraphs, or markers and confirm they render correctly.

- [ ] T123 [US3] Verify substitutions and formatting markers in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Globals/Tglobal.json`
- [ ] T124 [P] [US3] Verify substitutions and formatting markers in the translated `Tscen.json` files under `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/`
- [ ] T125 [P] [US3] Verify substitutions and formatting markers in `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/Sinfo.json`
- [ ] T126 [US3] Verify Ukrainian characters, punctuation, and long text render without corruption or clipping

**Checkpoint**: Formatting and substitutions are intact.

---

## Phase 6: Polish & Cross-Cutting Concerns

- [ ] T127 [P] Re-run the Russian-residue scan over `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/` and confirm zero remaining matches
- [ ] T128 [P] Run `dotnet test src/Gallean.Client.Tests/Gallean.Client.Tests.csproj`
- [ ] T129 [P] Run `dotnet test src/Gallean.Engine.Scenarios.Tests/Gallean.Engine.Scenarios.Tests.csproj`
- [ ] T130 Run `dotnet test` for the full suite
- [ ] T131 Update `specs/001-ukrainian-localization/spec.md` audit snapshot with the final verified file list
- [ ] T132 Update `README.md` language list if the localization scope changed

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies
- **Foundational (Phase 2)**: Depends on Setup; blocks all translation tasks
- **User Story 1 (Phase 3)**: Depends on Foundational
- **User Story 2 (Phase 4)**: Depends on Foundational; independent of US1
- **User Story 3 (Phase 5)**: Depends on US2 translations existing
- **Polish (Phase 6)**: Depends on all translation phases

### Within User Story 2

- T009 (global text) is independent
- T010–T046 (S106–S142) are independent of each other
- T047–T109 (S200–S262) are independent of each other
- T110–T111 (summaries, leaders) are independent
- T112–T122 (re-check only) are independent

### Parallel Opportunities

- All `[P]` tasks in Phase 4 touch different files and can run in parallel
- T127–T129 can run in parallel in Phase 6

---

## Implementation Strategy

### MVP First

1. Complete Phase 1 and Phase 2
2. Complete Phase 3 (US1) to confirm language selection works
3. Complete T009 and the S106–S142 batch (T010–T046)
4. Validate, then continue with S200–S262

### Incremental Delivery

1. Setup + Foundational → rules fixed
2. US1 → language selection verified
3. US2 in batches (global, S106–S142, S200–S262, summaries) → each batch validated
4. US3 → formatting verified
5. Polish → full scan and test suite

---

## Notes

- `[P]` tasks touch different files and have no dependencies
- Every task names its exact file path
- Do not translate proper names, identifiers, or required markers
- Do not launch the game unless the user explicitly asks
- Read and edit files directly; do not use ad-hoc batch scripts
