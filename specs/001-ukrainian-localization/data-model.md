# Data Model: Ukrainian Localization

This feature adds localized values to existing records. It does not introduce a
new persisted schema or change gameplay entities.

## Language Choice

- **Represents**: The interface language selected by the player.
- **Attributes**: Stable language identity, player-visible language name, and
  display icon.
- **Relationship**: Selects the client text catalog and corresponding
  localized game content.
- **Validation**: Ukrainian remains an available choice; saving and restoring
  the preference must not alter other settings.
- **State transition**: Existing/default choice → Ukrainian selected → choice
  restored after restart; selecting another language restores that language's
  existing text behavior.

## Client Text Entry

- **Represents**: A player-facing interface string and its Ukrainian value.
- **Attributes**: Exact source text key, translated value, and any positional
  substitutions used by the message.
- **Relationship**: Each source key maps to one Ukrainian value in the client
  catalog.
- **Validation**: Keys are compared ordinally; all required keys have a
  non-empty translation; each source substitution has a matching localized
  substitution.

## Game-Data Text Entry

- **Represents**: A localized field belonging to an existing campaign, global
  record, scenario, objective, event, or result message.
- **Attributes**: Existing record identifier, field name, optionality, localized
  text, and any in-text control or formatting markers.
- **Relationship**: The localized entry corresponds to the same source record
  and field; identifiers connect related campaign and scenario content.
- **Validation**: Preserve source identifiers and field shape. Keep optional
  values optional, retain required markers, and do not treat proper names or
  approved invariant terms as omissions.

## Persistence and Migration

No schema migration is required. The existing settings persistence and
localization resource structure remain in use.
