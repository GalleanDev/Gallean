# Feature Specification: Українська локалізація

**Feature Branch**: `feat/ukrainian-localization`

**Created**: 2026-12-12

**Status**: Draft

**Input**: User description: "Українська локалізація"

## Global Context

- The user always wants to see the agent's analysis process in the agent window
  while work is in progress: state what is being checked, why, and what the
  result means before moving on.
- Files are read, checked, and edited directly in the workspace; do not use
  ad-hoc batch scripts for inspection or editing.
- Do not launch the game unless the user explicitly asks for it.
- Every file listed under "Translation Audit Snapshot" must be reviewed and any
  remaining Russian text translated, while proper names, identifiers, and
  required markers stay unchanged.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Select Ukrainian (Priority: P1)

Гравець може вибрати українську мову в налаштуваннях гри та розпізнати її серед
інших доступних мов.

**Why this priority**: Вибір мови є необхідною умовою для доступу до локалізованої гри.

**Independent Test**: Відкрити налаштування мови, вибрати українську та перевірити,
що меню відображається українською.

**Acceptance Scenarios**:

1. **Given** гравець відкрив список доступних мов, **When** він вибирає українську,
   **Then** гра переходить на український текст.
2. **Given** українська мова вже вибрана, **When** гравець перезапускає гру,
   **Then** гра зберігає вибір і знову показує український текст.
3. **Given** гравець змінив українську на іншу доступну мову, **When** він
   переглядає ті самі екрани, **Then** інша мова й ігрова поведінка не змінені.

---

### User Story 2 - Play in Ukrainian (Priority: P1)

Гравець може проходити доступні кампанії та сценарії, читаючи українською назви,
описи, цілі, діалоги й повідомлення про перемогу або поразку.

**Why this priority**: Локалізація ігрового контенту дає змогу грати й розуміти
сюжет без переходу на іншу мову.

**Independent Test**: Вибрати українську, відкрити кампанію, переглянути брифінг
сценарію, ігрову подію та завершальне повідомлення.

**Acceptance Scenarios**:

1. **Given** українська вибрана, **When** гравець переглядає кампанію та сценарій,
   **Then** доступні назви, описи, цілі й брифінги подано українською.
2. **Given** українська вибрана, **When** під час гри з’являється діалог або
   повідомлення про результат, **Then** його текст відображається українською
   і зберігає початковий зміст.
3. **Given** однакові поняття згадуються в інтерфейсі та сценарії, **When**
   гравець читає ці тексти, **Then** терміни вживаються послідовно.

---

### User Story 3 - Read correctly formatted text (Priority: P2)

Гравець бачить повний і зрозумілий український текст у повідомленнях із
підстановками, розривами рядків і спеціальними позначками форматування.

**Why this priority**: Пошкоджені підстановки чи форматування можуть приховати
частину повідомлення або змінити його значення.

**Independent Test**: Переглянути сценарні повідомлення, що містять змінні
значення, кілька абзаців або форматування, та перевірити їхнє відображення.

**Acceptance Scenarios**:

1. **Given** локалізоване повідомлення містить підстановку, **When** гра показує
   фактичне значення, **Then** воно відображається в правильному місці без
   незаповнених позначок.
2. **Given** локалізований текст містить кілька абзаців або форматування,
   **When** гра його відображає, **Then** порядок і читабельність тексту збережені.
3. **Given** текст містить українські літери, пунктуацію або довгий опис,
   **When** гра його відображає, **Then** символи не спотворені, а текст не обрізаний.

### Edge Cases

- Назви та ключі, що відрізняються лише регістром літер, залишаються окремими
  значеннями й не підміняють один одного.
- Власні назви, ігрові терміни та символи, які мають залишитися незмінними,
  не вважаються пропущеним перекладом.
- Довгі описи й повідомлення з кількома абзацами не обрізаються та залишаються
  читабельними.
- Відсутність українського тексту для нового або необов’язкового вмісту не
  призводить до помилки чи пошкодження гри; поведінка резервного відображення
  відповідає поточній поведінці гри.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Гравець MUST мати змогу вибрати українську серед доступних у грі мов.
- **FR-002**: Гра MUST зберігати вибрану мову між перезапусками, доки гравець її
  не змінить.
- **FR-003**: Коли вибрана українська, усі охоплені локалізацією елементи
  інтерфейсу та системні повідомлення MUST відображатися українською.
- **FR-004**: Назви й описи кампаній і сценаріїв, цілі, брифінги, ігрові діалоги
  та повідомлення про результат MUST мати український текст.
- **FR-005**: Кожен охоплений користувацький текст MUST мати повний український
  відповідник; винятки — власні назви, затверджені незмінні терміни та службові
  позначки, потрібні для відображення.
- **FR-006**: Український переклад MUST зберігати зміст оригіналу та послідовно
  вживати термінологію в інтерфейсі й ігровому контенті.
- **FR-007**: Підстановки значень і позначки форматування MUST відображатися
  коректно, без пропущених значень або видимих незаповнених маркерів.
- **FR-008**: Додавання перекладу MUST NOT змінювати ігрові правила, цілі
  сценаріїв або поведінку інших доступних мов.
- **FR-009**: Українські символи, пунктуація та розриви рядків MUST відображатися
  без спотворення або обрізання тексту.

### Key Entities

- **Мова гри**: доступний гравцеві варіант мови та збережений вибір.
- **Локалізований текст**: назва, опис, повідомлення чи діалог, пов’язаний із
  відповідним текстом оригіналу.
- **Ігровий сценарій**: доступний гравцеві контент із цілями, брифінгами,
  подіями та повідомленнями про результат.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Гравець може вибрати українську й бачити український інтерфейс
  після трьох послідовних перезапусків гри.
- **SC-002**: Перевірка повноти підтверджує, що 100% охоплених користувацьких
  текстів мають український відповідник або зафіксований виняток.
- **SC-003**: У перевірених сценаріях від налаштування мови до брифінгу,
  діалогу та результату гри немає пропущених українських текстів чи випадкових
  російських фрагментів.
- **SC-004**: Усі підстановки й позначки форматування в перевірених повідомленнях
  відображаються без помилок або незаповнених значень.
- **SC-005**: Після вибору іншої підтримуваної мови її тексти й поведінка
  залишаються незмінними.

## Assumptions

- Специфікація описує завершення вже розпочатої української локалізації, а не
  створення нового механізму перемикання мов.
- Охоплено видимий гравцеві текст доступних кампаній і сценаріїв, зокрема
  Rise of the Elves, а також ігровий інтерфейс.
- Власні назви, ідентифікатори й позначки, необхідні для підстановок або
  форматування, залишаються незмінними та не рахуються як неперекладений текст.
- Якщо для майбутнього або необов’язкового вмісту перекладу немає, гра зберігає
  наявну поведінку резервного відображення.

## Translation Audit Snapshot

**Checked**: 2026-12-13

The audit searched Ukrainian locale files for Russian-specific letters
(`ы`, `ё`, `э`, `ъ`) and checked representative matches against their text.
The search identifies files needing translation review; it does not imply that
every row in a listed file is untranslated.

### Confirmed files needing translation review

- `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Globals/Tglobal.json`
  — Russian text was confirmed in player-facing description rows.
- `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S106SC0000/Tscen.json`
  through
  `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S142SC0000/Tscen.json`
  — all 37 scenario event-text files in this ID range contain Russian-specific
  letters.
- `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S200SC0000/Tscen.json`
  through
  `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/S262SC0000/Tscen.json`
  — all 63 scenario event-text files in this ID range contain Russian-specific
  letters.

Review every player-facing text row in these 101 files, translate remaining
Russian text, and retain proper names, identifiers, and required markers.

### No Russian-specific letters detected

The same search found no Russian-specific letters in:

- `src/Gallean.Client/Translations/ua.json`
- `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Globals/Tleader.json`
- `src/Gallean.Entities.GameData/RiseOfTheElves/Languages/ua/Scens/Sinfo.json`
- The 11 event-text files from `S095SC0000/Tscen.json` through
  `S105SC0000/Tscen.json`

This is not a full translation-quality sign-off; these files still require the
final coverage and meaning checks defined above.
