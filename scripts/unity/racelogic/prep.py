# Turns a circuit's .track.json into the plain lists the race harness reads (Program.cs).
#   python3 prep.py <slug> > /tmp/<slug>.race.txt
import json, sys, numpy as np
ROOT = __file__.rsplit("/scripts/", 1)[0] + "/unity/com.racelimit.game/Tracks/"
slug = sys.argv[1]; d = json.load(open(ROOT + slug + "/" + slug + ".track.json"))
X, Z = np.array(d["x"]), np.array(d["z"]); n = len(X)
dist = np.r_[0, np.cumsum(np.hypot(np.diff(X), np.diff(Z)))]; L = dist[-1] + np.hypot(X[0] - X[-1], Z[0] - Z[-1])
out = {"L": [L], "N": [n], "half": [d["half"]], "line": d["line"], "vline": d["vline"], "wallL": d["wallL"], "wallR": d["wallR"]}
out["corners"] = sorted(c["i"] * L / n for c in d.get("corners", []) if 0 <= c["i"] < n)
if d.get("hasPit"):
    px, pz, pdist = np.array(d["pitX"]), np.array(d["pitZ"]), np.array(d["pitDist"])
    near = lambda x, z: int(np.argmin((X - x) ** 2 + (Z - z) ** 2))
    e, x = near(px[0], pz[0]), near(px[-1], pz[-1])
    k = len(px) // 8; j = near(px[k], pz[k]); f = np.array([X[(j + 1) % n] - X[j - 1], Z[(j + 1) % n] - Z[j - 1]]); f /= np.linalg.norm(f)
    left = np.array([f[1], -f[0]]); side = 1 if (np.array([px[k] - X[j], pz[k] - Z[j]]) @ left) > 0 else -1
    boxes = [float(pdist[int(np.argmin((px - b["x"]) ** 2 + (pz - b["z"]) ** 2))]) for b in d.get("boxes", [])]
    out.update({"pit": [e * L / n, x * L / n, pdist[-1], d["pitLimitFrom"], d["pitLimitTo"], side], "boxes": boxes})
out["x"], out["z"], out["roof"], out["posts"], out["panels"] = d["x"], d["z"], d.get("roof") or [], d.get("posts") or [], d.get("panels") or []; out["wallYL"], out["wallYR"] = d["wallYL"], d["wallYR"]  # (for the weather)
for k, v in out.items(): print(k, " ".join("%.3f" % float(a) for a in v))
