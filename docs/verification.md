# HC 3.4.1 installer update

This fixes the installer rejecting Silksong 1.1.33502. The installed mod files
are identical to HC 3.4.0, including HUD, head colours, rescue fixes, Craw smoothing,
shared map pins, Bud audio toggle and healthbar settings.

Extract the full ZIP. Run Install.ps1 and enter the game folder, just as before.
The installer verifies its payload, reads the native game version, and checks all
32,443 native API references against the installed 1.1.33502 assemblies before
copying files. The previously tested exact 1.1.33339 build remains supported.
Other game versions and missing APIs are refused before file writes.

Use the same game patch and mod payload on both PCs. A PC with HC 3.4.0 already
has these exact mod DLLs and needs no mod reinstall. This installer does not
update the game itself. Keep both game installations on the same patch.

1.1.33502 validation used the published Silksong.GameLibs reference assemblies
and the existing Unity libraries for engine references. The full installer path
passed a reference-file fixture in Windows PowerShell 5.1. Removing a required
HeroController API was correctly rejected. The prior installation, rollback and
mismatched-build fixtures also passed. Gameplay on 1.1.33502 has not been tested
here because that game installation is unavailable locally. API resolution does
not establish scene, asset, FSM or gameplay compatibility.

The local 1.1.33339 game and HC 3.4.0 installation were left as they were.
See COMPATIBILITY-REPORT.md for earlier runtime checks and their limits.


# HC 3.4.0 verification

This package uses stable Candy SSMP v0.5.36 with the HC movement patch and
healthbar controls, plus HC Presentation 3.4.0. It targets the supplied Windows
Silksong 1.1.33339 installation. It does not update native game files.

The native-reference scans checked 29,143 SSMP and 3,300 addon instructions
with no missing game members. The 139 existing addon checks passed. Fresh install,
upgrade, rollback, and rejection of mismatched games and loaders passed.

Two isolated clients used copied saves and a local UDP connection. Both received
native pin coordinates from the other player. Both loaded the new healthbar
controls, applied Bosses mode and 60% opacity, muted a source using an actual
Bud clip name, and restored its previous mute state when the option was enabled.
The audio source was a test object, so this does not verify audible inventory
playback. Both retained remote HUD data, head colour materials and ready checks.
The first run also completed five-hit rescue with the new SSMP foundation.

The cocoon sprite could be rendered in isolation. The full-frame capture and
Renderer.isVisible checks remain unreliable in hidden test windows. A normal
co-op session is still needed for full-scene visual acceptance, map placement
interaction, island map switching and internet latency. The existing Craw
smoothing patch was merged with upstream movement bookkeeping. Its internet
behaviour has not been measured in this update.

Native pins use owner-labelled overlays. They retain coordinates and marker type
labels, while their overlay symbols use the existing exploration pin artwork.
Only the current main/island map group is broadcast. Older custom exploration
pins still work. Both players need addon network version 3.4.0.

The Bud toggle checks sources every 150 ms. A newly started source may briefly
sound before detection. Settings default to prior behaviour, with Bud audio On
and healthbar mode Original following the existing SSMP toggle.

Source and licences are included. User saves, credentials, configuration files,
native game assemblies, extracted assets and test plugins are excluded.
