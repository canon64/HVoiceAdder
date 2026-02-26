# HVoiceAdder

A BepInEx plugin for **Koikatsu Sunshine** that injects custom WAV files into H-scene voice pools per character, mode, and excitement level.

## Requirements

- Koikatsu Sunshine
- BepInEx 5.x

## Installation

1. Copy `HVoiceAdder.dll` into `BepInEx/plugins/HVoiceAdder/`
2. Launch the game once to generate the `voice/` folder structure automatically

## Adding Custom Voices

Place WAV files under:

```
BepInEx/plugins/HVoiceAdder/voice/
└── c{XX}/          ← character folder (e.g. c13, c24)
    └── {mode}/     ← scene mode (see below)
        └── {state}/  ← excitement level 0–3
            └── *.wav
```

### Modes

| Folder | Description |
|--------|-------------|
| `aibu_start` | Foreplay start |
| `aibu` | Foreplay |
| `houshi` | Service (handjob/blowjob) |
| `sonyu` | Insertion |
| `masturbation` | Masturbation |
| `peeping` | Peeping |
| `lesbian` | Lesbian |
| `houshi_3p` | Service (3P) |
| `sonyu_3p` | Insertion (3P) |

### Excitement Levels (state)

| Folder | Level |
|--------|-------|
| `0` | Calm |
| `1` | Normal |
| `2` | Aroused |
| `3` | Climax |

### Condition Subfolders (optional)

To restrict playback to specific conditions, place WAVs in a subfolder inside the state folder:

| Folder | Condition |
|--------|-----------|
| `first_insert` | First insertion (both vaginal and anal virgin) |
| `virgin` | Vaginal virgin, not yet inserted |
| `anal_virgin` | Anal virgin, not yet inserted |
| `insert_ok` | Insertion OK state |
| `before_org` | Before first vaginal orgasm |
| `before_anal_org` | Before first anal orgasm |
| `after_org` | After vaginal orgasm |
| `after_anal_org` | After anal orgasm |
| `kokan` | During vaginal insertion |
| `no_condom` | No condom |
| `anal` | During anal insertion |
| `girlfriend` | Girlfriend flag |

WAVs placed directly in the state folder (no subfolder) play regardless of conditions.

### Supported WAV Formats

- 16-bit PCM
- 8-bit PCM
- 32-bit IEEE float

## Settings

`Settings.json` is auto-generated in the plugin folder on first launch.

| Key | Values | Description |
|-----|--------|-------------|
| `Mode` | `mix` / `replace` | `mix`: custom WAVs added to the existing pool. `replace`: only custom WAVs play. |

The mode can also be toggled in-game via the UI.

## UI

Press **F10** to open the overlay window.

- Enable / disable the plugin
- Toggle mix / replace mode
- View loaded slot info and WAV counts
- Rescan the voice folder
- Recent playback log

## Building from Source

```bash
dotnet build HVoiceAdder.csproj -c Release
```

Requires reference DLLs from `KoikatsuSunshine_Data/Managed/` and `BepInEx/core/`. See `HVoiceAdder.csproj` for details.
