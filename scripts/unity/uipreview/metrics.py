# writes metrics.txt: how wide each character of the game's fonts is (so the preview lays text out as Unity does)
import sys; from fontTools.ttLib import TTFont
F = sys.argv[1]; out = open(sys.argv[2], "w")
for k, f in [("B500", "Saira_500"), ("B600", "Saira_600"), ("B700", "Saira_700"), ("BC700", "SairaCondensed_700"), ("X800", "SairaItalic_800")]:
    t = TTFont(f"{F}/{f}.ttf"); cm = t.getBestCmap(); hm = t["hmtx"]; u = t["head"].unitsPerEm
    for c in list(range(32, 383)) + [0x2013, 0x2014, 0x2019, 0x2212, 0x2026, 0x203a, 0x2039]:
        if c in cm: out.write(f"{k} {c} {hm[cm[c]][0] / u:.4f}\n")
