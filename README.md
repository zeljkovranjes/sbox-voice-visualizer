Voice Visualizer
================

<img src="Assets/ui/branding/voice-visualizer-mark.svg" alt="Voice Visualizer" width="96" align="right">

[<img alt="github" src="https://img.shields.io/badge/github-zeljkovranjes/sbox--voice--visualizer-8da0cb?style=for-the-badge&labelColor=555555&logo=github" height="20">](https://github.com/zeljkovranjes/sbox-voice-visualizer)

Voice Visualizer is a voice HUD addon for s&box's [Sandbox], by chomnr. When
players talk, it shows each speaker in a dark card with a symmetrical halftone
dot-matrix waveform coloured across a hot-pink to aqua spectrum. It runs on its
own, and registers automatically as a module when [Superuser] is installed.

[Sandbox]: https://sbox.game/facepunch/sandbox
[Superuser]: https://github.com/zeljkovranjes/sbox-superuser

```console
$ dotnet run --project Tools/VoiceVisualizerTests
```

<br>

## Features

- **Halftone dot-matrix waveform:** renders a vertically mirrored grid of circles per speaker whose outer tip dots taper down with column energy, driven by live voice amplitude and lipsync visemes.
- **Sandbox dimensions, Superuser styling:** matches Sandbox's `230x38px` voice row with a `26px` Steam avatar and clipped name on Superuser's `#121316` dark surface and `#0c0d10` visualizer well.
- **Default HUD replacement:** hides Sandbox's built-in voice list while enabled, stacks in the same bottom-right slot above vitals, respects HUD visibility and `SandboxVoice` mutes, and restores the default list if disabled.
- **Standalone or Superuser module:** works without Superuser using defaults; when Superuser is present, Superuser discovers `VoiceVisualizerSuperuserModule` automatically and exposes its settings, presets, permissions, and commands.

<br>

## Superuser module

With Superuser installed, the `voicevisualizer` module appears under **Modules**
and **Settings** without any manual registration. Staff can tune corner
placement, dot density, sensitivity, scale, and presets (`compact`, `standard`,
`studio`), or test the look without a microphone:

```console
/voicevis
/set voicevisualizer.position top-right
/set voicevisualizer.sensitivity 1.8
/preset load voicevisualizer studio
/voicevis_demo 10
/voicevis_toggle false
```

<br>

## Permissions and settings

- **`voicevisualizer.use`** (`player`) — inspect status with `/voicevis`.
- **`voicevisualizer.manage`** (`admin`) — toggle the HUD (`/voicevis_toggle`) and run synthetic previews (`/voicevis_demo`).
- **Display settings:** `voicevisualizer.enabled`, `voicevisualizer.replace_default`, `voicevisualizer.position`, `voicevisualizer.show_self`, `voicevisualizer.show_avatars`.
- **Waveform settings:** `voicevisualizer.columns`, `voicevisualizer.rows`, `voicevisualizer.sensitivity`, `voicevisualizer.scale`, `voicevisualizer.hold_seconds`.

<br>

#### License

<sup>
Licensed under the <a href="LICENSE">MIT license</a>.
</sup>
