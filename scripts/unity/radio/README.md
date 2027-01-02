# The team radio's voices

Everything the engineers and the driver say was made here beforehand and is shipped with the game as sound files. Nothing is
generated or sent anywhere while you play. All the voices are invented; nobody's real voice was copied.

- `Runtime/Resources/RL_Radio/lines.txt`: every message, in every engineer's own words (the game shows the captions from it too).
  `names.txt`: what the engineer can call you.
- `script.py` works out the pieces each voice has to say. `make.py` makes them:
  1. `python make.py VOICE …`: the acted lines, with Chatterbox Turbo (Resemble AI, MIT). Each clip is listened back to with
     Whisper base.en (MIT) and made again if a word is wrong. About 9 s each on two processor cores; it can be stopped and run again.
  2. `python make.py parts VOICE …`: numbers, names and tyres, with Kokoro (Apache 2.0), from the same voice.
  3. `python make.py pack`: makes them sound like a radio, beeps the words in `beeps.py`, and writes `VOICE.ogg` and `VOICE_list.txt`.
- Each voice starts as a Kokoro voice reading a few sentences (`ref_VOICE.wav`), and the stronger, slower Chatterbox acts each mood once
  (`mood/VOICE_MOOD.wav`: urgent, happy, angry, joke). The clips copy those.
- Made so far: `calma`, `frienda`, `stricta`, `jokera` (engineers) and `drivera`. The second of each (`calmb` …, `driverb`, a woman
  driver) is in `script.py` but not made yet. When `driverb_list.txt` is there, Settings shows the choice.

Changed or added a line? Run 1 and 3 again: only what's new gets made. `racelogic/RadioTest.cs` with `LISTS=` the RL_Radio folder
runs whole races and says if anything has no sound.
