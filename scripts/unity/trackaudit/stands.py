"""Moves the teams' stands along the pit wall where something stands there (the legs of the start gantry, a bridge, a mast), after stands.mjs:
looks for anything standing over 4 m high on the wall, and slides the stand to the nearest free spot.   python3 stands.py [slug …]"""
import sys, os, json, numpy as np
from audit import load, T
SEATS = [6, 7, 5, 6, 8, 4, 6, 5, 4, 3]  # (PitWallShape.Styles)
for s in sys.argv[1:] or sorted(os.listdir(T)):
    f = f"{T}{s}/{s}.track.json"; raw = open(f).read(); d = json.loads(raw); S = d.get("stands")
    if not S: continue
    g, parts = load(s); P = []
    for me, mi, name, tri in parts:
        if name.startswith(("rl_ground", "rl_tree", "rl_leaf", "rl_plant", "rl_fence", "rl_far")): continue
        lo, hi = tri[:, :, 1].min(1), tri[:, :, 1].max(1); P.append(tri[np.isfinite(tri).all((1, 2))])
    t = np.concatenate(P); xs, zs = [S[k * 6] / 100 for k in range(10)], [S[k * 6 + 2] / 100 for k in range(10)]
    near = (t[:, :, 0].max(1) > min(xs) - 15) & (t[:, :, 0].min(1) < max(xs) + 15) & (t[:, :, 2].max(1) > min(zs) - 15) & (t[:, :, 2].min(1) < max(zs) + 15); t = t[near]; moved = []
    for k in range(10):
        x, y, z, ry, wall = (v / 100 for v in S[k * 6:k * 6 + 5])
        if wall <= 0: continue
        sn, c = np.sin(ry), np.cos(ry); a = (t[:, :, 0] - x) * c - (t[:, :, 2] - z) * sn; b = (t[:, :, 0] - x) * sn + (t[:, :, 2] - z) * c; h = t[:, :, 1] - y
        # (crossing 4.2 m up, and narrow: a leg, not a roof or a sign over the lane)
        q = (h.min(1) < 4.2) & (h.max(1) > 4.2) & (b.max(1) > -0.75) & (b.min(1) < 1.4) & (abs(a).min(1) < 16) & (a.max(1) - a.min(1) < 3) & (b.max(1) - b.min(1) < 3)
        if not q.any(): continue
        spans = sorted((float(u), float(v)) for u, v in zip(a[q].min(1), a[q].max(1))); m = [list(spans[0])]
        for u, v in spans[1:]:
            if u < m[-1][1] + 0.3: m[-1][1] = max(m[-1][1], v)
            else: m.append([u, v])
        w = SEATS[k] * 0.74 + 0.46; X, Z = np.array(d["x"]), np.array(d["z"]); i = int(((X - x) ** 2 + (Z - z) ** 2).argmin()); j = (i + 3) % len(X); near_ = -1 if (X[j] - X[i]) * c - (Z[j] - Z[i]) * sn > 0 else 1 # (the board's place is at the end the cars come to first)
        L, R = -w / 2 - (1.35 if near_ < 0 else 0.45), w / 2 + (1.35 if near_ > 0 else 0.45); best = None
        for st in np.arange(0, 12, 0.1):
            for sg in (1, -1):
                o = st * sg
                if best is None and all(v < L + o or u > R + o for u, v in m): best = o
        if best is None: print(" ", s, k, "no room", m); continue
        if best: S[k * 6] = round((x + c * best) * 100); S[k * 6 + 2] = round((z - sn * best) * 100); S[k * 6 + 5] = round(best * 100); moved.append((k, round(float(best), 1), [(round(u, 1), round(v, 1)) for u, v in m]))
    print(s, moved or "nothing in the way"); rest = json.dumps(S, separators=(",", ":")); import re; open(f, "w").write(re.sub(r'"stands":\[[^\]]*\]', '"stands":' + rest, raw))
