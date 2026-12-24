Voice Visualizer
================

<img src="Assets/ui/branding/voice-visualizer-mark.svg" alt="Voice Visualizer" width="96" align="right">

[<img alt="github" src="https://img.shields.io/badge/github-zeljkovranjes/sbox--voice--visualizer-8da0cb?style=for-the-badge&labelColor=555555&logo=github" height="20">](https://github.com/zeljkovranjes/sbox-voice-visualizer)

Voice Visualizer is a voice HUD addon for s&box's [Sandbox], by chomnr. When
players talk, it shows each speaker in a dark card that draws their voice live
in one of 21 styles, and a small strip over the heads of those in view. It runs
on its own, also on dedicated servers. With [Superuser] installed, players and
ranks can have a style and colour of their own.

[Sandbox]: https://sbox.game/facepunch/sandbox
[Superuser]: https://github.com/zeljkovranjes/sbox-superuser

```console
$ dotnet run --project Tools/VoiceVisualizerTests
```

<br>

## Choosing the style

Hold **C** in Sandbox and click **VOICE**, the grey tile in the row of addon
tiles at the top left. It opens a list of all styles; pick one and everyone on
the server sees it at once. Only the server's owner can pick, and the server
checks that itself. Others see which style is on.

Who the owner is:

- In a game you host, you.
- On a dedicated server with Superuser, its owners.
- On a dedicated server without Superuser, players with Sandbox's `admin` claim in the server's `config/users.json`.

Owners also find the card format, an off switch and a sample voice in the spawn
menu under **Utilities**, **Server**, **Voice Visualizer**. The server keeps the
choices in `voice-visualizer.json`.

<br>

## Styles

A silent speaker draws nothing in any style.

- **From the last second of loudness, newest sound on the left:** `halftone` (rainbow dots), `ember` (orange dots), `led` (a solid core with segments stacked on it), `glow` (mirrored bars with teal spikes), `needles` (two-tone spikes), `ribbon` (a violet ribbon in a crimson wave), `bloom` (a crimson wave around a violet lens), `dots` (rows of dots lifted by the voice) and `helix` (how the voice swings around its own average, repeated from cyan to pink).
- **From the engine's 14 lipsync bands, vowels on the left and hisses on the right:** `bars`, `strings`, `lens`, `hills`, `peaks`, `skyline` and `contour`. `tide` draws the loudness above its centre line and the bands below. A voice the engine gives no lipsync for shows its loudness instead.
- **Compact, right of the name on a full card:** `scroll` (thin bars moving toward the name), `scope` (one glowing line), `phase` (two waves; the voice sets their height and moves them) and `vu` (16 dashes).

The visualizer listens the way ears do. It learns each speaker's background noise
and draws nothing for it, fits quiet and loud voices to the card, and still draws
a whisper smaller than a shout.

Cards come in two formats of the same size: `inline`, with the drawing beside the
name, and `full`, with it across the whole card.

<br>

## With Superuser

The visualizer shows up in Superuser under **Modules** and starts off. An owner
turns it on there. Its page has:

- **Own looks:** give a rank or a player their own style and colour, a named one or any `#hex`. One searchable list holds the ranks, then the players who have a look, then everyone else online; a card beside the controls plays the look with a sample voice. A player's own look wins over their rank's.
- **Bars over heads:** the first setting. Turn it off to leave only the cards in the corner.
- **More settings:** the screen corner, own card, avatars, card size, sensitivity, bloom and a few more.

```console
/voicevis
/voicevis_style skyline
/voicevis_format full
/voicevis_toggle false
/voicevis_demo 10
/voicevis_player bob bars #ff8800
/voicevis_player bob default
```

- **`voicevisualizer.manage`** is needed for own looks and all commands but `/voicevis`. Only owners have it until they give it to a rank. The list in the C menu stays with owners.
- **Settings** such as bars over heads follow Superuser's own settings permission, which admins have.
- **`voicevisualizer.use`** shows a player's card when they talk. Everyone has it; take it from a rank to hide theirs.

This needs Superuser 0.1.20 or newer. Without Superuser, s&box skips the
visualizer's Superuser files, says so in the console, and runs the rest.

<br>

## s&box's own list of speakers

s&box draws a list of who is talking over every game, and addons can't turn it
off. To show only this visualizer:

- **On a dedicated server:** in the server's copy of Sandbox, set `"VoiceChatShowSpeakers": false` in `addons/sandbox/ProjectSettings/Platform.config` and start the server with that copy (`+game addons/sandbox/sandbox.sbproj`). Every player who joins gets the setting.
- **Anywhere else:** each player can turn the speaker list off in their own s&box voice settings.

The visualizer hides the glow Sandbox puts on a talking player's nameplate, and
brings it back when it is turned off.

<br>

#### License

<sup>
Licensed under the <a href="LICENSE">MIT license</a>.
</sup>
