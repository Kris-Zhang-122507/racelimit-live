# Surfaces and building fronts

`ground.py` (ground, walls, roofs, kerbs) and `facades.py` (building fronts) make the pictures in `Runtime/Resources/RL_HD` from CC0 scans:
ambientCG 2K sets (Asphalt031, Asphalt023S, Grass004, Ground037, Ground054, Concrete034, Concrete047A, Plaster001/002/007,
Bricks097/104) and, converted by `ktx.mjs`, Gravel022, Gravel041, concrete_pavement and tarred_gravel. `RLLook.cs` puts them on.
`preview.mjs` draws an exported circuit with them, close to how Unity will.

`../trackaudit/audit.py` looks for anything solid in the road, run-off or pit lane of the exported circuits; `steps.py` for steps in
the ground. Run both after changing how circuits are built. `../export-all.sh` rebuilds them all (about 15 minutes).
