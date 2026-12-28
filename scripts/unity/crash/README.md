# Crash test

Crashes the player's car into other cars and walls without Unity: the game's own `RaceCar.cs` (through `Bridge.cs`) for the
car, the Bullet physics engine for the contacts. Says how high the car flew, how far it tipped and how hard the hit counted.
How to run it is at the top of `crash.py`; `-many 2000` does random crashes. Bullet isn't Unity's PhysX, so it shows what
goes wrong and whether a fix works, not the exact numbers.

28 Dec 2026, 2,000 random crashes: before the fix 185 threw the car (23.6 m at worst, 75 upside down); after it 1 (0.54 m, none).
