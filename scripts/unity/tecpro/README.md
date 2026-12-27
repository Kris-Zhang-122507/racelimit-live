# Tecpro bench

Builds a circuit's Tecpro with the game's own code outside Unity, can drive a car-shaped thing into it, and writes what
would be drawn as JSON. Also prints a car's solid shapes.

    sh run.sh && python3 prep.py spa-francorchamps > /tmp/tec/spa.txt
    mono /tmp/tec/tec.exe /tmp/tec/spa.txt out.json <metre of the lap> <L|R> <metres each way> [km/h] [angle into it]
    mono /tmp/tec/tec.exe /tmp/tec/spa.txt shapes 2026

`textures.py` paints the blocks' picture and the six sponsor sheets into `Runtime/Resources/RL_Tecpro/`. `tec.exe <circuit.txt> tris`
prints how many triangles each block has. `FAR=1` draws the simple blocks used at a distance.
