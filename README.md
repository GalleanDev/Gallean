<p align="center">
  <a href="https://gallean.org"><img src="https://gallean.org/logo.webp" alt="Gallean" width="160" /></a>
</p>

<p align="center">
  A cross-platform open source Disciples 2 remake.<br />
  <a href="https://gallean.org">Website</a> ·
  <a href="https://gallean.org/blog/remaking-disciples-2-gallean">Remaking Disciples 2</a> ·
  <a href="https://gallean.org/roadmap">Roadmap</a> ·
  <a href="https://github.com/GalleanDev/Gallean/releases/latest">Download</a>
</p>

Gallean is a full remake of Disciples II: Rise of the Elves and Gallean's Return, with every campaign and scenario, the original rules, hotseat multiplayer, and visuals rebuilt for 4K with dynamic lighting. Campaign dialogues are fully voiced, and the Dzieje Nevendaar and MNS mods are supported. It is localized into eight languages, which you can switch in the middle of a game.

<p align="center">
  <a href="https://gallean.org/media/brand/gallean-path-plan.webp"><img src="https://gallean.org/media/brand/gallean-path-plan-1920px.webp" alt="Overworld" width="49%" /></a>
  <a href="https://gallean.org/media/brand/gallean-battle-fog.webp"><img src="https://gallean.org/media/brand/gallean-battle-fog-1920px.webp" alt="Battle" width="49%" /></a>
  <br />
  <a href="https://gallean.org/media/brand/gallean-city.webp"><img src="https://gallean.org/media/brand/gallean-city-1920px.webp" alt="City" width="49%" /></a>
  <a href="https://gallean.org/media/brand/gallean-buildings.webp"><img src="https://gallean.org/media/brand/gallean-buildings-1920px.webp" alt="Buildings" width="49%" /></a>
</p>

## Localization

Gallean is fully localized into eight languages, which you can switch in the middle of a game. The game starts in your system language.

| | Language | Status |
| --- | --- | --- |
| 🇬🇧 | English | ✅ Supported |
| 🇨🇿 | Czech | ✅ Supported |
| 🇫🇷 | French | ✅ Supported |
| 🇩🇪 | German | ✅ Supported |
| 🇮🇹 | Italian | ✅ Supported |
| 🇵🇱 | Polish | ✅ Supported |
| 🇷🇺 | Russian | ✅ Supported |
| 🇪🇸 | Spanish | ✅ Supported |

Campaign dialogues are fully voiced.

## Mods

Gallean runs the Dzieje Nevendaar and MNS mods, with their new units, items, rules and campaigns. You can pick a mod when you start a new game.

> [!NOTE]
> Contact me if you would like to have your mod included in Gallean.

## System requirements

- **Operating system:** Windows 10 or newer (x64), Linux (x64), macOS (64-bit Apple Silicon or Intel)
- **Processor:** Any 64-bit dual-core
- **Memory:** 4 GB RAM
- **Graphics:** 1 GB, DirectX 10 or OpenGL 3.0. Integrated graphics work.

## Save games

| Platform | Location |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Gallean\Saves` |
| Linux | `~/.local/share/Gallean/Saves` |
| macOS | `~/Library/Application Support/Gallean/Saves` |

## Building

You will need the .NET SDK 11. See [`global.json`](global.json).

```bash
dotnet build
```

Run the client for your platform:

```bash
dotnet run --project src/Gallean.Client.Windows
dotnet run --project src/Gallean.Client.Linux
dotnet run --project src/Gallean.Client.MacOS
```

## Tests

```bash
dotnet test
```

Screenshot tests are explicit and need the game assets:

```bash
dotnet test --filter TestCategory=Visual
```

## Publishing

Each client publishes as a Native AOT build for its own platform, so you need the [Native AOT prerequisites](https://learn.microsoft.com/dotnet/core/deploying/native-aot/#prerequisites) installed. On macOS, install Xcode or its Command Line Tools (`xcode-select --install`).

```bash
dotnet publish
```

The release will be in `dist/` at the root, for example `dist/Gallean-0.8.0-linux-x64.zip`.

## Assets

The game needs a `.galleanpack` with assets. [Packer](tools/Packer) can build one from your own copy of the original game and can enhance it with the 4K asset pipeline.

---

<sub>Gallean is an independent fan project, unaffiliated with Strategy First. Disciples is a trademark of its respective owners.</sub>
