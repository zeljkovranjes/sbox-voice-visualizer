Voice Visualizer
================

<img src="Assets/ui/branding/voice-visualizer-mark.svg" alt="Voice Visualizer" width="96" align="right">

[<img alt="github" src="https://img.shields.io/badge/github-zeljkovranjes/sbox--voice--visualizer-8da0cb?style=for-the-badge&labelColor=555555&logo=github" height="20">](https://github.com/zeljkovranjes/sbox-voice-visualizer)

Voice Visualizer is a voice HUD addon for s&box's [Sandbox], by chomnr. When
players talk, it shows each speaker in a dark card with a live waveform in one
of two styles — a mirrored halftone dot-matrix or bottom-aligned spectrum bars
— and an optional compact overhead bar above visible speakers in the world. It
runs on its own, and registers automatically as a module when [Superuser] is
installed.

[Sandbox]: https://sbox.game/facepunch/sandbox
[Superuser]: https://github.com/zeljkovranjes/sbox-superuser

```console
$ dotnet run --project Tools/VoiceVisualizerTests
```

<br>

## Features

- **Two visualizer styles (`halftone` and `bars`):** `halftone` renders a vertically mirrored circle grid coloured across a hot-pink to aqua spectrum driven by a real-time scrolling loudness and transient waveform (zero synthetic sine waves and no idle dots); `bars` acts as a band-isolated 14-viseme spectrum EQ (cyan through yellow to crimson, sitting flush at the bottom with floating peak-hold caps and no idle bar stubs) so individual bars jump for vowels, stops, and sibilants independently.
- **Two card formats (`inline` and `stacked`):** `inline` matches Sandbox's `230x38px` voice row with a `26px` Steam avatar, clipped name, and right-aligned visualizer well; `stacked` keeps the `230px` column width, places an `18px` avatar and name strip at the top, and gives the visualizer the full width of the card underneath.
- **Spatial and phonetic reactivity:** softens distant voices and tilts stereo balance toward the speaker's direction, maps all 14 active `Voice.Visemes` bands low-to-high (`ou/oh/aa` left, `kk/DD` middle, `CH/FF/TH/SS` right), adds shimmer on `Voice.LaughterScore`, holds falling column peaks, animates card entry and decay fade with voice-reactive borders, and keeps a breathing centerline pulse while your local push-to-talk mic is open.
- **Diegetic overhead world bars:** floats a transparent, distance-faded, line-of-sight visualizer strip above talking remote players' heads using the active style — completely invisible when nobody is speaking.
- **Default HUD replacement:** hides Sandbox's built-in voice list while enabled, stacks in the same bottom-right slot above vitals, respects HUD visibility and `SandboxVoice` mutes, and restores the default list if disabled.
- **Standalone or Superuser module:** works without Superuser using defaults; when Superuser is present, Superuser discovers `VoiceVisualizerSuperuserModule` automatically and exposes its settings, presets, permissions, and commands.

<br>

## Superuser module

With Superuser installed, the `voicevisualizer` module appears under **Modules**
and **Settings** without any manual registration. Staff can switch style or
format, toggle any immersion feature, load density presets (`compact`,
`standard`, `studio`), or preview the HUD without a microphone:

```console
/voicevis
/set voicevisualizer.style bars
/set voicevisualizer.format stacked
/set voicevisualizer.position top-right
/set voicevisualizer.world_bars false
/preset load voicevisualizer studio
/voicevis_demo 10
/voicevis_toggle false
```

<br>

## Permissions and settings

- **`voicevisualizer.use`** (`player`) — inspect status with `/voicevis`.
- **`voicevisualizer.manage`** (`admin`) — toggle the HUD (`/voicevis_toggle`) and run synthetic previews (`/voicevis_demo`).
- **Display settings:** `voicevisualizer.enabled`, `voicevisualizer.replace_default`, `voicevisualizer.style` (`halftone`, `bars`), `voicevisualizer.format` (`inline`, `stacked`), `voicevisualizer.position`, `voicevisualizer.show_self`, `voicevisualizer.show_avatars`, `voicevisualizer.world_bars`.
- **Waveform settings:** `voicevisualizer.columns`, `voicevisualizer.rows`, `voicevisualizer.sensitivity`, `voicevisualizer.scale`, `voicevisualizer.hold_seconds`, `voicevisualizer.peak_hold`.
- **Immersion settings:** `voicevisualizer.spatial`, `voicevisualizer.phonetic_visemes`, `voicevisualizer.laughter_shimmer`, `voicevisualizer.motion`, `voicevisualizer.mic_feedback`.

<br>

#### License

<sup>
Licensed under the <a href="LICENSE">MIT license</a>.
</sup>
