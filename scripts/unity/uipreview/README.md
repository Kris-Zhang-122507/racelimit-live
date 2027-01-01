Draws the Unity version's menus and driving display outside Unity, to check the layout: the real `MainMenu.cs`, `MenuUi.cs`
and `HudLayout.cs`, and the race's part of the display taken out of `RaceDirector.cs`, through a painter that writes SVG.

    R=../../../unity/com.racelimit.game; mkdir -p /tmp/ui
    python3 metrics.py $R/Runtime/Resources/RL_Fonts /tmp/ui/metrics.txt                          # how wide the fonts' letters are
    python3 extract.py $R/Runtime/RaceDirector.cs /tmp/ui/DirectorView.cs    # the running order, flags, lights, results
    mcs -langversion:7.2 -out:/tmp/ui/ui.exe PreviewUnity.cs Program.cs /tmp/ui/DirectorView.cs \
        $R/Runtime/{MainMenu,MenuUi,HudLayout,DebugLayout,DialArt,TrackRegistry,RaceSettings,GameData,RLKeys,RaceLogic}.cs
    cd /tmp/ui && mono ui.exe $R/Tracks menu 1536 864                        # (with $R as a full path)

Gives menu-Main, -Weekend, -Tracks, -Cars, -Settings0…3, -Loading and -drive-practice, -race, -sc, -lights, -results,
-simple .svg. `car.jpg` (main menu), `car-mid.jpg` (garage) and `drive.jpg` in that folder, if they're there, stand in for the studio and the track.

`DEBUG=values.txt DEBUGPAGE=1…4` (from `../debugpreview`) puts the debug panel in the driving pictures.
