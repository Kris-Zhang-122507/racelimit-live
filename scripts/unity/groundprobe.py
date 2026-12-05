# What Unity's wheels feel: the height of the solid ground under any point of a circuit exported for Unity
# (every rl_ground_* piece of the .glb, plus the invisible "safety ground" TrackInfo.cs adds), checked along
# the paths a car drives. Finds steps (bumps) and spots where the ground pokes up (launch ramps).
#
#   python3 scripts/unity/groundprobe.py <slug> [--safety off]
#
# Needs: pip install trimesh numpy
import sys, json, math, numpy as np, trimesh

ROOT = __file__.rsplit("/scripts/", 1)[0] + "/unity/com.racelimit.game/Tracks/"

class Ground:
    """triangles bucketed on a 2 m grid (x, z) so the height under a point is quick to find"""
    def __init__(self, tris, kinds):
        self.T = tris; self.K = kinds; self.cell = 2.0
        mn = tris[:, :, [0, 2]].min(1); mx = tris[:, :, [0, 2]].max(1)
        a = np.floor(mn / self.cell).astype(np.int64); b = np.floor(mx / self.cell).astype(np.int64)
        self.grid = {}
        for t in range(len(tris)):
            if (b[t] - a[t]).max() > 40: continue                # (huge flat pieces: skipped, the terrain covers them)
            for i in range(a[t, 0], b[t, 0] + 1):
                for j in range(a[t, 1], b[t, 1] + 1): self.grid.setdefault((i, j), []).append(t)
    def heights(self, x, z):
        """every surface height under (x, z), with its kind, highest first"""
        out = []
        for t in self.grid.get((math.floor(x / self.cell), math.floor(z / self.cell)), ()):
            A, B, C = self.T[t]
            d = (B[2] - C[2]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[2] - C[2])
            if abs(d) < 1e-9: continue
            l1 = ((B[2] - C[2]) * (x - C[0]) + (C[0] - B[0]) * (z - C[2])) / d
            l2 = ((C[2] - A[2]) * (x - C[0]) + (A[0] - C[0]) * (z - C[2])) / d
            l3 = 1 - l1 - l2
            if l1 < -1e-6 or l2 < -1e-6 or l3 < -1e-6: continue
            out.append((l1 * A[1] + l2 * B[1] + l3 * C[1], self.K[t]))
        out.sort(key=lambda h: -h[0])
        return out
    def under(self, x, z, y0):
        """what a wheel's ray from y0 down hits first (Unity raycasts from the wheel's top, ~0.5 m up)"""
        for h, k in self.heights(x, z):
            if h <= y0: return h, k
        return None, None

def load(slug, safety=True):
    d = json.load(open(ROOT + slug + "/" + slug + ".track.json"))
    sc = trimesh.load(ROOT + slug + "/" + slug + ".glb", force="scene")
    tris, kinds = [], []
    for node in sc.graph.nodes_geometry:
        T, gname = sc.graph.get(node); g = sc.geometry[gname]
        mn = getattr(getattr(g.visual, "material", None), "name", "") or ""
        if not mn.startswith("rl_ground_") or mn.startswith("rl_ground_line"): continue   # (lines aren't solid in Unity: TrackInfo.cs)
        m = g.copy(); m.apply_transform(T)
        tris.append(m.vertices[m.faces]); kinds += [mn[10:]] * len(m.faces)
    if safety:
        st = safety_ground(d); tris.append(st); kinds += ["SAFETY"] * len(st)
    return d, Ground(np.concatenate(tris).astype(np.float64), kinds)

def safety_ground(d):
    """TrackInfo.BuildSafetyGround, in the export's own coordinates"""
    n = d["n"]; X, Y, Z = np.array(d["x"]), np.array(d["y"]), np.array(d["z"])
    fx = np.roll(X, -1) - np.roll(X, 1); fz = np.roll(Z, -1) - np.roll(Z, 1); L = np.hypot(fx, fz); fx /= L; fz /= L
    lx, lz = fz, -fx   # left of the direction of travel in the export frame (checked: RL_Wall_L lies on this side)
    # check the sign against the data's own left: wallL is measured to the left
    tris = []
    def band(fo, fy, to, ty, below):
        for i in range(n):
            j = (i + 1) % n
            P = lambda k, o, y: (X[k] + lx[k] * o, y - below, Z[k] + lz[k] * o)
            a, b, c, e = P(i, fo(i), fy(i)), P(i, to(i), ty(i)), P(j, fo(j), fy(j)), P(j, to(j), ty(j))
            tris.append((a, b, c)); tris.append((b, e, c))
    h = d["half"]; E = lambda key: (lambda i: d[key][i])
    c0 = lambda i: 0.0; cy = lambda i: Y[i]
    band(c0, cy, lambda i: h + 0.5, E("edgeL"), 0.25)
    band(lambda i: -h - 0.5, E("edgeR"), c0, cy, 0.25)
    rL = lambda i: min(max(h + 1, d["wallL"][i] + 2), max(h + 1, d["reachL"][i])) if "reachL" in d else max(h + 1, d["wallL"][i] + 2)
    rR = lambda i: min(max(h + 1, d["wallR"][i] + 2), max(h + 1, d["reachR"][i])) if "reachR" in d else max(h + 1, d["wallR"][i] + 2)
    band(lambda i: h + 0.5, E("edgeL"), rL, E("outL"), 0.35)
    band(lambda i: -rR(i), E("outR"), lambda i: -h - 0.5, E("edgeR"), 0.35)
    if d.get("hasPit"):
        PX, PY, PZ = map(np.array, (d["pitX"], d["pitY"], d["pitZ"])); m = len(PX)
        for i in range(m - 1):
            pts = []
            for k in (i, i + 1):
                a, b = max(0, k - 1), min(m - 1, k + 1); f = np.array([PX[b] - PX[a], PZ[b] - PZ[a]]); f /= np.linalg.norm(f)
                l = np.array([-f[1], f[0]])
                pts.append(((PX[k] + l[0] * 4.5, PY[k] - 0.35, PZ[k] + l[1] * 4.5), (PX[k] - l[0] * 4.5, PY[k] - 0.35, PZ[k] - l[1] * 4.5)))
            (a, b), (c, e) = pts
            tris.append((a, c, b)); tris.append((b, c, e))
    return np.array(tris)

def path_check(G, pts, kink_cm=3.0, lift=0.5, label=""):
    """drive along pts (x, y, z of the path's centre, evenly spaced): report bumps — where the ground's height
    bends sharply (second difference over three samples > kink_cm), not just where it slopes — and gaps"""
    hs, ks = [], []; prev = None
    for k, (x, y, z) in enumerate(pts):
        h, kind = G.under(x, z, (prev if prev is not None else y) + lift)
        hs.append(h); ks.append(kind); prev = h
    res = []
    for k in range(1, len(pts) - 1):
        if hs[k] is None: res.append((k, None, None)); continue
        if hs[k - 1] is None or hs[k + 1] is None: continue
        # (the change of slope between the two steps, × 0.5 m: the samples aren't evenly spaced — dense() splits each
        # segment into whole steps — and on a steep hill uneven spacing alone would look like a bump)
        d0 = math.hypot(pts[k][0] - pts[k - 1][0], pts[k][2] - pts[k - 1][2]); d1 = math.hypot(pts[k + 1][0] - pts[k][0], pts[k + 1][2] - pts[k][2])
        if d0 < 0.05 or d1 < 0.05: continue
        c = ((hs[k + 1] - hs[k]) / d1 - (hs[k] - hs[k - 1]) / d0) * 0.5 * 100
        if abs(c) > kink_cm: res.append((k, round(c, 1), (ks[k - 1] or "") + " → " + (ks[k + 1] or "")))
    # (one bump shows as two or three neighbouring samples: keep the biggest of each cluster)
    out = []
    for r in res:
        if out and r[1] is not None and out[-1][1] is not None and r[0] - out[-1][0] <= 3:
            if abs(r[1]) > abs(out[-1][1]): out[-1] = r
        else: out.append(r)
    return out

def dense(P, step=0.25):
    out = []
    for a, b in zip(P[:-1], P[1:]):
        n = max(1, int(np.linalg.norm(np.subtract(b, a)) / step))
        for k in range(n): out.append(tuple(np.add(a, np.multiply(np.subtract(b, a), k / n))))
    out.append(tuple(P[-1])); return out

def offset_path(xs, ys, zs, off):
    P = np.c_[xs, ys, zs]; f = np.gradient(P[:, [0, 2]], axis=0); f /= np.linalg.norm(f, axis=1)[:, None]
    l = np.c_[f[:, 1], -f[:, 0]]
    return [(P[i, 0] + l[i, 0] * off, P[i, 1], P[i, 2] + l[i, 1] * off) for i in range(len(P))]

def report(d, G, track_too=True):
    found = []
    if d.get("hasPit"):
        for off in (-1.5, 0, 1.5):
            pts = dense(offset_path(d["pitX"], d["pitY"], d["pitZ"], off))
            for k, dy, what in path_check(G, pts):
                found.append(("pit lane %+.1f m" % off, k * 0.25, dy, what))
    if track_too:
        X, Y, Z, line = map(np.array, (d["x"], d["y"], d["z"], d["line"]))
        for off in ("line", -4, 0, 4):
            o = line if off == "line" else np.full(len(X), float(off))
            P = []
            f = np.c_[np.roll(X, -1) - np.roll(X, 1), np.roll(Z, -1) - np.roll(Z, 1)]; f /= np.linalg.norm(f, axis=1)[:, None]
            for i in range(len(X)): P.append((X[i] + f[i, 1] * o[i], Y[i], Z[i] - f[i, 0] * o[i]))
            P.append(P[0])
            for k, dy, what in path_check(G, dense(P, 0.5)):
                found.append(("track " + (off if isinstance(off, str) else "%+d m" % off), k * 0.5, dy, what))
    return found

if __name__ == "__main__" and len(sys.argv) > 1:
    slug = sys.argv[1]; safety = "--safety" not in sys.argv or sys.argv[sys.argv.index("--safety") + 1] != "off"
    d, G = load(slug, safety)
    print(slug, "triangles", len(G.T))
    out = report(d, G, "--pit-only" not in sys.argv)
    for where, m, dy, what in out[:60]: print("%-18s %7.1f m  %s cm  %s" % (where, m, dy if dy is not None else "NO GROUND", what or ""))
    print(len(out), "problems")

def step_map(d, G, every=1, lat_step=0.5, thresh_cm=10.0):
    """every drivable bit of ground, out to the barriers: where it steps (lateral neighbours, or a kink along the
    lap), with the track sample it's beside. Returns [(i, offset, step_cm, kinds)]"""
    X, Y, Z = map(np.array, (d["x"], d["y"], d["z"])); n = len(X)
    f = np.c_[np.roll(X, -1) - np.roll(X, 1), np.roll(Z, -1) - np.roll(Z, 1)]; f /= np.linalg.norm(f, axis=1)[:, None]
    lx, lz = f[:, 1], -f[:, 0]
    wl, wr = np.array(d["wallL"]), np.array(d["wallR"])
    rows = {}
    out = []
    for i in range(0, n, every):
        offs = np.arange(-min(wr[i], 30) + 0.4, min(wl[i], 30) - 0.4, lat_step)
        hs = []
        for o in offs:
            h, k = G.under(X[i] + lx[i] * o, Z[i] + lz[i] * o, Y[i] + 1.2)
            hs.append((h, k))
        for a in range(1, len(hs)):
            (h0, k0), (h1, k1) = hs[a - 1], hs[a]
            if h0 is None or h1 is None: continue
            if abs(h1 - h0) * 100 > thresh_cm: out.append((i, round(float(offs[a]), 1), round((h1 - h0) * 100, 1), k0 + "|" + k1))
        rows[i] = (offs, hs)
    # along the lap: the second difference at each offset (a kink of more than thresh)
    keys = sorted(rows)
    for a in range(1, len(keys) - 1):
        i0, i1, i2 = keys[a - 1], keys[a], keys[a + 1]
        o1, h1 = rows[i1]
        for m, o in enumerate(o1):
            try:
                ha = rows[i0][1][list(rows[i0][0]).index(o)][0]; hc = rows[i2][1][list(rows[i2][0]).index(o)][0]
            except ValueError: continue
            hb = h1[m][0]
            if None in (ha, hb, hc): continue
            c = (ha - 2 * hb + hc) * 100
            if abs(c) > thresh_cm: out.append((i1, round(float(o), 1), round(c, 1), "kink " + h1[m][1]))
    return out
