# psarc2gp

Practise Rocksmith custom songs and Songsterr tabs with standard notation and tab that follow the
original recording.

### ▶ [Open the web app, tab2gp: dmb1107.github.io/psarc2gp](https://dmb1107.github.io/psarc2gp/)

Free, and nothing to install. Your files never leave your computer: songs are converted inside the page and
kept in your browser. (For a Songsterr song, only the YouTube video's ID goes out, to the service that
fetches its audio; see [Songs from Songsterr](#songs-from-songsterr).)

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/player-dark.png">
  <img alt="The player: bass notation and tab of a demo song, bars 5 and 6 selected and looping, the cursor in bar 5, the recording playing at 100 % speed" src="docs/images/player-light.png">
</picture>

## What it's for

Rocksmith custom songs (CDLC: `.psarc` files shared on [CustomsForge](https://ignition4.customsforge.com/))
cover thousands of songs, each with a note-for-note chart of the guitar and bass parts timed against the
original recording. Rocksmith shows them as a scrolling note highway. psarc2gp turns them into what many
players learn from instead: **standard notation and tab that scroll with the real recording**, in the
browser or in Guitar Pro.

With a converted song you can:

- follow the bass or guitar part while the band plays, with a cursor on the note being played
- loop a passage you're stuck on and slow it down; the recording keeps its pitch
- switch to a synthesized instrument to hear just that part
- open it in Guitar Pro 8 to fix the chart, simplify a passage or add fingering, and keep practising there

Each song becomes a Guitar Pro 8 file (`.gp`) with:

- notation and tab for every arrangement in the chart: lead, rhythm, bass, alternates, bonus parts
- the original recording as the audio track, decoded from Rocksmith's Wwise format (built-in port of
  ww2ogg, no extra tools)
- **a sync point on every beat**, so the score never drifts from the recording; nothing to line up by hand
- Guitar Pro's own RSE sounds for the instruments, which play in time with the recording and start muted,
  so you hear just the song until you unmute a part

[Songsterr](https://www.songsterr.com/) has tabs for many more songs, most of them with a YouTube video
whose bars Songsterr has timed. psarc2gp turns a Songsterr song into the same kind of file: its guitar,
bass and drum tracks as notation (and tab), the video's audio as the recording, and **a sync point on every
played bar** from Songsterr's own timings. A bookmark you click on the Songsterr page hands the song to
the web app.

Three ways to use it:

| | |
|---|---|
| **[Web app](#the-web-app)**, any computer with a browser | convert in the page, keep a library, practise in the built-in player |
| **[Windows + Guitar Pro 8](#guitar-pro-8-on-windows)** | right-click `.psarc` files → *Send to* → `.gp` files next to them; optional preview in Explorer |
| **[Command line](#command-line)**, any OS with Node.js | `node bin/psarc2gp.js song.psarc` (or a saved Songsterr song, `song.json`) |

## The web app

1. Find songs on [CustomsForge Ignition](https://ignition4.customsforge.com/) and download their `.psarc`
   files.
2. Open **<https://dmb1107.github.io/psarc2gp/>** and drop the files, or a whole folder, on the page.
   Each song takes a few seconds.
3. Click a song to practise it.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/library-dark.png">
  <img alt="The library page: a drop zone for .psarc files with a link to CustomsForge Ignition, and five converted songs with their length, download and remove buttons" src="docs/images/library-light.png">
</picture>

- **Convert:** drop `.psarc` files or a folder on the page, or use *Choose files* / *Choose a folder*.
  Conversion runs inside the page (in a background worker); nothing is uploaded. Each song is added to the
  library; a song already there is kept unless you click *Replace it*. Existing `.gp` files can be added too.
- **Library:** search, sort (recently played, added, artist, title), download the `.gp`, remove.
  Songs stay in that browser on that computer (in its IndexedDB storage); clearing the site's data in the
  browser deletes them, so download the files you want to keep.
- **Player:** notation + tab of one track at a time (tabs at the top) with the cursor following the
  recording. *Recording / Synth* switches between the original recording and alphaTab's synthesizer
  (with *Only this track* on, just the part on screen), keeping your place. *Speed* goes from 25 % to
  150 % (the recording keeps its pitch). Drag across the score to select a passage, then *Loop* repeats
  it; with nothing selected, Loop repeats the song. Space plays and pauses. Light and dark themes.
- The synthesizer plays at the score's written tempo, which can differ slightly from the recording's,
  and it can't play together with the recording (an alphaTab limit). Guitar Pro can mix both.

### Songs from Songsterr

Set up once, on the web app's **Setup and help** page:

1. **The shared audio key (optional).** The audio of a Songsterr video comes from a YouTube-to-MP3
   conversion service, through one key shared by a few friends and locked with a password. Whoever runs
   your copy of the app gives you the password, or an invite link that enters it for you. Without it,
   everything still works: you give the app your own MP3 or M4A of the video instead.
2. **The bookmark.** Drag the *Open in tab2gp* button to your bookmarks bar (tried in Chrome and
   Firefox). After unlocking the key, drag it again: then it carries the password, so the app never has
   to ask.

Then open a song on songsterr.com, wait for its tab to load and click the bookmark. The web app opens
with the song: pick the tracks (all of them are preselected), the video (only videos whose timings
fit this version of the tab are offered, Songsterr's own first) and the recording (*fetch the video's
audio for me*, *my own audio file* or *none*). It converts like a `.psarc` and lands in the same library,
as `Artist - Title.gp`, the same name as a `.psarc` of the song (so the app offers to replace one with
the other). Guitar Pro's *Score information* names the Songsterr page and the
YouTube video.

- The bookmark reads only what the Songsterr page has already loaded (the song's details and the videos'
  timings) and hands it to your tab2gp tab, which fetches the tracks' tabs from Songsterr's file server;
  it never reads your Songsterr account. If the handover
  fails, its panel offers *Save the song as a file*: drop that `.json` on the app, or give it to the
  command line.
- Sync is per bar, not per beat: Songsterr times bars, not beats. A video Songsterr timed for another
  version of the tab doesn't fit and isn't offered; it's never stretched to fit. If no video fits, the
  tab still converts, without a recording. Songsterr's sync stops at the last note, so when a tab ends
  in bars of rests on every track, those bars are left out of the file and its videos fit. When the
  recording goes on after the tab's last bar, rest bars are added until it ends, so it plays to the end.
- Drum tracks become Guitar Pro drum notation with its RSE drum kit. Vocal tracks become a notation staff
  with the lyrics under the notes, kept silent (unmute one in Guitar Pro to hear the melody on a clarinet).
  Every track is ticked by default: untick the ones you don't want.
- The bookmark doesn't work in Safari (Songsterr's own page refused to load there in testing).

### Browsers

It works in current Chrome, Edge and Firefox. Safari needs version 18.4 or later (macOS 15.4 / iOS 18.4)
to play the recording (Ogg Vorbis); older Safari shows the score but stays silent, so use Chrome there.

## Guitar Pro 8 on Windows

### Install

1. Install [Node.js](https://nodejs.org) 20 or newer (the LTS installer is fine).
2. Put this folder somewhere permanent, e.g. `C:\Tools\psarc2gp`.
3. Double-click `windows\install.cmd`. It installs the one dependency and adds two entries to the
   **Send to** menu. `windows\uninstall.cmd` removes them. The entries run Node.js from where it is
   installed now; if you move this folder or reinstall Node.js somewhere else, run `install.cmd` again.

### Use

Select one or more `.psarc` files (or a folder of them), right-click, **Send to → Guitar Pro (synced)**.
On Windows 11 the Send to menu is under **Show more options** (or press Shift+F10).
A folder converts the `.psarc` files directly inside it, not those in subfolders. Windows hands over at
most about 32,000 characters of file names (a few hundred files); for more, send their folder.
A window shows the progress and closes 10 seconds after it's done; if a file failed, it stays open until
you press a key.

`Artist - Title.gp` is written next to each `.psarc`. If that file already exists it is left alone, so
edits you made in Guitar Pro are never overwritten; use **Guitar Pro (synced, overwrite)** to regenerate.

To put every `.gp` into one folder instead (a Google Drive folder, say), install with that folder from a
terminal: `C:\Tools\psarc2gp\windows\install.cmd "G:\My Drive\Guitar Pro"`. Running `install.cmd`
without a folder goes back to writing next to each `.psarc`. In one folder, a second chart of the same
song is skipped like any existing file.

### In Guitar Pro

- The recording is the **Audio Track**; it has its own volume, mute and solo next to the instrument
  tracks. The instrument tracks start **muted**: unmute the bass (or any) track to hear its synth along with
  the recording, or mute the recording to hear the synth alone.
- Instrument tracks use **RSE** sounds (Guitar Pro's Realistic Sound Engine, its built-in sampled
  instruments). RSE plays inside Guitar Pro's audio engine together with the audio track, so the two stay
  in time. Tracks set to MIDI play through your computer's MIDI synth instead (on Windows usually the
  Microsoft GS Wavetable Synth), which adds its own delay and sounds late against the recording. If you
  change a track's sound, pick an RSE one. Guitar sounds are chosen from the chart's Rocksmith tones
  (clean, overdrive, distortion, acoustic).
- Slow down with **relative speed (%)**, not a fixed tempo; Guitar Pro disables the audio track in
  fixed-tempo mode.
- The audio always plays straight through, so don't fold sections into repeat signs.
- The cursor may look a little ahead of the sound. That is the audio output latency of your sound
  device, not the file; the synth and the recording stay together.

### Preview in Explorer (optional)

With Explorer's preview pane open (**View → Preview pane**, or Alt+P), selecting a `.gp` file shows its
score and starts playing the recording, with a cursor that follows along, without opening Guitar Pro.
Pick a track at the top (it starts on a bass part, then remembers your pick); Space pauses and plays.
It follows Windows' light or dark mode and works for any Guitar Pro 7/8 file; files without a recording
play through alphaTab's synthesizer. A preview doesn't change the file's *Date accessed*.

To install it, install the .NET SDK once (`winget install Microsoft.DotNet.SDK.10`), then double-click
`windows\install-preview.cmd`. It builds the add-in and registers it; Windows asks for admin rights once.
`windows\uninstall-preview.cmd` removes it. If you move the psarc2gp folder, run the installer again.

### Song in your Discord status (optional)

While Guitar Pro 8 is open, Discord shows *Playing Guitar Pro 8* with the song and artist on your profile
card. They come from Guitar Pro's window title ("Artist - Title - Guitar Pro 8"), which psarc2gp's file
names fill in. The status clears as soon as Guitar Pro closes, when you lock the PC and just before it
sleeps (including Away Mode, where the screen goes dark but the PC keeps running); it comes back when
you unlock or wake it. Discord also drops it if the helper stops. While Guitar Pro is closed, the helper only checks every 5 seconds whether it has started, using
about 16 MB of memory and no measurable CPU, so it doesn't slow down games.

To install it, install the .NET SDK once (`winget install Microsoft.DotNet.SDK.10`), then double-click
`windows\install-discord.cmd`. It builds the helper, starts it, and adds it to your Startup folder; it
needs no admin rights. In Discord, **User Settings → Activity Privacy → Share my activity** must be on,
and Guitar Pro shouldn't also be listed under **Registered Games**. `windows\uninstall-discord.cmd`
removes it. It uses a Discord application named "Guitar Pro 8"; to use your own, create one at
discord.com/developers/applications and run `windows\install-discord.cmd -AppId <Application ID>`.

## Command line

Any OS with [Node.js](https://nodejs.org) 20 or newer: run `npm install` once in this folder, then

```
node bin/psarc2gp.js [options] <file.psarc | folder | songsterr-song.json> ...

  -f, --force       overwrite an existing .gp
  -o, --out <dir>   write .gp files into this folder
  -r, --recursive   also look in subfolders
      --no-audio    don't embed the recording
      --no-mute     leave the instrument tracks unmuted
      --midi        General MIDI sounds instead of RSE (these lag the recording in Guitar Pro)
      --atex        also write the intermediate alphaTex (.atex) for debugging
      --pause       keep the console window open when done (used by the Send To entries)
  -q, --quiet       only print errors

Songsterr songs (.json saved by the bookmark's "Save the song as a file"):
      --audio <file>        the video's audio as MP3 or M4A; without it the audio is fetched, which
                            needs the shared key's password (asked for, or PSARC2GP_PASSWORD)
      --no-audio            convert the tab without a recording or sync points
      --video <which>       default | backing | solo | playthrough | alternative | <YouTube video id>
      --list-videos         list the song's videos and whether each fits the tab, then stop
      --tracks <i,j,...>    tracks to convert (default: every guitar and bass track; drums by number)
      --nudge <ms>          shift the recording for this song: positive when it sounds late
      --audio-provider <id> fetch the audio only from this provider
```

A Songsterr song becomes `Artist - Title.gp`, like a `.psarc`, and an existing file is skipped. Folders are only searched for `.psarc` files, so
saved songs are converted only when named.

## How it works

```
.psarc ─┬─ table of contents (AES-256-CFB) ─ zlib blocks ─ files
        ├─ arrangements (.sng, AES-256-CTR + zlib) ─ beat grid, notes at max difficulty, chords, techniques
        │     └─ notation: bars from the beat grid, each beat snapped to the best grid
        │        (16ths, 8th/16th triplets, 32nds, 64ths), durations from sustains → alphaTex
        ├─ audio (.wem, Wwise Vorbis) ─ ww2ogg port ─ Ogg Vorbis with correct granule positions
        └─ alphaTab: alphaTex + audio + per-beat sync points → Guitar Pro 7/8 file
```

A Songsterr song takes another path into the same last step:

```
Songsterr page ─ bookmark ─ song, video timings, CDN address ─► web app (or a saved .json for the CLI)
        ├─ tab JSON per track (Songsterr's CDN) ─ bars, repeats, rational durations, techniques → alphaTex
        ├─ the chosen video's timings ─ one per played bar (repeats expanded, in alphaTab's play order)
        ├─ the video's audio ─ conversion service (shared key) or your own MP3/M4A, embedded as is
        └─ alphaTab: alphaTex + audio + per-bar sync points → .gp, sync points renumbered by played bar
```

The same code runs in Node.js (command line, Send To) and in the browser (the web app), which is a set
of static files: nothing runs on a server.

Rocksmith charts store notes as timestamps, not rhythms. Each beat gets the grid (16ths, 8th or 16th
triplets, 32nds, 64ths) with the lowest timing error plus a small readability cost, so plain 16ths win
unless a finer grid clearly fits better. On the six test songs, 95 % of notes on every track land within
1 ms of their Rocksmith time; the worst cases (about 40 ms) are main notes right after grace notes in
loosely charted runs. Against ToneLib's notation of the same charts, 96–100 % of note onsets agree.

### Notation choices (where it intentionally differs from ToneLib)

- **Notes the chart gives no length** (most guitar chords, many bass notes) fill to the next note but stop
  at the bar line. In Rocksmith no sustain means a short hit, and this avoids guessed ties across bars.
  Notes the chart *does* sustain are held as charted, through to the next note if they end within a beat of it.
- **Linked notes** (Rocksmith "link next", e.g. a held note ending in a slide) are written as ties,
  not re-picked notes.
- **Quick slides and hammer-ons into a note** become grace notes: on the beat if the grace is on the
  grid, before the beat if the main note is.
- **Triplet beats** use one note value per beat with ties, so tuplet groups are always complete.
- **Count-in:** charts that start well into the recording get rest bars in front so the intro plays.

### What gets converted

| Rocksmith | Guitar Pro |
|---|---|
| notes, chords (with names when the chord changes), double stops | notes / chords |
| sustain, linked notes | durations, ties |
| hammer-on / pull-off | hammer/pull slur from the origin note |
| slide to a fret, unpitched slide | shift / legato slide, slide out up/down |
| quick slide or hammer into a note | on-beat grace note |
| bend (with release / prebend) | bend |
| vibrato, palm mute, muted notes, harmonics, pinch harmonics, accents | same |
| tap, slap, pop, tremolo picking | same |
| tunings incl. drop/E♭ and extended-range charts (cent offset −1200) | real tuning (e.g. B-E-A-D, 6-string bass) |
| sections, time signatures (incl. odd meters), tempo | sections, time signatures, tempo marks |
| intro audio before the first charted beat | rest bars at the start |
| amp tones (clean / overdrive / distortion / acoustic) | RSE instrument sound per track |

Not converted (yet): lyrics/vocals, fingering, strum direction, let-ring, tone changes. Capo charts
convert but haven't been checked against a real capo chart. Mac (`_m.psarc`) files are supported but
untested.

From Songsterr, the tab's notation is taken as written (it already has rhythms): time signatures, tempo
changes, sections, repeats and alternate endings, pickup bars, triplet feel, ties, slides, hammer-ons and
pull-offs, bends, vibrato, palm mutes, let ring, dead and ghost notes, accents, staccato, harmonics, grace
notes, tremolo bar, wah, strokes, and the tuning and key. Drum tracks become a percussion staff (each
Songsterr drum note is a Guitar Pro drum articulation already: kick, snare, rim shot, hi-hat closed,
half-open and open, toms, crashes, ride, …) with accents and ghost notes. Vocal tracks become a
notation-only staff (no tab; a man's range in the treble clef with the 8 below) with the tab's lyrics under
the notes, placed as Songsterr shows them; Guitar Pro has no voice sound, so they play on its clarinet, and
they're written muted even without a recording. Not yet: D.S./D.C./coda jumps (a tab with one stops with a message; none has turned up yet).

## Development

Project background, requirements and decisions: [docs/PRODUCT.md](docs/PRODUCT.md). Current state,
verification and next steps: [docs/HANDOFF.md](docs/HANDOFF.md).

```
npm install
npm test                       # unit tests; plus integration tests if ./.samples has .psarc files
node tools/verify.js a.psarc   # bar completeness, every note present, onset error vs Rocksmith times
node tools/verify-songsterr.js song.json   # Songsterr: bars, every note, sync layout, video vs tab tempo
node tools/encrypt-secrets.js  # write web/songsterr-secrets.json (the shared audio key, one password)
node tools/sweep.js folder     # the same checks on every .psarc in a folder, converted in memory
node tools/snapshot.js a.json folder   # fingerprint the output; --compare a.json b.json after a change
node tools/compare-tonelib.js a.psarc a.song   # notation vs a ToneLib export of the same chart
node tools/inspect.js a.psarc  # what's inside
node tools/tex.js a.psarc out.atex   # the generated alphaTex
node tools/wem2ogg.js a.psarc out.ogg
node tools/roundtrip.js out.gp # re-open a .gp and report tracks, bars, sync points, audio
node tools/render-check.cjs out.gp --png shots/   # render every track in headless Chromium (needs Playwright)
npm run web                    # serve the project at http://localhost:8765/ (web app at /web/)
npm run build:web              # static site in dist/site
node tools/screenshots.js .samples/*.psarc   # retake the README screenshots (headless Chrome)
```

Charts, Songsterr tabs and audio are copyrighted, so none are in the repo; saved Songsterr songs for the
tests go in `.samples/songsterr/`. For the integration tests, put `.psarc` files (and
optionally ToneLib `.song` exports with the same base name) in `.samples/`, or set `PSARC2GP_SAMPLES`.
The README's player screenshot shows a short demo song written in `tools/screenshots.js` for that
purpose; the library screenshot lists the songs you pass it.

**The web app** is a static site: `npm run build:web` writes it to `dist/site` (about 6 MB), ready for any
static host. `.github/workflows/pages.yml` runs the tests, builds the site and publishes it on GitHub
Pages on every push to `main` (one-time setup in the repository: *Settings → Pages → Build and
deployment → Source: GitHub Actions*). Every path in the site is relative, so it works from a subfolder
such as `/psarc2gp/`; Pages is case-sensitive, so file names must match exactly.

```
bin/psarc2gp.js          command line
src/convert.js           psarc → .gp (runs in Node and in browsers)
src/rocksmith/           PSARC archive, SNG arrangements, song loader
src/audio/               Wwise → Ogg (ww2ogg port), Ogg page writer, packed codebooks
src/notation/            timeline (bars, meters, sync), arrangement (quantizing, techniques), score
src/songsterr/           Songsterr song → .gp: bundle, score (alphaTex), sync (points → played bars),
                         audio/ (swappable providers, duration without a decoder), secrets (the key file)
src/gp/                  RSE sounds patched into the .gp, sync points in GP8's layout, minimal zip rewrite
src/lib/                 byte helpers, AES (CTR, CFB) and inflate in plain JavaScript
web/                     the web app: page, conversion worker, library (IndexedDB), player, Songsterr
                         page and bookmark, songsterr-secrets.json (encrypted)
windows/                 Send To installer (the entries start node.exe directly)
windows/preview/         Explorer preview pane add-in (C#, WebView2) and the page it shows (web/)
windows/discord/         Discord status helper (C#, Rich Presence over Discord's local pipe)
tools/                   verification and debugging helpers
docs/images/             README screenshots (tools/screenshots.js)
```

## Credits and licenses

- [ww2ogg](https://github.com/hcs64/ww2ogg) by Adam Gashlin (BSD): `src/audio/ww2ogg.js` is a port, and
  `packed_codebooks_aoTuV_603.bin` comes from it. See `src/audio/LICENSE-ww2ogg.txt`.
- [alphaTab](https://github.com/CoderLine/alphaTab) (MPL-2.0) builds and writes the Guitar Pro file.
- The archive keys are the public Rocksmith 2014 keys used by the community CDLC tools.
- The web app and the Explorer preview play with alphaTab's player and its Sonivox sound font
  (Apache-2.0), and draw with the Bravura music font (SIL OFL); `npm run build:web` includes their
  licence files.
- The Explorer preview uses Microsoft Edge WebView2 (its SDK is restored from NuGet when the add-in is
  built) and shows the score with alphaTab.

Convert only songs you have the right to use, for your own practice. Saving Songsterr tabs and YouTube
audio may go against those sites' terms; nothing of theirs is stored by this project or its site.
