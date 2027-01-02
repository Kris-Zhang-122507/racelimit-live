# RaceLimit for Unity

The racing game, moving from the web (three.js) to Unity 6 with URP. Built for Unity **6000.6.6f1**.

## First time
1. Pull the repo (GitHub Desktop: Fetch origin → Pull).
2. Unity Hub → **New project** → **Universal 3D** template → name it `RaceLimit` → any folder (not inside the repo).
3. In Unity: **Window → Package Manager → + → Install package from disk…** → choose `racelimit-live/unity/com.racelimit.game/package.json`.
4. Say **Install** when it asks for glTFast (Unity's glTF importer). Wait for the spinner at the bottom right to stop.
5. Menu **RaceLimit → Build one circuit → 10 Spa** to try one circuit first (importing it takes a minute or two), or
   **RaceLimit → Build all circuits** for all 25 (the first time this takes a while: each circuit's model is 20 to 95 MB, and
   Unity's Library folder grows by a few GB; you can cancel part-way and carry on later).
6. The **RaceLimit Menu** scene opens (it's the first scene of the game). Press **Play**.

After pulling updates, Unity picks up the code by itself. Build a circuit again when its model changed (and after this update,
build at least one again so the main menu and the car are made afresh: they are rebuilt with every circuit).

## The menus
- **Carry on** starts what you played last. **Race**, **Practice** and **Time trial** open the set-up screen: circuit, car, kind of
  session, assists and gears (and a race's rules), then **Start**. A loading screen shows the circuit's facts and a tip.
- **Circuit → Change**: every circuit in calendar order; the chosen one's map, lap, corners, race distance, lap record, your best
  lap, and day or night. **Garage**: six eras (1998 V10 to 2026) and ten made-up teams.
- **Settings**: driving (assists, gears, mirrors, display), graphics, sound, and controls: click a key to change it.
- Mouse, keyboard (arrows, Enter, Esc) or a controller (d-pad or stick, A, B) work in every menu. Everything you choose is saved.
- Esc in a session: carry on, start again, main menu, assists, mirrors, music.

## Mirrors
The car's mirrors show what's really behind you, in the cockpit and T-cam views. **Settings → Mirrors → Car and screen** adds a
rear view at the top of the screen that works in every camera. Off with graphics on Low.

## Racing

Pick **Race** on the main menu, then:

- **Race length:** 3, 5 or 10 laps, a quarter of the real distance, or all of it.
- **Other drivers:** Easy, Medium, Hard or Expert.
- **Cars:** 10 or 20 on the grid (10 is kinder to laptop graphics). **You start** from pole, the middle or the back.

- **Formation lap**, **Flags and safety car**, **Start with the clutch**: off or on. **Damage**: off, light or full.

**Formation lap:** everyone drives a lap in single file behind the car ahead, weaving on the straights to warm the
tyres; no overtaking. Stop in your own grid slot at the end (a message counts down the metres). If you don't make it,
you're put there. Then the lights. If you pass someone by accident, ease off: they come back past you. If you stop or crawl,
the others drive round you.

**The start:** five red lights come on one at a time, then all go out: go. The car is held until then: press the
throttle to rev, and the closer to the middle of the revs you are, the better it gets away (with Lots of assists it's always a
clean start). There are no jump starts this way.
With **Start with the clutch** on, hold the clutch (**Left Shift**, controller **X**), rev to 9,500–11,500 (a message says low,
good or high) and let go when the lights go out: too few revs bogs down, too many spins the wheels, letting go early is a
jump start.

**Flags:** yellow where there's trouble (a car spun, stopped or crashed: double yellow if it's on the track), for that
part of the lap and the part before it: slow down, no overtaking. A **virtual safety car** (everyone slows; keep the
"VSC delta" positive) or the **safety car** (it comes out ahead of the leader; queue up behind, no overtaking, "in this
lap", then the leader restarts the race at the line) after a crash. Overtake under any of them and you have 15 seconds
to give the place back, or 5 s; while you're slowing for them the clock nearly stops. Blue flag: a car a lap ahead is behind you. Running wide with all four wheels gets three
warnings, then 5 s each time; ramming the car in front costs 5 s. Marshals wave the flags at their
posts round the circuit, and light panels beside the track show the same. The panels flash twice a second, as the FIA's rules
for them say, and so do the safety car's and the medical car's lights (**Settings > Graphics > Flashing lights** makes them all steady).

**Race control** says what's going on in the bar at the top of the screen, as on television: our RL mark on the flag's colour, and
the message ("Safety car in this lap", "Standing start", "5 second penalty for YOU, track limits"). What goes on for a while stays
there; the rest go after a few seconds. The light panels show only flags, the safety car, the virtual safety car and rain.

**Delayed start:** when it pours at the start (**Weather: Thunderstorm** always brings that), the start is delayed. Marshals sweep the
water off the grid, and you see it in television pictures (**C** changes to your own car and back). Every car has a gazebo in its team's
colours over it, with a trolley and generator, the next tyres in their blankets, cooling fans and a laptop round it. After half a minute or so, or when
you press **Enter**, the grid clears (ten seconds; **Enter** again skips it) and you go off behind the safety car in place of a formation lap, then a standing or a rolling start. Races of 3 laps or more.

**Red flag:** when the road is blocked, a barrier is broken or there's too much water, the race is stopped. Slow down, don't
overtake, and drive into the pit lane. Everyone lines up at its exit in the order they were in ("Stop behind KES, 40 m"). Then the
wait: (in the rain under the teams' gazebos) a clock from 10 minutes, with the real signals at 10, 5, 3 and 1 minutes and 15 seconds, that runs about ten times as fast as a
real one (the weather runs along with it). Choose new tyres with **1 to 5**; the crew mend the car too. **Enter** (A on a controller)
skips to 1 minute. Lapped cars get their lap back. The exit opens, you follow the safety car round, and race control says what
comes next: a **standing start** from the grid as a rule, or a **rolling start** at the line if it's too wet for that. The laps behind the
safety car count. If you stay out on the track you're put in the line. It can't happen in the last two laps. To see one at any
time: pause, **Show the red flag**.

**The medical car** does the formation lap behind everyone, waits behind the last row, and follows the first lap. It stops
by anyone who has crashed, keeps out of the way of cars coming past, then parks in the pit lane past the last garage. If
a later crash brings out the safety car, it goes to it.

**The other cars** follow each circuit's racing line, pass each other and you, take the tow, and go round a stopped car.
They wear their tyres (soft, medium, hard, chosen for the race length) and stop for new ones when they're worn, or under a
safety car; teammates queue at their shared box. They make mistakes now and then (running wide, a spin, rarely a crash
into the barrier and out of the race: more on Easy, fewer on Expert, more on worn tyres). They're solid but don't run the
full physics; they lose pace, and break, when you hit them. The order down the left shows each car's tyre and PIT or OUT;
the map shows everyone; the results table shows stops, penalties and who retired.

**Slipstream:** close behind another car on a straight you get less drag, up to about 20 km/h more at the end of a long
one. Right behind it in a fast corner the air is dirty: about 7% less grip. A small sign over the tyre panel shows which, and how much.

**Damage:** hitting a barrier or a car breaks your front wing (less grip at the front: the car pushes wide) and bends the
car (less downforce, more drag). A message says how bad. A pit stop fits a new nose (5 s more). **Light**: a hit
costs you speed but never ends your race. **Full**: past 100%, or one very big crash, you're out, and the screen says why.
Scraping along something counts as one hit.

**Sound:** your engine is made as it plays from the revs and the throttle (the web game's physical engine model: the
2026 V6, older V6s, the V8 and the V10 by era); the other cars' engines come from where they are on the track.

**Weather:** dry, changeable, wet, random or a thunderstorm (the race menu). The clouds are three-dimensional and move with the wind. A rain cloud
stands on the horizon 10 to 20 minutes before its rain arrives, the light goes slowly, and it starts as drizzle, so in a short
race you may only see it coming. The road darkens and mirrors what's round it, water stands in its dips (at speed the tyres
float on it, slicks most of all), and every car throws up spray. On **Low** the road mirrors only the sky.
You hear the rain from where the camera is: fine rain on your visor and the wet air rushing past in the cockpit, drumming on the car from the cameras on it, open rain from
outside, canvas under a gazebo, and a deep roar on top when it pours. It comes and goes with the gusts. Only a thunderstorm has lightning, with the thunder as long after it as it's far away. **Settings >
Graphics > Clouds on dry days** chooses between the same moving clouds and a photographed sky, for a dry day.

Not here yet: AI cars running the full physics.

## Pit stops and tyres
Every team has two garages in the pit building and a stand on the pit wall. Drive into the pit lane (the speed limiter comes on by itself at the line). Your team's box is the painted rectangle in front of
your team's two garages; a message says which side it's on as you get near. Stop in it (below 6 km/h) and the crew take over:
the stop lasts 2 to 3 seconds, and while they work **1 / 2 / 3** (or left / right, or the d-pad) picks **soft, medium or hard**.
Then you're released.

Softs have the most grip and wear fastest; hards the least grip and last longest. The display shows your tyres and how worn they
are; worn tyres lose up to about a tenth of their grip, and it says so when it's time.

## How it looks
Settings → Graphics: **Low** keeps the web game's look (fastest). **Medium** and **High** add detailed ground (tarmac grain,
gravel stones, grass, sand, with surface relief, at real size), a sky with haze and soft sun shadows, filmic colour, a little
bloom, anti-aliasing, satin paint, carbon fibre with a fine weave, polished rims and brake discs that glow when hot, sharper
crowds in the grandstands, and tufts of real grass by the track. High adds reflections in the paint, ambient occlusion (the
soft shadow where things meet; it's added to your project's URP renderer the first time you build a circuit) and optional
motion blur. The trees are grown by the game on every setting: firs, broad-leaved trees, bushes and palms with real leaves,
nearer ones in more detail. At night the circuits keep the floodlit ground from the model. **Drawn at** sets the resolution
the picture is drawn at (Auto follows the quality; 125% is crisper than the screen, and slower). On a laptop's built-in
graphics, Medium is the one to try first; with 20 cars, try 10 if it's slow.

## Your own versions of the circuits and cars
**RaceLimit → My models** copies a circuit or the cars into your project for editing in Blender (free); the game then uses your
copy. What to keep and how: **[MODDING.md](MODDING.md)**.

`scripts/unity/racesim/racesim.py` runs the same driving rules outside Unity (lap times, passes, cars touching).

## Music
Export the pieces in `designs/race/music/` from MuseScore (File → Export → MP3 or OGG) and put the files in your Unity project's
`Assets/RaceLimit/Resources/RL_Music/` folder (made the first time you build a circuit). The game finds each by words in its file
name (Main Theme, Full Throttle, Dusk, Garage, Loading, Formation, Pause, Replay, Podium, Win Sting, Pole Position, Race Finish,
Retired). The three menu songs take turns; there is no music while driving. Without the files the game is simply silent.

## Track Builder (make your own circuits)
- **RaceLimit → Track Builder → New circuit**: a new scene with a short starter circuit. Select **Track Builder** in the Hierarchy.
- **RaceLimit → Track Builder → Spa from pieces**: Spa rebuilt from pieces (its real shape and hills, within about half a metre),
  with F1-style run-off, ready to drive and to change.
- In its Inspector: **+ Straight**, **+ Left/Right corner**, **+ From library** (famous corners — Eau Rouge, Parabolica, Maggotts–
  Becketts, 130R, the Grand Hotel hairpin… — and a basic kit: hairpin, chicanes, esses, crest, dip), then change any piece in the
  **Pieces** list: length, angle and radius, climb, banking, width, and on each side the run-off (two zones: tarmac, gravel, sand,
  grass), the barrier (armco, concrete, Tecpro), a catch fence, kerbs. The Scene view rebuilds as you change things.
- The last piece is joined smoothly back to the start line, so the lap always closes. **Pit**: which side, where it leaves and
  joins the track, how many garages.
- **Make it playable** adds the car, timing and display, saves the scene in `Assets/RaceLimit/Scenes/` and puts it in the main
  menu's list. Nothing generated is saved in the scene: the circuit is built again when the game starts.

## Controls
(All keys can be changed in Settings → Controls.) ↑/W throttle · ↓/S brake (keep holding it once you've stopped to reverse) · ←→/A D steer · E/Q gears (when auto gears are off on the car) ·
Space overtake · [ ] brake bias · 1/2/3 tyres in a pit stop · Left Shift clutch (clutch starts) · C camera (1 to 9, 0 and - go straight to one) · drag with the mouse to look around, wheel for nearer / further · B look back · R back on track · F aero mode · Tab more/less on screen · Esc pause.
A controller works too (triggers, left stick, bumpers for gears, A overtake, Y camera, right stick looks around, d-pad brake bias).

## What's in here
| Folder | |
|---|---|
| `Tracks/<circuit>/` | The circuit as the web game builds it (`.glb`: track, kerbs, run-off, barriers, terrain, real buildings) and its centre line, pit lane, boxes and trees (`.track.json`). Exported by `scripts/unity/export-track.mjs`. |
| `Cars/car_<era>.glb` | One car per era (1998, 2009, 2014, 2017, 2022, 2026): wheels `RL_Wheel_FL/FR/RL/RR`, steering wheel `RL_Steering`, its screen `RL_WheelScreen`, paint materials `rl_livery` / `rl_paint` / `rl_accent`. Exported by `scripts/unity/export-cars.mjs`. `Runtime/Resources/RL_Liveries/` has each team's livery. |
| `Runtime/` | `RaceCar` (physics), `CarInput`, `ChaseCamera` (eleven views, looking around), `CarShape` (what's solid about a car), `RaceSession` (timing, delta, limiter, resets), `RaceHud` + `HudLayout` (the on-screen display), `RLMirrors`, `TecproBarrier` + `TecproModel` (Tecpro that squashes: grey walls, red blocks between), `SignalLights` (the safety and medical cars' lights), `TrackInfo`, `RLSurface`, `RLWall`. |
| `Runtime/` (Track Builder) | `TrackLayout` (the pieces, in the scene), `TrackPieces` (what a piece is), `TrackGen` (pieces → meshes, run-off, barriers, pit lane, terrain, track data), `TrackMaterials`. Menus: `MainMenu`, `MenuUi`, `ImguiPainter`, `RaceSettings`, `TrackRegistry`. Also `GameData` (teams, eras, circuit facts, tips), `CarGarage` (era model, livery, steering wheel and its display), `RLKeys` (changeable keys, controller), `RLCore` (music, graphics presets, FPS counter), `RLDayNight`. |
| `Runtime/` (racing and look) | `RaceLogic` (the race rules, race control and the other drivers; nothing Unity-specific, so `scripts/unity/racelogic` runs whole races of it), `RaceDirector` (puts it on screen), `AiCar`, `RLEngine` + `RLEngineSound` (engine sound), `RLLook` (the Medium/High look, brake glow, ambient occlusion), `RLTrees`, `RLGrass`. `Resources/RL_SafetyCar.glb`, `Resources/RL_HD/` (textures). |
| `Library/corners.json` | The Track Builder's corner library (`scripts/unity/export-corners.mjs`). |
| `Fonts/` | Barlow, Barlow Condensed and JetBrains Mono, as on the web (SIL Open Font License, see the `OFL-*.txt` files). |
| `Editor/` | `RaceLimitSetup`: the RaceLimit menu (installs glTFast, builds scenes). |

Ground pieces are found by material name (`rl_ground_track`, `_kerb`, `_grass`, `_gravel`…): they get a Mesh Collider and a surface
type for the tyres. Barriers are invisible solid boxes that `TrackInfo` stands behind each barrier's face (the faces come in the
`.track.json`); in front of Tecpro the box is the concrete behind the rows, and `TecproBarrier` slows the car in the foam before that and squashes the rows where it went in. Car settings (grip, aero, power, springs, aids) are on
the **RaceCar** component of `PlayerCar` and can be changed in the Inspector while playing.

Map data © OpenStreetMap contributors (ODbL).

## Where the surfaces come from
The tarmac, grass, gravel, sand, concrete, brick, plaster and roofs are photo-scanned materials by ambientCG and Poly Haven,
CC0 (free for anything, no credit needed). `scripts/unity/pbr` turns them into `Runtime/Resources/RL_HD`.

## Where the rain sounds come from
Real recordings. Rain and thunder come from **Moodist** (https://github.com/remvze/moodist), whose sounds are under the Pixabay Content
License or CC0: free in a game, but not to be passed on as sounds by themselves. The water off the tyres is sea wash by **Luftrum**
(https://freesound.org/people/Luftrum/sounds/48412/), CC BY (free to use if its maker is named).
