# the race's own display (race control's bar, RaceDirector's Tower, Results, FlagText and the drawing part of OnGUI) as a class of its own, for the preview
import sys, re
s = open(sys.argv[1]).read()
def method(sig):
    i = s.index(sig); j = s.index("{", i); d = 0
    for k in range(j, len(s)):
        d += s[k] == "{"; d -= s[k] == "}"
        if d == 0: return s[i:k + 1]
cols = s[s.index("static readonly Color Red = "):]; cols = cols[:cols.index("\n")]
og = method("void OnGUI()"); og = og[og.index("float top = 22"):og.index("Tower(p, H);")]
notes = s[s.index("class Note { "):]; notes = notes[:notes.index("\n")]
open(sys.argv[2], "w").write("""using UnityEngine; using System.Collections.Generic;
namespace RaceLimit {
    static class RLBroadcast { public static bool On = true; }
    class FakeHud { public float TopInset; public bool full = true; public float hudSize = 1; }
    class FakeSession { public float bestTraceLap = 93.412f; public CarInput input; public bool paused; public void Restart() { } public void ToMenu() { } }
    class CarInput { public bool locked; }
    class FakeTrack { public float length; public TrackInfo.Data data; }
    class DirectorView {
        public RaceLogic logic; public FakeHud hud = new FakeHud(); public FakeSession session = new FakeSession(); public FakeTrack track = new FakeTrack(); public int playerPos = 1, playerSlot, fieldSize; public float finishedAt = -1; public string outWhy = "a big hit";
        """ + cols + "\n" + notes + "\n" + method("void Message(").replace("void Message", "public void Message") + "\n" + method("static string Said(") + "\n" + method("public static void Bar(") + "\n" + method("bool RaceControl(") + "\n" + method("void Keys(") + "\n" + method("static string Gap(") + "\n" + method("public static string FlagText(") + "\n" + method("void RedPanel(").replace("ImguiPainter p", "IHudPainter p") + "\n" + method("void Tower(").replace("void Tower", "public void Tower") + "\n" + method("void Results(").replace("void Results(ImguiPainter p", "public void Results(IMenuPainter p").replace("p.EndNav();", "") + "\n" + method("static string Nth(") + "\n" + method("static string Sentence(") + """
        public void Top(IHudPainter p, float W, float H) { var g = logic; """ + og + """ }
    }
}
""")
