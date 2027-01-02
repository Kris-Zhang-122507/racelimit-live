#!/usr/bin/env python3
"""Where the marshals' light panels and posts stand on each circuit. Run after an export. (real.json has the real places, from lights.py and fiamap.py; those need running
again only if a circuit's layout changes.)

    python3 posts.py [slug …]

Writes in each .track.json:
  panels: for each, [sample, side (1 left, -1 right), cm from the wall out to its post, cm up to its middle from the foot of the wall, its number x 10]
  posts:  for each, [sample, side, cm from the middle of the road to the middle of its deck, cm up to the ground under it and to its deck (from y = 0), its number x 10, 1 for a proper tower or 0 for a narrow one, + 2 for one right behind the barrier, in an opening of the fence]; the first is the one at the finish line
`realpanels` and `realposts` are where the FIA's map has them (fiamap.py), and `lights` where MultiViewer's has the panels (lights.py; no side in there).
Kuala Lumpur has neither (F1 left before these maps) and Madrid's map has no posts: a panel about every 300 m, and a post by each panel, at each corner
that has none near, and in any long gap. Each goes to the nearest place with room for it: nothing
of the circuit, no tree, no other bit of road and no pit lane where its tower stands."""
import sys, os, json
import numpy as np
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "../trackaudit"))
from audit import load, T
from common import real as known
def seen(X, Z, TX, TZ, wl, wr, n, ds, i, lat):
    px, pz, far = X[i] + TZ[i] * lat, Z[i] - TX[i] * lat, 0; e = np.arange(-12, 13) * 2
    for d in range(20, 261, 20):
        j = (i - round(d / ds)) % n
        for q in range(1, 10):
            t = q / 10; ax, az = X[j] + (px - X[j]) * t, Z[j] + (pz - Z[j]) * t; h = (round(i - d * (1 - t) / ds) + e) % n; b = h[((X[h] - ax) ** 2 + (Z[h] - az) ** 2).argmin()]; l = (ax - X[b]) * TZ[b] - (az - Z[b]) * TX[b]
            if l > wl[b] + .05 or -l > wr[b] + .05: return far
        far = d
    return far
def place(slug):
    f = f"{T}{slug}/{slug}.track.json"; d = json.load(open(f)); X, Y, Z = (np.array(d[k], float) for k in "xyz"); n = len(X); TX, TZ = np.roll(X, -2) - np.roll(X, 2), np.roll(Z, -2) - np.roll(Z, 2); l = np.hypot(TX, TZ); TX /= l; TZ /= l; ds = d["len"] / n
    W = {1: np.array(d["wallL"], float), -1: np.array(d["wallR"], float)}; WY = {1: np.array(d["wallYL"], float), -1: np.array(d["wallYR"], float)}; pit = np.c_[d["pitX"], d["pitZ"]].astype(float) if d.get("hasPit") else np.zeros((0, 2)); trees = np.array(d.get("trees") or [], float).reshape(-1, 8)
    g, parts = load(slug); ground, solid, fence, walls = [], [], [], []
    for me, mi, name, tri in parts:
        tri = tri[np.isfinite(tri).all((1, 2))]
        if not name.startswith("rl_"): h = np.ptp(tri[:, :, 1], axis=1); tri = tri[~((h > 3.5) & (h < 4.8) & (np.ptp(tri[:, :, 0], axis=1) < .25) & (np.ptp(tri[:, :, 2], axis=1) < .25))] # (the fence's own steel posts)
        (ground if name.startswith(("rl_ground", "rl_far_ground")) else fence if name.startswith("rl_fence") else walls if name in ("rl_concrete", "rl_concrete_wall", "rl_armco") else solid).append(tri) if not name.startswith(("rl_rubber", "rl_far_hills")) else None
    G, S, F, B = (np.concatenate(q) if q else np.zeros((0, 3, 3)) for q in (ground, solid, fence, walls)); box = {}
    for nm, t in (("G", G), ("S", S), ("F", F), ("B", B)): box[nm] = (t, t[:, :, [0, 2]].min(1), t[:, :, [0, 2]].max(1))
    def near(nm, x, z, r): t, lo, hi = box[nm]; return t[(lo[:, 0] < x + r) & (hi[:, 0] > x - r) & (lo[:, 1] < z + r) & (hi[:, 1] > z - r)]
    def points(t, i, side): # a cloud of points over the triangles: (out from the middle of the road, along it, height)
        if not len(t): return np.zeros((0, 3))
        e = np.sqrt(((t - np.roll(t, 1, 1)) ** 2).sum(2)).max(1); out = []
        for k in np.unique(np.clip(np.ceil(e / .35).astype(int), 1, 60)):
            q = t[np.clip(np.ceil(e / .35).astype(int), 1, 60) == k]; a, b = np.meshgrid(np.arange(k + 1), np.arange(k + 1)); m = a + b <= k; a, b = a[m] / k, b[m] / k; out.append((q[:, None, 0] * (1 - a - b)[None, :, None] + q[:, None, 1] * a[None, :, None] + q[:, None, 2] * b[None, :, None]).reshape(-1, 3))
        p = np.concatenate(out); rx, rz = p[:, 0] - X[i], p[:, 2] - Z[i]; return np.c_[(rx * TZ[i] - rz * TX[i]) * side, rx * TX[i] + rz * TZ[i], p[:, 1]]
    def floor(x, z): # the ground at a place
        t = near("G", x, z, .01)
        if not len(t): return None
        a, b, c = t[:, 0], t[:, 1], t[:, 2]; v0, v1 = b - a, c - a; vx, vz = x - a[:, 0], z - a[:, 2]; den = v0[:, 0] * v1[:, 2] - v1[:, 0] * v0[:, 2]; ok = abs(den) > 1e-9; den = np.where(ok, den, 1); u = (vx * v1[:, 2] - v1[:, 0] * vz) / den; w = (v0[:, 0] * vz - vx * v0[:, 2]) / den; ok &= (u >= -1e-6) & (w >= -1e-6) & (u + w <= 1 + 1e-6)
        return float((a[:, 1] + u * v0[:, 1] + w * v1[:, 1])[ok].max()) if ok.any() else None
    memo = {}
    def spot(i, side): # what's at the edge of the road here: how far out its fence is, and whether a panel and a tower fit
        if (i, side) in memo: return memo[i, side]
        w, wy = W[side][i], WY[side][i]; r = {"panel": None, "post": None}; memo[i, side] = r
        if w > 48: return r
        P = lambda lat: (X[i] + TZ[i] * lat * side, Z[i] - TX[i] * lat * side); cx, cz = P(w + 2); fp = points(near("F", cx, cz, 4.5), i, side); sp = points(near("S", cx, cz, 5), i, side); fp, sp = (q[(abs(q[:, 1]) < 1.3) & (q[:, 2] > wy - .5)] if len(q) else q for q in (fp, sp)); fp = fp[(fp[:, 0] > w - .5) & (fp[:, 0] < w + 3.4)] if len(fp) else fp
        fn, ff = (fp[:, 0].min(), fp[:, 0].max()) if len(fp) else (w + 1.5, w + 1.2); top = wy + (4.0 if len(fp) else 1.0); wp = points(near("B", cx, cz, 4.5), i, side); wp = wp[(abs(wp[:, 1]) < 1.3) & (wp[:, 0] > w - .5) & (wp[:, 0] < w + 3.2) & (wp[:, 2] < wy + 1.9)] if len(wp) else wp; ff = max(ff, wp[:, 0].max() if len(wp) else 0)
        # the panel, its post behind the barrier, just in front of the fence
        p = min(w + 2.6, fn - .12) if len(fp) else w + .93; c = p - .83; up = 2.45 if c > w - .35 else 3.05; q = sp[(sp[:, 0] > c - .55) & (sp[:, 0] < p + .05) & (abs(sp[:, 1]) < .45) & (sp[:, 2] > wy + 1.5) & (sp[:, 2] < wy + up + .6)] if len(sp) else sp
        x, z = P(c)
        if not len(q) and not (len(pit) and np.hypot(pit[:, 0] - x, pit[:, 1] - z).min() < 9): r["panel"] = (p - w, up)
        # the stand, right behind the barrier, where the fence opens for it
        wo = float(np.clip(wp[:, 0].max() if len(wp) else 0, w + .3, w + 1.3))
        for big in (1, 0):
            hd, hw = (.95, 1.15) if big else (.5, .62); m = wo + hd + .18; x, z = P(m); gy = floor(x, z); gy = wy if gy is None else gy
            if gy > wy + .9 or gy < wy - 5: continue
            deck = max(wy + .55, gy + .25); q = sp[(sp[:, 0] > wo + .1) & (sp[:, 0] < m + hd + .7) & (abs(sp[:, 1]) < hw) & (sp[:, 2] > deck - .3) & (sp[:, 2] < deck + (3.6 if big else 2.6))] if len(sp) else sp
            if len(q) or len(pit) and np.hypot(pit[:, 0] - x, pit[:, 1] - z).min() < 16: continue
            if len(trees) and ((np.hypot(trees[:, 1] - x, trees[:, 3] - z) < hw + .3 + trees[:, 5] * (.38 if big else .25))).any(): continue
            k = np.flatnonzero(np.hypot(X - x, Z - z) < 30); k = k[np.minimum((k - i) % n, (i - k) % n) > 50]
            if len(k):
                la = (x - X[k]) * TZ[k] - (z - Z[k]) * TX[k]; al = abs((x - X[k]) * TX[k] + (z - Z[k]) * TZ[k])
                if ((al < 3) & (la < W[1][k] + 2) & (-la < W[-1][k] + 2)).any(): continue
            r["post"] = (m, gy, deck, big + 2); return r
        # the tower, behind the fence (a narrow one where there's no room for a proper one)
        for big in (1, 0):
            hd, hw = (.95, 1.15) if big else (.5, .62); m = ff + hd + .2; x, z = P(m); gy = floor(x, z); gy = wy if gy is None else gy
            if gy > wy + 2.2 or gy < wy - 7: r["why"] = f"ground {gy - wy:.1f}"; continue
            deck = max(top - 1.05, gy + .35); q = sp[(sp[:, 0] > m - hd) & (sp[:, 0] < m + hd + .05) & (abs(sp[:, 1]) < hw) & (sp[:, 2] > gy + .45) & (sp[:, 2] < deck + (3.2 if big else 2.3))] if len(sp) else sp
            if len(q) or len(pit) and np.hypot(pit[:, 0] - x, pit[:, 1] - z).min() < 16: r["why"] = "something there" if len(q) else "pits"; continue
            if len(trees) and ((np.hypot(trees[:, 1] - x, trees[:, 3] - z) < hw + .3 + trees[:, 5] * (.38 if big else .25))).any(): r["why"] = "tree"; continue
            k = np.flatnonzero(np.hypot(X - x, Z - z) < 30); k = k[np.minimum((k - i) % n, (i - k) % n) > 50]
            if len(k):
                la = (x - X[k]) * TZ[k] - (z - Z[k]) * TX[k]; al = abs((x - X[k]) * TX[k] + (z - Z[k]) * TZ[k])
                if ((al < 3) & (la < W[1][k] + 1.5) & (-la < W[-1][k] + 1.5)).any(): r["why"] = "another road"; continue
            r["post"] = (m, gy, deck, big); break
        return r
    def best(kind, want, slack, step, sides=(1, -1), far=1.0, clear=()):
        top, r = -1e9, None
        for o in range(0, slack + 1, step):
            for o2 in ((o, -o) if o else (0,)):
                i = (want + o2) % n
                if any(min((i - c) % n, (c - i) % n) * ds < 6.5 for c in clear): continue
                for side in sides:
                    s = spot(i, side)[kind]
                    if s is None: continue
                    v = min(200, seen(X, Z, TX, TZ, W[1], W[-1], n, ds, i, side * (W[side][i] + .1))) * far - o * ds * 2.2 - max(0, W[side][i] - 12) * 2 - (0 if kind == "panel" or s[3] & 1 else 25) + (40 if kind == "post" and s[3] >= 2 else 0)
                    if v > top: top, r = v, (i, side, s)
        return r
    K = known(slug, n); L = K.get("lights") or []; L = [L[k] for k in range(0, len(L), 2)]; RP = K.get("realpanels") or []; RP = [(RP[k], RP[k + 1]) for k in range(0, len(RP), 3)]; real = bool(L or RP)
    if RP: want = [(s, 24, sd) for s, sd in RP] + [(s, 24, 0) for s in L if min(min((s - q) % n, (q - s) % n) for q, _ in RP) * ds > 260]
    elif L: want = [(s, 14, 0) for s in L]
    else: m = round(d["len"] / 300); want = [(int((k + .35) * n / m), 60, 0) for k in range(m)]
    want.sort()
    panels = []
    for s, slack, sd in want:
        side = (sd,) if sd else (1, -1); r = best("panel", s, slack, 2 if real else 6, side) or best("panel", s, 60, 5, side) or best("panel", s, 60, 5)
        if r and not any(min((r[0] - p[0]) % n, (p[0] - r[0]) % n) * ds < 20 and p[1] == r[1] for p in panels): panels.append((r[0], r[1], r[2], 0))
    panels = [(*p[:3], k + 1) for k, p in enumerate(sorted(panels, key=lambda p: p[0]))]
    # the posts
    posts = []; pos = [p[0] for p in panels]; far = lambda i: min([min((i - q[0]) % n, (q[0] - i) % n) * ds for q in posts] or [1e9])
    def add(i, slack, kind="", sides=(1, -1), gap=45):
        r = best("post", i, slack, 4, sides, .35, pos)
        if r and far(r[0]) > gap: posts.append((r[0], r[1], r[2], kind))
        return r
    R = K.get("realposts") or []; fin = best("post", 6, 48, 3, (1, -1), .2, pos) or best("post", 6, 140, 5, (1, -1), .1, pos)
    if fin: posts.append((fin[0], fin[1], fin[2], "finish"))
    if R:
        for k in range(0, len(R), 3): add(R[k], 28, R[k + 2], (R[k + 1],), 12) or add(R[k], 60, R[k + 2], (R[k + 1],), 12) or add(R[k], 60, R[k + 2], (1, -1), 12) or (os.environ.get("WHY") and print("  no room", R[k + 2] / 10, round(R[k] * ds), [spot((R[k] + o) % n, R[k + 1]).get("why") for o in (-20, -10, 0, 10, 20)], [spot(R[k], sd)["post"] is not None for sd in (1, -1)]))
    else:
        for p in panels: add(p[0] + 7, 32, "", (p[1],)) or add(p[0] + 7, 60)
        for c in d["corners"]:
            if far(c["i"] - 20) > 85: add(c["i"] - 20, 45)
        for slack in (60, 90, 150, 240):
            o = sorted(q[0] for q in posts)
            for a, b in zip(o, o[1:] + [o[0] + n]):
                m = int((b - a) * ds // 330)
                for q in range(m): add(int(a + (b - a) * (q + 1) / (m + 1)) % n, slack)
    # numbered from the panel before: 7, 7.1, 7.2 …
    first, rest = posts[:1] if fin else [], sorted(posts[1:] if fin else posts, key=lambda q: q[0]); out = []; cnt = {}
    for q in first + rest:
        b = [p for p in panels if p[0] <= q[0] + 8]; k = (b[-1] if b else panels[-1])[3] if panels else 0
        if isinstance(q[3], str) and q[3] != "finish": num = k * 10 + cnt.get(k, 0); cnt[k] = min(9, cnt.get(k, 0) + 1)
        else: num = 0 if q[3] == "finish" else q[3]
        m, gy, deck, big = q[2]; out += [int(q[0]), int(q[1]), round(m * 100), round(gy * 100), round(deck * 100), int(num), int(big)]
    d["panels"] = [v for p in panels for v in (int(p[0]), int(p[1]), round(p[2][0] * 100), round(p[2][1] * 100), p[3] * 10)]; d["posts"] = out; open(f, "w").write(json.dumps(d, separators=(",", ":")))
    o = sorted(q[0] for q in posts); gp = [(b - a) * ds for a, b in zip(o, o[1:] + [o[0] + n])]; pg = [(b - a) * ds for a, b in zip(pos, pos[1:] + [pos[0] + n])]; moved = [min((p[0] - s) % n, (s - p[0]) % n) * ds for p, (s, *_) in zip(panels, want)] if len(panels) == len(want) else []
    print(f"{slug:20s} {'real ' if real else 'made '} panels {len(panels):2d} of {len(want):2d}, {min(pg):3.0f}-{max(pg):3.0f} m apart, moved {max(moved or [-1]):3.0f} m at most, {sum(p[2][1] > 2.5 for p in panels):2d} over a street wall; posts {len(posts):2d} ({sum(not q[2][3] & 1 for q in posts)} narrow, {sum(q[2][3] >= 2 for q in posts)} at the barrier), {min(gp):3.0f}-{max(gp):3.0f} m apart, finish {'yes at ' + str(round(fin[0] * ds)) if fin else 'NO'}", flush=True)
if __name__ == "__main__":
    for s in sys.argv[1:] or sorted(os.listdir(T)): place(s)
