# Audio licenses

Every downloaded file in `Assets/Art/Audio/` is under **CC0 1.0 Universal (public domain dedication)**: commercial use in a paid app is allowed, and no attribution is required. Crediting Kenney (www.kenney.nl) is optional.

- License: [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) ([legal code](https://creativecommons.org/publicdomain/zero/1.0/legalcode))
- Downloaded 2026-12-11 from the OpenGameArt pages below (Ticket #53).
- `Licenses/` holds the license or readme files that came inside the Kenney packs.

## Sound effects (`Sfx/`)

| File | Event | Original file | Source page | Author | License |
|---|---|---|---|---|---|
| `rope_fire.mp3` | Rope fire | `phaserUp4.mp3` in `Digital_SFX_Set.zip` (Digital Audio) | https://opengameart.org/content/63-digital-sound-effects-lasers-phasers-space-etc (also https://kenney.nl/assets/digital-audio) | Kenney | CC0 1.0 |
| `pop_01.ogg` | Pop (variant 1) | `pop5.ogg` | https://opengameart.org/content/pop-sounds | cogitollc | CC0 1.0 |
| `pop_02.ogg` | Pop (variant 2) | `pop6.ogg` | https://opengameart.org/content/pop-sounds | cogitollc | CC0 1.0 |
| `pop_03.ogg` | Pop (variant 3) | `pop7.ogg` | https://opengameart.org/content/pop-sounds | cogitollc | CC0 1.0 |
| `split.ogg` | Split | `Audio/pluck_001.ogg` in `kenney_interfaceSounds.zip` (Interface Sounds) | https://opengameart.org/content/interface-sounds (also https://kenney.nl/assets/interface-sounds) | Kenney | CC0 1.0 |
| `player_hit.mp3` | Player hit | `phaserDown3.mp3` in `Digital_SFX_Set.zip` (Digital Audio) | https://opengameart.org/content/63-digital-sound-effects-lasers-phasers-space-etc | Kenney | CC0 1.0 |
| `level_cleared.ogg` | Level cleared | `OGG/jingles_PIZZA/jingles_PIZZA02.ogg` in `jingleSounds_Kenney.zip` (Music Jingles) | https://opengameart.org/content/85-short-music-jingles (also https://kenney.nl/assets/music-jingles) | Kenney | CC0 1.0 |
| `try_again.ogg` | Try again | `OGG/jingles_PIZZA/jingles_PIZZA01.ogg` in `jingleSounds_Kenney.zip` (Music Jingles) | https://opengameart.org/content/85-short-music-jingles | Kenney | CC0 1.0 |
| `ui_tap.ogg` | UI tap | `Audio/click_001.ogg` in `kenney_interfaceSounds.zip` (Interface Sounds) | https://opengameart.org/content/interface-sounds | Kenney | CC0 1.0 |

### Made in-house

| File | Event | How it is made | Author | License |
|---|---|---|---|---|
| `star_chime_1.ogg` | Star chime, slot 1 (C6) | Synthesized by `tools/audio/star_chime.py` (Python standard library, encoded with ffmpeg libvorbis q6); no samples, nothing downloaded. Ticket #171 | Bubbling Bubble project | Original work, owned by the project; no attribution needed |
| `star_chime_2.ogg` | Star chime, slot 2 (E6) | Same script | Bubbling Bubble project | Original work, owned by the project |
| `star_chime_3.ogg` | Star chime, slot 3 (G6) | Same script | Bubbling Bubble project | Original work, owned by the project |

Rebuild them with `python tools/audio/star_chime.py`; the script overwrites the three files in place.

## Music (`Music/`)

| File | Use | Original file | Source page | Author | License |
|---|---|---|---|---|---|
| `music_map.ogg` | Planet map track (loop) | `HappyClappyLoop.wav`, converted to OGG Vorbis (q8) with ffmpeg, otherwise unchanged | https://opengameart.org/content/happy-clappy-loop | OwlishMedia | CC0 1.0 |
| `music_level.ogg` | Level track, Grass (loop) | `flowerbed_fields.ogg`, unchanged | https://opengameart.org/content/flowerbed-fields-loop | Zane Little Music | CC0 1.0 |
