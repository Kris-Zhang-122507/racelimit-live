# Changing the circuits and cars (your own models)

Every circuit and car the game uses is a plain `.glb` file (glTF 2.0), so you can open it in **Blender** (free, blender.org),
change it, and give it back to the game. Your copies live in your Unity project, not in the package, so pulling updates from
GitHub never overwrites them.

## The short version
1. Open the circuit's scene in Unity (or any scene, for cars).
2. Menu **RaceLimit → My models → Copy this scene's circuit to edit** (or **Copy the cars to edit**).
   The copy goes to `Assets/RaceLimit/MyTracks/<circuit>.glb` (cars: `Assets/RaceLimit/MyCars/car_<year>.glb`) and the folder opens.
3. In Blender: **File → New → General**, delete the cube, then **File → Import → glTF 2.0** and pick the copy.
4. Change what you like (the rules below say what to leave alone).
5. **File → Export → glTF 2.0**, format **glTF Binary (.glb)**, and save over the same file.
   In the export panel: *Include → Custom Properties* off, *Transform → +Y Up* on (the default), *Mesh → Apply Modifiers* on.
6. Back in Unity, wait for the import to finish, then **RaceLimit → Build one circuit → (that circuit)**.
   Cars are picked up the next time any circuit is built.

From then on the game uses your file instead of the package's. **To go back to the original, delete your copy** (and its
`.meta` file) and build the circuit again.

## Circuits: what to keep
The game finds things in the model by name, so these names must survive:

| Name | What it is | If it's lost |
|---|---|---|
| `RL_O`, `RL_X`, `RL_Y`, `RL_Z` | four small marker objects that tell the game where the model sits and which way is up | the barriers, timing and pit lane end up in the wrong place |
| materials `rl_ground_track` (also the pit lane), `rl_ground_kerb`, `rl_ground_line`, `rl_ground_apron`, `rl_ground_runoff`, `rl_ground_escape`, `rl_ground_grass`, `rl_ground_gravel`, `rl_ground_terrain` | the ground you drive on: each becomes solid, and the tyres feel its grip | the car falls through, or gravel feels like tarmac |
| material `rl_concrete`, `rl_armco`, `rl_fence` | buildings, walls and barriers as you see them | only the look changes |

The solid barriers are not in the model: they come from the barrier lines in the `.track.json`. So moving a barrier in Blender
moves only the picture of it. To add a solid barrier of your own, give a wall-shaped object the material **`rl_col_wall`**: it
becomes an invisible solid barrier (put your visible barrier in front of it).

Blender adds `.001`, `.002` to a name when two things share it. That's fine: the game only looks at the start of each name.

**Good to change:** buildings, grandstands, signs and banners (made-up brands only), the terrain away from the track,
colours and textures, extra scenery. Anything you add with a new material is only scenery: the car goes through it unless you give
it one of the `rl_ground_` materials (drivable) or `rl_col_wall` (solid, invisible).

**Change with care:** the track surface itself, kerbs and run-off. The circuit's `.track.json` (in the package's
`Tracks/<circuit>/`) holds the centre line, racing line, pit lane, garages and timing lines that the timing, the other cars, the
pit stops and the "back on track" reset all follow. Your model replaces only the `.glb`, so if you move the road the other cars
will still drive where it used to be. Smoothing a bump or raising the run-off a little is fine; moving a corner is not. To make a
circuit with a different shape, use the Track Builder below.

**Bumps:** a step of more than about 3 cm in the ground is a bump you'll feel, more than 10 cm will unsettle the car. To check your
version with numbers before driving it, `scripts/unity/groundprobe.py <circuit>` (Python with `pip install trimesh numpy`) lists
every step along the pit lane and the track (copy your `.glb` over the package's on a spare branch to test it this way).

**Trees aren't in the model:** the game grows them (RLTrees) from the list in the `.track.json` (`trees`: 8 numbers each —
kind 0 fir / 1 broad-leaved / 2 bush / 3 palm, x, ground height, z, height, crown radius, turn, shade). Trees you add in
Blender are just scenery like anything else.

## Cars: what to keep
| Name | What it is |
|---|---|
| `RL_Wheel_FL`, `RL_Wheel_FR`, `RL_Wheel_RL`, `RL_Wheel_RR` | the four wheels. **Where they are sets the car's track and wheelbase in the physics**, and the front wheel's height sets the tyre radius (keep it 0.25 to 0.45 m) |
| `RL_WheelSpin_*` (inside each wheel) | the part that turns as the wheel rolls |
| `RL_Steering`, `RL_WheelScreen` | the steering wheel (turns with your input) and its display |
| materials `rl_livery`, `rl_paint`, `rl_accent` | painted in each team's livery, body colour and accent colour (satin on Medium/High) |
| materials `rl_tyre`, `rl_mirror_l`, `rl_mirror_r` | the tyres (their markings change with the compound) and the glass of the left and right mirror (a flat panel each: the live picture goes where it is) |
| materials `rl_carbon`, `rl_carbon_matte`, `rl_rim`, `rl_disc` | carbon fibre, the rims, the brake discs (they glow when hot): given the Medium/High detail |

**Liveries** are pictures in `Runtime/Resources/RL_Liveries/<TEAM>.png` (4096 × 2048), the car seen square on from each side: one
half of the picture is the car's left side, the other its right, 6.3 m long by 1.3 m high. They're stored upside down; turn
one the right way up in your image editor, paint, then turn it back. The tyres' markings are in `RL_Tyres` (S, M, H), also
upside down. `scripts/unity/export-cars.mjs` makes them all.

**Further away** (from about 30 m) the other cars use a lighter model, `Runtime/Resources/RL_Far/car_<era>.glb`. If you use your
own version of a car, that's used at every distance instead, so keep it light if you race 20 cars.

The safety car is `Runtime/Resources/RL_SafetyCar.glb` (made by `scripts/unity/export-safetycar.mjs`): wheels `RL_Wheel_*`
with `RL_WheelSpin_*` inside, and its light bar's amber lamps in material `rl_sc_light`. Replace it with your own (a
made-up car, no real badges) keeping those names.

The car faces +Z (forward) with Y up, its origin on the ground between the wheels, as in the exported files. Keep it about the
same size: the physics body is about 5.2 m long and 1.8 m wide. Grip, power, aero and springs are not in the model: change them
on the **RaceCar** component of `PlayerCar` while playing (Inspector), and copy the numbers you like.

## A brand-new circuit
**RaceLimit → Track Builder → New circuit** (or **Spa from pieces** to start from a real one): build it from straights, corners
and famous corners in the Inspector, with run-off, barriers, kerbs and a pit lane, then **Make it playable**. The Track Builder
makes the centre line, racing line and pit lane for you, so everything that follows them works. See the README.

## Higher detail ground
On Medium and High graphics the ground's look comes from `Runtime/Resources/RL_HD/` (`asphalt_a.png` colour, `asphalt_n.png`
surface relief, and the same for apron, runoff, grass, terrain, gravel, sand, concrete). Replace those images with your own
(seamless, any size; 1024 or 2048 square is good) to change every circuit at once. `scripts/unity/hdtextures.py` makes the
originals. At night the circuits keep the model's own ground, which has the floodlights' light painted into it.
