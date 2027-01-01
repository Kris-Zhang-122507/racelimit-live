"""Where the road has a roof over it (tunnels, wide bridges: 20 m or more; under less the wind blows the rain in): stays dry when it rains. Writes `roof` into each .track.json:
from and to along the lap (samples), in pairs.   python3 under.py [slug …]"""
import sys, os, json, numpy as np
from audit import load, T
for s in sys.argv[1:] or sorted(os.listdir(T)):
    f = f"{T}{s}/{s}.track.json"; raw = open(f).read(); d = json.loads(raw); X, Y, Z = (np.array(d[k], float) for k in "xyz"); n = len(X); tx, tz = np.roll(X, -2) - np.roll(X, 2), np.roll(Z, -2) - np.roll(Z, 2); l = np.hypot(tx, tz); nx, nz = tz / l, -tx / l; cov = np.zeros((3, n), bool)
    g, parts = load(s); L = []
    for me, mi, name, tri in parts:
        if name.startswith(("rl_ground", "rl_tree", "rl_leaf", "rl_plant", "rl_fence", "rl_far", "rl_lamp", "rl_steel")): continue
        L.append(tri)
    t = np.concatenate(L); t = t[np.isfinite(t).all((1, 2))]; lo, hi = t[:, :, [0, 2]].min(1), t[:, :, [0, 2]].max(1); big = (hi - lo).max(1) < 400; t, lo, hi = t[big], lo[big], hi[big]
    for q, off in enumerate((-d["half"] * .7, 0, d["half"] * .7)):
        px, pz = X + nx * off, Z + nz * off
        for i in range(0, n, 3):
            k = np.flatnonzero((lo[:, 0] <= px[i]) & (hi[:, 0] >= px[i]) & (lo[:, 1] <= pz[i]) & (hi[:, 1] >= pz[i]))
            if not len(k): continue
            a, b, c = t[k, 0], t[k, 1], t[k, 2]; v0, v1, v2 = b - a, c - a, np.array([px[i], 0, pz[i]]) - a; den = v0[:, 0] * v1[:, 2] - v1[:, 0] * v0[:, 2]; ok = abs(den) > 1e-9; den[~ok] = 1
            u = (v2[:, 0] * v1[:, 2] - v1[:, 0] * v2[:, 2]) / den; w = (v0[:, 0] * v2[:, 2] - v2[:, 0] * v0[:, 2]) / den; y = a[:, 1] + u * v0[:, 1] + w * v1[:, 1]
            if (ok & (u >= 0) & (w >= 0) & (u + w <= 1) & (y > Y[i] + 3) & (y < Y[i] + 28)).any(): cov[q, i:i + 3] = True
    c = cov.all(0); runs = []; i = 0
    while i < n:
        if not c[i]: i += 1; continue
        j = i
        while j + 1 < n and c[j + 1:j + 10].any(): j += 1
        if j - i >= 20: runs += [i, j]
        i = j + 1
    print(s, [(runs[k], runs[k + 1]) for k in range(0, len(runs), 2)]); d["roof"] = runs; open(f, "w").write(json.dumps(d, separators=(",", ":")))
