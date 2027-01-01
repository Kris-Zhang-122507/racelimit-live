Drives `unity/com.racelimit.game/Runtime/RaceCar.cs` on a flat test surface without Unity (a small stand-in for the Unity API with a
working rigid body): settling, 0–100/200/300, braking, steady corners, full lock with and without the aids, pulling away, trail braking.

    mcs -langversion:7.2 -out:sim.exe SimUnity.cs ../puffs/More.cs Program.cs ../../../unity/com.racelimit.game/Runtime/RaceCar.cs ../../../unity/com.racelimit.game/Runtime/RLSurface.cs
    mono sim.exe

The last two tests (LEDGE, HOLE) drive at 200 km/h over a 60 cm strip lying over the road and a 1 m hole: the car must stay
on the road (the old wheel code took the first surface its ray met and was thrown 25 m up by the ledge).
