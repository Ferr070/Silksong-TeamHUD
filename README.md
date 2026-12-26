# Silksong TeamHUD

A co-op presentation and quality-of-life mod for Hollow Knight Silksong, combining
HC Presentation with the Candy SSMP co-op foundation.

[Download the latest release](https://github.com/Ferr070/Silksong-TeamHUD/releases/latest)
· [Project website](https://Ferr070.github.io/Silksong-TeamHUD/)
· [Report an issue](https://github.com/Ferr070/Silksong-TeamHUD/issues)

## Features

- Teammate health, Silk and currency HUD with native game artwork.
- Custom head colours, player opacity, name styling and accessibility controls.
- Movable HUD, presets, contextual fading, pings and communication wheel.
- Shared native map pins with owner labels, exploration pins and ready checks.
- Five-hit co-op cocoon revival and smoothing for Craw movement corrections.
- Twisted Bud audio toggle and enemy/boss healthbar visibility controls.
- Healthbar opacity, damage trails and boss identification numbers.

## Download and install

Download **HC-Silksong-Sea-of-Sorrow-3.4.1.zip** from Releases and extract the
whole archive. Close the game, then run in PowerShell from the extracted folder

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Install.ps1 -GamePath 'C:\path\to\Hollow Knight Silksong'
```

The folder must contain Hollow Knight Silksong.exe. Both players need the same
mod payload and game patch. Settings are under **Game Options → Teammate HUD**.
The installer verifies the payload and game compatibility, backs up displaced
files and saves, and preserves preferences. It prints a backup path for
Rollback.ps1. Read the README included in the release before installing.

## Compatibility

| Package | Foundation | Addon | Game support |
| --- | --- | --- | --- |
| 3.4.1 | SSMP 0.5.36 with HC changes | HC Presentation 3.4.0 | Windows 1.1.33339 tested locally, 1.1.33502 API checked |

3.4.1 updates the installer. Its mod DLLs are identical to 3.4.0. The game itself
is obtained and updated separately. Xbox console support is unavailable.

The 1.1.33502 installer checks 32,443 native API references against the installed
game. Gameplay on that patch has not been tested locally. Hidden-window tests do
not establish complete visual or input acceptance. Full internet-latency and DLC
playthrough tests remain outstanding. See [verification](docs/verification.md).
The Bud mute option checks every 150 ms, so a new source may briefly sound.

## Source and build

- `src/Presentation` contains the GPL-3.0 custom addon.
- `src/SSMP` contains the LGPL-2.1 Candy SSMP fork with HC changes.
- `installer` contains the installer, rollback, validation and rebuild scripts.
- `licenses` contains component licence notices.

The release includes exact source archives and Build-FromSource.ps1. Install the
.NET SDK, provide your local game path, and run that script from the extracted
release. It builds without replacing your installed mod. The scripts under
`installer` use `payload` from the full release archive.

Game assemblies, extracted game assets, saves, credentials and private test data
are excluded from this repository and the release. Native artwork is accessed
from each player's installed game.

## Credits and licences

SSMP originated with [Extremelyd1](https://github.com/Extremelyd1/SSMP). The co-op
foundation is [Candy-649's SSMP fork](https://github.com/Candy-649/SSMP), based here
on stable v0.5.36. Original attribution and notices remain in its source.
HC Presentation and the combined distribution are maintained here by Ferr070.
The game belongs to Team Cherry. This project is unofficial.

The components retain their respective licences. See [licensing](LICENSE.md).
