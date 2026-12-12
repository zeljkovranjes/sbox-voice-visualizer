Voice Visualizer
================

<img src="Assets/ui/branding/voice-visualizer-mark.svg" alt="Voice Visualizer" width="96" align="right">

[<img alt="github" src="https://img.shields.io/badge/github-zeljkovranjes/sbox--voice--visualizer-8da0cb?style=for-the-badge&labelColor=555555&logo=github" height="20">](https://github.com/zeljkovranjes/sbox-voice-visualizer)

Voice Visualizer is a voice HUD addon for s&box's [Sandbox], by chomnr. When
players talk, it shows each speaker in a dark card that draws their voice live
in one of 21 styles, and an optional compact bar above visible speakers in the
world. It runs on its own, and registers automatically as a module when
[Superuser] is installed.

[Sandbox]: https://sbox.game/facepunch/sandbox
[Superuser]: https://github.com/zeljkovranjes/sbox-superuser

```console
$ dotnet run --project Tools/VoiceVisualizerTests
```

<br>

## Features

- **21 styles drawn from the speaker's voice:** a silent speaker draws nothing. Ten draw the scrolling loudness history, newest sound on the left: `halftone` (rainbow dot matrix), `ember` (orange dot matrix), `led` (segmented meter with caps up to the held peak), `glow` (mirrored blue-violet bars with a halo), `needles` (pink spikes), `ribbon` and `bloom` (layered mirrored envelopes, the outer layer at the held peak), `dots` (rows of dots lifted by the voice), `tide` (loudness above the line, lipsync spectrum below it) and `helix` (how much louder or quieter the voice is than a moment earlier, as strand pairs that cross wherever the loudness turns). Seven draw the 14 lipsync viseme bands, vowels on the left and sibilants on the right: `bars`, `strings` and `lens` (rainbow line bundles), `hills` (violet outlines), `peaks` and `skyline` (held spectrum behind the live one) and `contour` (rings whose shape follows the bands).
- **Four compact magenta styles** that stay right of the name on a full card: `scroll` (2px mirrored bars, the newest sound at the right edge, scrolling toward the name and fading out before it), `scope` (one glowing line of the change in loudness under a Hann window, pinned flat at both ends), `phase` (two sine waves 3.5 cycles across, the second a quarter cycle behind at 30% opacity; the voice sets their height and moves them, the sine shape is drawn) and `vu` (16 dashes lit left to right by the current loudness, the held peak in pink to white).
- **Vibrance and bloom:** every style runs through a finishing pass that lifts saturation and contrast and lays a soft, brighter bloom under the sharp drawing. `voicevisualizer.glow` picks its level: `auto` (the default) follows each player's frame rate, blooming while it's smooth, keeping only the saturation lift when it slows and turning off when it slows further; `high`, `low` and `off` fix it. s&box doesn't let scripts read the video settings, so the frame rate stands in for them.
- **Colours:** `voicevisualizer.color` keeps each style's own colours (`natural`, the default) or paints the whole visualizer in one colour: `magenta`, `cyan`, `gold`, `lime`, `crimson`, `violet` or `ice`.
- **Two card formats (`inline` and `full`):** `inline` matches Sandbox's old `230x38px` voice row with a `26px` Steam avatar, clipped name and a visualizer on the right; `full` is the same size with the avatar and name in the same place and the visualizer across the whole card under them, over a dark fade, so switching format never resizes or moves a card.
- **Spatial and phonetic reactivity:** softens distant voices and tilts stereo balance toward the speaker's direction, orders the viseme bands low to high (`ou/oh/aa` left, `kk/DD` middle, `CH/FF/TH/SS` right), lifts the bars with `Voice.LaughterScore`, holds falling peaks, animates card entry and fade with voice-reactive borders, and shows a breathing mic row while your push-to-talk is held before you speak.
- **Overhead world bars:** a transparent, distance-faded strip above talking remote players' heads in the active style, shown only while they speak and only with line of sight.
- **Settings without Superuser:** the host, or a Sandbox admin (an `admin` claim in a dedicated server's `config/users.json`), changes the style (from a dropdown) and format for everyone on the **Voice Visualizer** page in the spawn menu's Utilities tab, under Server. Other players don't see the page. The choice is saved to `voice-visualizer.json` in the host's data folder.
- **Superuser module:** when Superuser is installed it discovers `VoiceVisualizerSuperuserModule` automatically and takes over the settings, with presets, permissions, commands and a look per rank.

While the visualizer is on it hides the speaking glow on Sandbox's nameplates,
since its overhead bars take that place; turning the visualizer off, or
disabling its Superuser module, brings the glow back. s&box draws its own list
of who is talking and the microphone icon itself (the platform's voice overlay).
Scripts can't turn those off, so they still show in networked games; each player
can hide them in their own voice settings.

<br>

## Superuser module

With Superuser installed, the `voicevisualizer` module appears under **Modules**
and **Settings** without any manual registration. Staff can switch style or
format, toggle any immersion feature, load density presets (`compact`,
`standard`, `studio`), or preview the HUD without a microphone:

```console
/voicevis
/voicevis_style skyline
/voicevis_format full
/set voicevisualizer.style bars
/set voicevisualizer.position top-right
/set voicevisualizer.world_bars false
/preset load voicevisualizer studio
/voicevis_demo 10
/voicevis_toggle false
```

Each rank can have its own look. A rank's own value of the style, colour or
card format setting shows on its members' cards (and overhead bars) when they
talk; ranks without one use the server's. The host works each player's look out from their
ranks every two seconds and on join, so changing someone's rank changes their
card shortly after.

```console
/set voicevisualizer.style vu --rank admin
/set voicevisualizer.color gold --rank admin
/set voicevisualizer.format full --rank admin
/reset voicevisualizer.style --rank admin
```

The module's page under **Modules** has two sections above its settings.
**Preview** shows the card in the look of everyone or of one rank ("Preview
as"), driven by a built-in demo voice, or by Sandbox's recorded NPC voice
lines while the speaker button is on (only you hear them; the engine runs
lipsync only on voice chat, so the preview measures the recording's frequency
bands itself). **Ranks** has a row per rank with its style, colour and format,
"Everyone" until the rank gets its own; changing one updates the preview. This
block needs a Superuser version with module page blocks
(`SuperuserModulePanel`); older versions skip it and keep the rest of the
module working.

<br>

## Permissions and settings

- **`voicevisualizer.use`** (`player`, so everyone has it) — a visualizer card shows while you talk, and `/voicevis` shows the status. Deny it to a rank to hide its members' cards.
- **`voicevisualizer.manage`** (`admin`) — change the style (`/voicevis_style`) and format (`/voicevis_format`), toggle the HUD (`/voicevis_toggle`), run previews (`/voicevis_demo`) and see the ranks' looks on the module page. Setting values, for everyone or one rank, also needs Superuser's settings permission.
- **Display settings:** `voicevisualizer.enabled`, `voicevisualizer.style` (any of the 21 styles above), `voicevisualizer.color`, `voicevisualizer.format` (`inline`, `full`), `voicevisualizer.position`, `voicevisualizer.show_self`, `voicevisualizer.show_avatars`, `voicevisualizer.world_bars`, `voicevisualizer.glow`. Style, colour and format take rank values.
- **Waveform settings:** `voicevisualizer.columns`, `voicevisualizer.rows`, `voicevisualizer.sensitivity`, `voicevisualizer.scale`, `voicevisualizer.hold_seconds`, `voicevisualizer.peak_hold`.
- **Immersion settings:** `voicevisualizer.spatial`, `voicevisualizer.phonetic_visemes`, `voicevisualizer.laughter_shimmer`, `voicevisualizer.motion`, `voicevisualizer.mic_feedback`.

<br>

#### License

<sup>
Licensed under the <a href="LICENSE">MIT license</a>.
</sup>
