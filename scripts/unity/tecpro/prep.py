# A circuit's numbers for the Tecpro test:  python3 prep.py <slug> > /tmp/tec/<slug>.txt
import json, sys
ROOT = __file__.rsplit("/scripts/", 1)[0] + "/unity/com.racelimit.game/Tracks/"; s = sys.argv[1]; d = json.load(open(f"{ROOT}{s}/{s}.track.json"))
print("half", d["half"])
for k in ["x", "y", "z", "wallL", "wallR", "wallYL", "wallYR", "tecL", "tecR"]: print(k, " ".join(str(v) for v in d[k]))
