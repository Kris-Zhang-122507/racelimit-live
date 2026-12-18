# Race harness

Runs whole races of `RaceLogic.cs` (the Unity version's race rules, race control and other drivers) on a real circuit,
outside Unity, with the player's car driven like the others, and checks what happens: the formation lap ends with every
car in its slot, nobody gets stuck, the pit stops happen, nobody passes under the safety car, the race finishes.

    python3 prep.py spa-francorchamps > /tmp/spa.race.txt
    mcs -langversion:7.2 -out:/tmp/race.exe Shim.cs Program.cs ../../../unity/com.racelimit.game/Runtime/RaceLogic.cs
    mono /tmp/race.exe /tmp/spa.race.txt [laps=10] [level 0-3] [seed] [safety car at lap, -1 none] [cars=20]

It prints what race control said, every mistake, and the result; exit code 1 if a car passed under the safety car or
was stuck for more than 20 s. `DBG=<seconds>` prints every car's state at that moment.
