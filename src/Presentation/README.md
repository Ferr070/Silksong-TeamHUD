# HC 3.4.0

Built on stable Candy SSMP 0.5.36 for the supplied Windows game 1.1.33339.
Both players need this package. The game itself is not updated by this installer.

The custom HUD, head colours, five-hit rescue and Craw correction smoothing are
retained. The movement patch now also updates SSMP's remembered movement steps.

Native map pins are shared while connected. Place and remove them through the
normal map menu. Teammates see a coloured label with the owner and pin type.
Main-map and island-map pins are displayed on their corresponding maps. Shared
pins are visual overlays and do not consume the other player's pin supply.
Up to 56 native pins and eight custom exploration pins are sent per player.

Game Options > Teammate HUD now has creature healthbar modes for bosses, enemies,
both, Off and Original. Original follows the existing SSMP toggle. Additional
controls change opacity, damage trails and numbering in fights with several
bosses. The Twisted Bud sound toggle is local and defaults to On. It restores
previous mute states when enabled again. It checks audio sources every 150 ms,
so a newly created source may briefly sound before it is muted.

Extract the full ZIP and run Install.ps1 with -GamePath pointing to the folder
containing Hollow Knight Silksong.exe. The installer backs up displaced files and
saves, checks game and payload hashes, and retains existing preferences.
Rollback.ps1 accepts the backup path printed by the installer.

See COMPATIBILITY-REPORT.md for validation and limits. Source archives and
licenses are included under source and licenses.


# HC Silksong Presentation 3.3.0 — Sea of Sorrow

Compatibility release for Silksong **1.1.33339** with Candy SSMP **0.5.30**, pinned
at 1949ef43a48a645c9140977283886e56d6315712. All custom 3.2.1 gameplay-independent
features and config keys are retained. The HUD network format remains 3.2.0;
all players need the new SSMP foundation and matching game version.

The full release has a combined installer, loader, rollback, exact game/payload
hashes and source archives. Use its root README and Install.ps1. The historical
standalone addon installer in this source tree is not the Sea of Sorrow installer.
The original 1.0.30000 installation is kept separately for rollback.

Retains names/fonts, native masks/Silk/currency, remote-only head colours,
25/50/75/100% remote opacity, arrows/rescue anchors, overhead health, typed pings,
communication wheel, ready checks, map pins, loadout panel, three presets and
custom presets, accessibility palette/badges, local session summary, preview,
contextual HUD visibility, movable HUD editor, warm caches, outline removal,
optional network counters and performance diagnostics. Existing preferences are
kept by the installer; the optional PreviousGamePath imports addon settings,
custom display presets and slot-specific pins when the target has none.

The underlying co-op upgrade includes its own Sea of Sorrow room, creature,
travel, progression and game-API adaptations. New creatures use upstream's
native-per-client simulation policy; this release does not promise identical
positions for every enemy on both computers. Currency/equipment remain personal
under the co-op foundation's existing rules.

Validation evidence and remaining manual checks are in the release root report.

## Integrated settings

**Game Options > Teammate HUD** (title-screen or pause-menu Options).
A dedicated page under the game's Options menu, with Health / Players / Co-op / Layout tabs. Multiplayer connection and server options stay in SSMP.
Preferences are local and save immediately in BepInEx/config/local.hc.silksong.presentation.cfg.
Existing preferences carry over. Obsolete 1.0.0 Settings/Key entries are ignored.

| Setting | Choices / default |
|---|---|
| Overhead name size | 25/40/**50**/65/80/100/150% |
| Overhead name opacity | 10/20/**40**/60/80/100% |
| Name font | Original, **TrajanPro-Bold SDF**, Perpetua-SDF; missing-glyph fallback |
| Teammate health HUD | **On** / Off |
| HUD scale | 65/80/**100**/120/150%; 100% matches native masks |
| Player head colours | **On** / Off; remote native Hornets only |
| Reference edge arrows | **On** / Off; off-screen same-room teammate/rescue anchors |
| Temporary overhead masks | **On** / Off; three seconds after health changes |
| Silk/resource HUD | **On** / Off; actual owner Silk/capacity and native visuals |
| Rosaries | **On** / Off; carried owner balance with native icon |
| Shell Shards | **On** / Off; owner balance with native icon |
| Currency visibility | Always / **On change (5s)** / Off |
| Reset display defaults | Restores only Teammate HUD preferences |

Names use screen-space text/outline/shadow, as in the confirmed Hollow Knight 1.2.2
addon: default 15 points at 1080p, scaling with resolution and HUD scale. Native colours
and visibility remain. Shadows scale/fade with text; names reserve overhead-mask space.
Rich text/control text is disabled. Names do not tint/fade heads, health or Silk.

Only remote native heads receive their owner's chosen SSMP indicator colour, independent
of coloured names. Your own Hornet stays unchanged. Owned materials/texture variants
preserve eyes, ink, cloak, needle, alpha and native shading. Custom skins, unrecognized
atlases and conflicting texture overrides retain their appearance. Toggle off or
disconnect restores materials. Unused variants expire in five seconds, atlases in ten;
GPU/CPU memory grows with active atlas/colour combinations in larger parties.

## Remote state and native presentation

Each owner publishes their health/upgrades/blue health, Silk/capacity, lifecycle,
position/cocoon anchor, indicator colour and actual active native visual layers.
The server stamps identity/connection generation, rejects delayed/duplicate packets and
limits updates to 10 Hz. Receivers bound/validate data and expire it after three seconds.
Remote values are never inferred from the observer's save. Missing data is unavailable.

New visual-only tk2d/SpriteRenderer objects reuse native artwork, shader, geometry,
full transform scale, animation phase and relevant shader arc/fill parameters. Native
health/Silk controllers, FSMs, particles, audio, input and gameplay callbacks are not
cloned. No local HUD object or shared material is edited. Loop, loop-section, once and
ping-pong playback is visual-only; random clips hold the sampled owner frame. Native
particle/audio parity is not promised; packet loss can miss short effects.

Corner native-size mask rows wrap and identify each player. Larger parties rotate three
teammates every eight seconds. Downed/dead/loading/paused/unavailable states are explicit.
Silk shows native layers when resolvable and actual numbers; missing art says visuals
unavailable. Temporary overhead masks are 75% of corner size. Arrows use the actual
owner/cocoon anchor, same-room only; cross-room coordinates are never invented. Displays
hide with native HUD/pause; native maps remain. No legacy room/directional-name overlay
is introduced. SSMP has no matching public observing/spectating/shared-health mode to
reproduce from HollowConnect; its tested campaign/gameplay rules remain authoritative.

## Two-player acceptance (host + VM or friend's PC)

1. Confirm both logs load Presentation 2.1.0 and client/server HC Presentation 2.1.0.
   Connect normally; own native health/Silk must remain unchanged.
2. Use different health upgrades/resources. Alternate damage/healing and Silk spending/
   gain. Each row must follow the other owner. Compare native mask/spool size, shading,
   dark details, alpha and motion at HUD scale 100%.
3. Check temporary overhead masks/name clearance, all settings and persistence. Own head
   stays native; remote head matches owner's SSMP indicator. Check idle/run/jump/attack/
   healing/hurt frames: cloak, needle, eyes, ink and native flashes remain intact.
4. Move off-screen, go down/rescue, change rooms, pause/map/dialogue and reconnect. Check
   arrow direction/anchor, lifecycle labels, expiry/hiding and recovery.
5. Check aspect ratio/UI scale; larger parties additionally check paging and wrapping.

Automated codec/state/pixel checks and startup/menu checks do not prove live multiplayer
visual correctness. This is an acceptance candidate until the two-player checks pass.
Save both BepInEx/LogOutput.log files and screenshots when reporting a mismatch.

Source and GPL-3.0-only license are included under source/. Build with .NET 9+ against
your installed dependencies. See FEATURE-INVENTORY.md for exact reference/provenance
and adaptation status. Private native assets/proof inputs, game DLLs, keys, configs and
saves are excluded from distribution.

## 2.1.0 transport correction

The 2.0.1 host log showed SSMP rejecting SendChunkData: that API requires payloads
larger than 65535 bytes. This release removes that call and uses compressed snapshots
split into numbered fragments of at most 512 payload bytes over standard updates.
One fragment is submitted per 100 ms; each source retains one active and one latest
snapshot. Receivers reassemble bounded data, reject malformed/duplicate/expired pieces,
and preserve transit age. Disconnect clears queues; hosting again restarts the relay.
Camera-facing labels from 2.0.1 are retained. Install 2.1.0 on both games and server.

Automated coverage includes actual SSMP serialization, reordering, duplicates, missing
fragments, expiry, queue bounds and relay fairness. Live host/guest visual acceptance
is still required; these tests do not establish a multiplayer visual pass.
## 2.1.1 edge-arrow names

Restores the reference HUD's edge-arrow labels: Perpetua body font at 24 points at
1080p/HUD scale 100%, opaque white text, half-opacity black shadow at (2,-2), and a
44px inward offset. Rescue labels use the reference dagger prefix and pale pink.
Font size, shadow and spacing scale with viewport height and HUD scale. Labels remain
upright, fit inside the viewport, and disappear with their arrows. Overhead name
size/font/opacity settings remain independent, as in the reference addon.

Network addon stays 2.1.0, compatible with the confirmed two-player 2.1.0 build.
Install 2.1.1 on each PC that should display names beside its edge arrows.
The user confirmed bidirectional health/Silk, head colours, reconnect, downed/rescue,
and restart persistence on 2.1.0. The new arrow labels still need visual acceptance;
four-plus-player paging and uncommon health/resource variants remain untested.
## 2.2.0 currencies and menu

Adds compact Rosary/Shell Shard counters beneath each teammate's Silk display. Native
HUD_coin_v020000 / shell_shard_icon0000 artwork comes from the installed game; no game
assets are distributed. Captures only the owner's carried balances, not rosary strings
or stored/shared totals. Counts use separate switches and Always / On change (5s) / Off.
On change is the default; each currency's timer follows its own changes, independently
of health and Silk. Stale owner data is hidden, never replaced by the observer's balance.
Missing icon definitions fall back to named counters. Zero remains a real known value.

The settings section is now Teammate HUD, with Health & Resources, Names & Head Colours,
Directional Arrows, and Layout & Appearance. Native Perpetua body/Trajan title fonts,
quiet selectors, focus highlighting, selected-option help and a display-only reset
replace the former flat list. Existing preferences carry over; the reset is optional.
Both games/server require network addon2.2.0. The established bounded fragment transport
is retained. Build,56 codec/state/pixel/transport/currency checks and compiled gameplay
safety audit pass; new counters/menu require the user's live visual acceptance.
## 2.3.0 layout, arrow names, warning and pings

Adds all remaining suggested features. Settings stay in the grouped Teammate HUD page:

- Layout: Original (default, established top-right appearance), Top right/left or
  Bottom right/left. Alternate corners align whole rows, including masks, Silk,
  currency and labels. Adjust horizontal margin1–15% (default3), vertical2–20%
  (default7), and row spacing100–150% (default100). Bottom corners stack upwards.
- Arrow labels: independent size50–150% (default100, Perpetua24pt at1080p) and
  opacity10–100% (default100). Text and shadow scale/fade together; pointer and
  overhead-name settings are independent.
- Low-health highlight: On by default; warm the teammate corner/overhead name for
  three seconds after a health change while alive at25% health or less without blue
  health. Heartbeats do not restart it. No flashing, sound or gameplay changes.
- Teammate pings: On by default; press P to mark your current position for six seconds.
  Select Cursor target to mark the mouse location within the game viewport. Bindings
  offered in-menu: P, F6, F8, middle mouse, controller button8, None. Other Unity
  KeyCode values are supported in config. Input is suppressed when unfocused, paused,
  HUD hidden, chat open, or a selectable input/menu control is focused. One-second
  local cooldown and one marker per player. Markers show the sender name and colour,
  appear on the edge when off-screen, and are only shown in the same room. The sender
  sees their marker too. Expiry includes owner age and transport age; duplicate
  snapshots cannot extend/move/replay it. Disconnect clears marker state.
- Reset display defaults also restores these new preferences; no preferences reset
  automatically on upgrade.

Corrects the Rosary icon: native HUD_coin_v020000 is a one-pixel placeholder frame;
this release uses the full HUD_coin_v020003 frame. Native assets remain excluded.
The established gameplay/SSMP/BepInEx baseline remains unchanged.

Both games/server require network addon2.3.0.75 automated checks, clean build and
compiled gameplay safety audit pass. New layout, ping, warning, selector and icon
visuals need the user's live host/VM acceptance; no automated gameplay pass is claimed.
## 2.3.1 cleaner Silk display

The native animated Silk meter now stands alone, without the redundant numeric Silk
caption beneath it. Currency counters and later teammate rows move up to reclaim that
space. Numeric/status text remains a fallback only if native Silk artwork is unavailable.
Network addon stays2.3.0; compatible with2.3.0 peers. Update each PC whose display should
use the cleaner layout. This is a local presentation change only.
## 2.3.2 native Silk alignment and sharing clarification

Restores the owner's native Thread-to-Health1 offset and native depth/sorting. The
spool/needle shares the health strip behind the masks; the actual lower Silk bar keeps
its native position. The renderer no longer repacks every Silk layer into a separate
box below health. Currency sits below the lower bar. Anchor coordinates occupy the
previously unused resource-layer values14–16; network addon remains2.3.0 compatible.
Older snapshots use the equivalent local native HUD anchor for cosmetic positioning.
78 automated checks pass; live alignment acceptance remains pending.

The HUD does not alter gameplay sharing. The pinned SSMP foundation keeps ground
pickups/currency and ordinary equipment purchases personal. Shared world/story flags
and selected shared-house purchases are exceptions; this is not an all-shared wallet
or equipment mode. See the pinned SSMP source CoopSave.StoryItems.cs and
CoopSave.SharedPurchases.cs. Joining/catching up story progress is a separate operation.
## 3.0.0 co-op tools and customization

Both games/server require network addon3.0.0. Earlier versions cannot exchange this
expanded cosmetic/cooperation snapshot. The pinned SSMP0.5.25 gameplay foundation,
BepInEx and campaign files are unchanged. This update does not share currency or gear.

Controls (editable in BepInEx config; P binding also has in-menu choices):

- P sends the selected typed ping; O cycles Come here / Danger / Secret / Ready,
  with a brief type notice. Different outline shapes plus text identify meanings;
  six-second life, one-second local cooldown, typing/focus guards remain.
- F9 opens/closes the Co-op panel. Mouse/keyboard/controller UI navigation uses the
  existing EventSystem. The panel does not pause multiplayer; close it before combat.
- Party tab: inspect each teammate's actual equipped crest/tool names. Sharing can
  be disabled per owner. Loading/stale data stays unavailable. Maximum16 tools.
- Ready tab: start a20-second check, cycle incoming requests and answer Ready/Not ready.
  The initiator snapshots roster/connection identities; reconnecting or disappearing
  players do not silently count as ready. Compact banners expire after completion;
  details remain in the panel. Repeated packets cannot extend the decision window.
- Pins tab: with the native map open, place an Unopened route / Interesting place /
  Revisit pin at YOUR CURRENT MAP LOCATION. This is not a click-anywhere map editor.
  Up to8 own pins; remove the newest with the panel. Native player heads are untouched.
  Own pins persist in addon config per local save slot; clear before reusing a slot.
  Connected teammates' pins are visible on the native map while their data is current;
  this version does not archive another player's pins after they leave.
- Presets tab: Minimal / Exploration / Combat plus three custom save slots. Custom
  files store display preferences locally; network bindings/gameplay settings are separate.
- Summary tab: connected time, observed deaths, downed events and downed recoveries.
  Observations are sampled; a recovery does not identify who rescued the player and
  can include recovery through another mechanism. Tracking is optional; manual export
  writes a local text report. No upload or third-party telemetry is added.

Teammate HUD settings add optional observer-local colour-blind-friendly colours,
colour-independent player-number badges and higher-contrast labels. Remote head tint
keeps the same native-atlas/skin guards; the local Hornet stays native. Defaults retain
selected player colours. Live HUD preview shows native masks/Silk/currency, an edge
arrow and an overhead-name sample while settings change. Load a save first for native
artwork; preview uses captured native state and does not write to gameplay state.

Local preferences, custom presets, saved pins and manually exported reports live under
BepInEx/config/HC-Presentation/. They are excluded from distribution packages.

Validation: clean build,106 real-codec/state/transport/pixel/cooperation checks and
compiled no-gameplay-writes/no-native-Instantiate/no-SendChunkData audit pass. Installer
and rollback fixture checks are run when packaging. New UI, map rendering, binding,
preset persistence and multiplayer flows require live host/VM acceptance. Automated
checks do not constitute a full gameplay or visual pass.

Suggested live acceptance:
1. Update both games; send all four ping types in both directions; check shapes,
   names, expiry and no input while typing.
2. F9: inspect loadouts; request and accept/decline a ready check; test timeout and
   disconnect. No purchase/equipment/progression changes should occur.
3. Open native map, then F9 Pins: add/remove pins, compare the other game, restart
   the owner and reconnect to verify saved-slot persistence.
4. Save a custom preset, change display settings, restore it; check palette/badges/
   contrast and the in-menu live preview. Confirm preview disappears when closed.
5. Compare summary observations after a downed/dead/recovered sequence and manually
   export. Treat the counts as observations rather than credited rescue statistics.
## 3.1.0 native game Options and whole-player opacity

Moves all HUD preferences out of SSMP Mine Only. The game's Options screen now has a
Teammate HUD entry, shared by title and pause Options. Its dedicated native-canvas page
has Health, Players, Co-op and Layout tabs, native fonts, larger rows, scroll-to-selection
for keyboard/controller navigation, and Back/Cancel routing to the game Options screen.
The original native back reference, canvas/input flags and navigation are restored on
close/disposal. No native controller/FSM objects are cloned. SSMP settings are untouched.

Players > Other player opacity offers25/50/75/100%, default100%. Applied locally to
remote avatar sprites and attached supported mesh/effect shader colours; own Hero,
names and addon HUD objects are excluded. Native alpha/fades are tracked as the base,
not multiplied cumulatively; original alpha is restored when leaving a room,
disconnecting, disabling opacity or unloading. This setting is included in display
presets and the display-default reset. The network addon remains3.0.0 compatible.

Build clean;110 automated checks and compiled gameplay safety audit pass. New native
page placement, Back/controller navigation and live visual alpha still require the
user's in-game acceptance. Test both title and pause Options, all four opacity choices,
room changes and reconnects. The gameplay/SSMP/BepInEx baseline is unchanged.

## 3.2.0 communication wheel, contextual visibility and movable HUD

This release includes the 3.1 native Options page, whole-player opacity and corrected
Options entry spacing, plus the three requested features below. Native game/SSMP
versions remain pinned. The addon protocol is now 3.2.0 because the accepted ping
meanings expanded; distribute this same ZIP to all players and the server.

### Communication wheel

Hold **G** (keyboard) or **controller button 8** by default. Move the mouse toward
one of the eight messages, or use the game's movement stick/directional bindings,
then release the hold button. The center dead zone cancels; Escape cancels too.
Messages: Come here, Danger, Secret, Ready, Wait, Follow me, Need healing, Thanks.
The selection starts empty, so opening/releasing without choosing sends nothing.
Wheel messages mark your own location; the ordinary P binding retains its selected
Player/Cursor target. Six-second markers, one-second cooldown, same-room rendering,
connection-generation checks and bounded transport remain in effect. Ready here is
a quick message; the existing twenty-second ready-check system remains separate.

Configure the wheel toggle, keyboard binding and controller binding under
**Options > Teammate HUD > Co-op**. Choose a free button for your controller layout.
Opening the wheel does not pause multiplayer or suppress character movement. Typing,
menus, loss of focus and unavailable gameplay cancel/suppress the wheel.

### Contextual corner HUD visibility

Under **Health**, enable **Contextual visibility** (off by default to preserve your
existing display). Quiet panels fade smoothly to **25%** opacity by default after a
**six-second** activity hold. Idle opacity includes fully hidden; hold choices are
3, 6, 10 or 15 seconds. Health changes, own damage/healing and ping activity reveal
panels immediately. Low health, downed/dead/loading/paused/unavailable teammate states
stay visible; own critical/downed/dead state also keeps panels visible. Heartbeats
do not restart health-change holds. This affects corner masks, Silk, names and
currency together. World names, overhead masks, rescue arrows and ping markers keep
their independent visibility. The editor and preview always show full opacity.

### Movable HUD editor

Load a save, then open **Layout > Move HUD / layout editor**. The settings frame hides
while the native-art preview is displayed. Drag its gold outline or nudge it with
arrow keys / the game's menu movement stick. The editor moves the complete corner
block, including labels, Silk and currencies; multiple teammate rows share the same
custom anchor and are corrected together at viewport boundaries.

- **Save / Enter / controller menu-submit** keeps the custom position.
- **Cancel / Escape / controller menu-cancel** restores the opening layout and margins.
- **Reset / R / controller button 3** previews the original layout and default margins.
- **Snap / Tab / controller button 2** toggles a 5% grid; Shift temporarily bypasses mouse snapping.

Positions are stored as viewport fractions and included in custom display presets.
The HUD corner setting gains **Custom**. Settings are held in memory during dragging
and written once when finishing. Losing focus or unloading the player cancels edits.
The editor uses one sample panel; real party rows still page in groups of three.
Native artwork requires a loaded save; very large panels cannot fit smaller viewports.

Validation: clean build, 139 automated checks covering all eight message codec paths,
wheel direction/dead-zone logic, context holds and urgent visibility, snapping,
viewport resizing and multi-row boundary placement. Compiled gameplay-safety audit
and installer/rollback fixtures are also checked before packaging. New GUI visuals,
controller bindings, live fading and two-player wheel delivery require in-game
acceptance; automated checks do not establish rendered or multiplayer acceptance.

