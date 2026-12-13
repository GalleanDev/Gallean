# UI Contract: Ukrainian Localization

This contract describes observable player-facing behavior. It does not define a
new public API.

## Language Selection

- The language settings offer Ukrainian as a selectable language and identify
  it with the existing Ukrainian name and icon.
- Selecting Ukrainian makes Ukrainian interface text active.
- The selected interface language remains selected after restarting the game.
- Switching to another supported language restores that language's existing
  behavior.

## Localized Content

- With Ukrainian selected, covered interface, campaign, scenario, event, and
  outcome text is presented in Ukrainian.
- The wording retains the meaning of the source and uses established Ukrainian
  terminology consistently.
- Proper names and documented invariant terms may remain unchanged.
- Missing optional content follows the current fallback behavior.

## Text Integrity

- Required source keys and game-data identifiers remain stable.
- Every required client catalog key has one non-empty Ukrainian value; keys
  that differ only by case remain distinct.
- Dynamic substitutions resolve to visible values.
- Required control markers, paragraph breaks, and formatting remain valid.
- Ukrainian characters display without corruption or clipping.
