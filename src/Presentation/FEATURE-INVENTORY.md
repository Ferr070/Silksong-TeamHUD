# Confirmed Hollow Knight 1.2.2 feature parity checklist

Reference confirmed by user on 29 November 2026:
E:/HKMOD/HollowConnect-HUD-dev/TeammateHud/dist/HollowConnect-0.3.1-Unity6-TeammateHUD-1.2.2-native-health-preview/HollowConnect-0.3.1-Unity6-TeammateHUD-1.2.2-native-health-preview.
Manifest source b72cb092925256da52297f23de7bf41c71eb507a. Payload DLL matches installed
Hollow Knight: CE7B3530999AF834CBC6B40166D1964155B22197A21A4AB4ABA0D0278B1FECCB.
HudMod, HudView, OverheadNames, PlayerHeads, HealthLayout and State match the reviewed
development source by hash. Reference/implementation/health/head/Soul assessment docs reviewed.

All rows below describe 3.2.0 source; two-player/GPU evidence must be recorded
separately. Implementation alone is not acceptance or a claim of visual perfection.

| Confirmed previous custom feature/settings | Silksong adaptation | Acceptance still needed |
|---|---|---|
| Integrated mod settings; persistent local values | Game Options > Teammate HUD; dedicated Health / Players / Co-op / Layout pages | Expanded page, controller/keyboard navigation, restart persistence |
| Name size 25/40/50/65/80/100/150%, default 50% | Same choices; screen-space 15pt at 1080p default; native glyph fallback | Live name size/font across camera zooms and aspect ratios |
| Opacity 10/20/40/60/80/100%, default 40% | Same values; outline/shadow scale/fade together; native RGB retained | Readability and player colour changes |
| Name font/title look and overhead health clearance | Trajan default, Original/Perpetua selection; masks reserve name space | Joined/recreated labels and damage-mask overlap |
| Remote-only head colours, own Knight native | Native Hornet CPU head mask; owner SSMP indicator colour; own avatar untouched | Live GPU readback/materials, both host/guest, hurt/attack/heal frames |
| Head-colour setting independent of name colour | Separate persistent toggle; shared materials/property blocks untouched | Native coloured-names off while remote heads stay coloured |
| Head texture safety/shading/alpha and restore | Four native atlas signatures; 1,828 definitions; owned variants; skin/override fallback; expiry/restore | GPU colour-space compatibility and lifecycle cleanup |
| Native full/empty/Lifeblood masks and 100% native size | Owner health/blue/max and active native layers; material/scale/geometry preserved | Different upgrades, damage/heal, blue/special states and native-size comparison |
| Health visibility setting, scale 65/80/100/120/150% | Same toggle/choices, default 100%; independent native Silk toggle | Native local HUD remains unchanged; live scale/position/overlap |
| Three-second temporary overhead health at 75% corner size | Native mask layers; change timestamp retained across heartbeats/Silk updates; name clearance | Damage/heal timing and many masks |
| Reference off-screen arrows and rescue-body anchor | Mesh arrows using live same-room avatar or owner/cocoon anchor; separate toggle; 2.1.1 restores Perpetua 24pt opaque labels with reference shadow/rescue marker | Direction, camera margins, rescue waits and room transitions |
| Three peers per page, rotate every eight seconds | Same page count/period and native-size wrapping, page marker | Four-plus players and row height at high capacities |
| Owner identity, sequence/session/reconnect/stale guards | Server stamps identity/connection generation; monotonic sequence; departed watermark; 3s expiry; bounded queue/rate/packet | ID reuse, disconnect/rejoin, pause/loading recovery |
| Dead/downed/loading/paused/unavailable statuses | Explicit owner snapshots; read-only pinned SSMP downed adapter; no local-owner substitution | Death/rescue/full wipe and room transitions |
| Soul/status/orb resource display | User explicitly approved Silk equivalent; owner Silk/current capacity plus actual native spool/crest layers, shader fill, phases and numeric state | Different Silk capacities, gain/spend/regen/broken spool/crests; native visuals |
| Native visible/paused/offline/map/dialogue hiding | Native HUD visibility/game-state gates; original assets/materials restored offline | Map/dialogue/notifications and reconnect |
| Suppress legacy directional/room text; preserve native map | No duplicate legacy overlay introduced; native SSMP map untouched | Confirm no overlap with SSMP's indicators |
| Backups/pinned baseline/rollback/friend package/source/license | Addon-only installer/rollback; matching v2 network build for both PCs; source/license included | VM install and connection acceptance |

HollowConnect's observing/spectating/linked-health statuses refer to that foundation's
own gameplay modes, not features implemented by the custom HUD. The tested SSMP fork
has no equivalent public modes to map here. No shared-health/campaign rules are invented.
Its enemy/boss/progression/rescue/map behaviour remains with SSMP unchanged.

The old Soul assessment proposed additional native animations/effect events but did not
implement them. The Silk port sends actual owner visual frames, native loop-section/
ping-pong phase and relevant shader fill, without copying controllers/particles/audio.
Random animation choices hold the sampled owner frame; no fake random effect is generated.
Native particle/audio/short transient parity is not claimed. Missing remote assets are
reported as unavailable, including numeric Silk when visual resolution fails.

CPU checks are 32 focused cases plus a native 1,828-frame/four-atlas/two-colour proof
that all alpha and unselected pixels remain byte-identical. Exact live pixels, GPU
readback and multiplayer behaviour await the planned host + Windows VM acceptance.

## User acceptance, 30 November 2026

The user tested 2.1.0 on the host and Windows VM and confirmed bidirectional damage,
healing/Silk updates, remote-only head colouring, reconnect, downed/rescue and settings
persistence. Screenshots531–533 show the corresponding native/remote masks and Silk.
These are user-reported acceptance results, not an automated full-gameplay pass.
A subsequent user check identified omitted names beside edge arrows. 2.1.1 restores
those labels from ReferencePartnerHud.PlaceArrow / ReferenceHudCanvas.NewText;
new-label visual acceptance is pending. Earlier statements of complete feature parity
were too broad. Larger-party paging and uncommon native states remain untested.
## 2.2.0 additions
Owner-specific carried Rosaries and Shell Shards, native icons, independent toggles,
Always/On change(5s)/Off policy, independent currency timers and stale guards.
Grouped native-font settings with focus highlighting, descriptions and optional reset.
New protocol2.2.0 requires both clients/server updated.56 automated checks pass.
Counter/menu live visual acceptance remains pending; no new game modes are introduced.
## 2.3.0 remaining suggested additions
All remaining user-authorized suggestions are implemented: configurable corner/margins/
row spacing, independent arrow-name size/opacity, brief critical-health name highlight,
six-second same-room teammate pings with target/binding/toggle/cooldown, and reset support.
Rosary placeholder frame corrected to visible frame0003.75 automated cases pass;
new features still require user live visual/input acceptance.2.2 screenshots544/545 show
currency counts and native shard artwork; they revealed the Rosary placeholder frame.
## 3.0.0 user-authorized co-op/customization set
Implemented typed pings, local display presets/custom slots, timed roster-aware ready
checks, native-map exploration pins (current own map position; local per-slot own-pin
persistence), optional actual loadout inspection, accessibility palette/number badges/
contrast, local sampled session summaries/manual exports, native-art settings preview.
World drops/equipment sharing remains outside this HUD update. Network3.0.0 requires
matching clients/server.106 automated checks pass. New feature UI/input/map/persistence
and multiplayer visual acceptance remain pending the user's manual host/VM testing.

## 3.2.0 requested additions

- Eight-message hold/release communication wheel, keyboard/mouse and native movement-stick selection; center cancel, configurable bindings and existing ping transport limits.
- Optional contextual corner-panel opacity; full visibility after health/ping activity and throughout urgent/unavailable states; separate world cues retain their visibility.
- Native-art drag/nudge editor with 5% snapping, Save/Cancel/Reset, normalized custom anchor, whole-block boundary correction and preset persistence.
- 139 automated checks. Rendering/controller/two-player acceptance is pending user testing. All peers/server must use addon network3.2.0.
