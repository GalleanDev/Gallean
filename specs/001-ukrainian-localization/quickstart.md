# Quickstart: Ukrainian Localization Validation

## Prerequisites

- Run commands from the repository root.
- Use the .NET SDK selected by `global.json` (11.0.100).
- Game assets are required only for interactive gameplay review.

## Automated Validation

Run the focused client catalog tests:

```powershell
dotnet test src/Gallean.Client.Tests/Gallean.Client.Tests.csproj
```

Run the scenario-data tests:

```powershell
dotnet test src/Gallean.Engine.Scenarios.Tests/Gallean.Engine.Scenarios.Tests.csproj
```

Run the complete test suite before considering the feature ready:

```powershell
dotnet test
```

Expected outcomes:

- The Ukrainian client catalog loads and covers every required source key.
- Substitutions remain present and resolvable.
- Scenario data loads with its existing identifiers and structure.
- Existing tests for other supported languages continue to pass.

## Manual Player Review

When an interactive review is requested, run the Windows client with:

```powershell
dotnet run --project src/Gallean.Client.Windows
```

Then verify:

1. Select Ukrainian in language settings and confirm the interface changes.
2. Restart the game and confirm Ukrainian remains selected.
3. Open a supported campaign and review its descriptions, objectives, and
   scenario briefings.
4. Review representative scenario events and both victory and defeat messages.
5. Switch to another supported language and confirm its content and gameplay
   behavior remain unchanged.
6. Check long text, Ukrainian characters, substitutions, paragraph breaks, and
   formatting markers for clipping or corruption.

Interactive review is manual; do not launch the game automatically as part of
this validation guide.
