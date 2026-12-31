"""Looks through the exported circuits for anything solid standing where cars drive: scenery (buildings, stands, posts,
garages…) in the road, the run-off or the pit lane, and collision walls across either. Reads the .glb and .track.json the
game loads, so it checks what ships.   python3 audit.py [slug …] [-json out.json]     Needs numpy, scipy."""
import json, struct, sys, os
import numpy as np
from scipy.spatial import cKDTree
T = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../unity/com.racelimit.game/Tracks/")
CT = {5120: np.int8, 5121: np.uint8, 5122: np.int16, 5123: np.uint16, 5125: np.uint32, 5126: np.float32}; NC = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4}
LOW, HIGH = .3, 4.0   # (how far above the road counts: over a kerb, under a bridge)
def load(slug):
    b = open(f"{T}{slug}/{slug}.glb", "rb").read(); n = struct.unpack("<I", b[12:16])[0]; g = json.loads(b[20:20 + n]); off = 20 + n + 8
    def acc(i):
        a = g["accessors"][i]; bv = g["bufferViews"][a["bufferView"]]; o = off + bv.get("byteOffset", 0) + a.get("byteOffset", 0); d = np.dtype(CT[a["componentType"]]); c = NC[a["type"]]; st = bv.get("byteStride", d.itemsize * c)
        if st == d.itemsize * c: v = np.frombuffer(b, d, a["count"] * c, o).reshape(-1, c)
        else: v = np.ndarray((a["count"], c), d, b, o, (st, d.itemsize)).copy()
        if a.get("normalized"): v = v / np.iinfo(d).max
        return v
    out = []
    def mat(nd):
        if "matrix" in nd: return np.array(nd["matrix"]).reshape(4, 4).T
        m = np.eye(4); x, y, z, w = nd.get("rotation", (0, 0, 0, 1)); s = nd.get("scale", (1, 1, 1))
        m[:3, :3] = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]) * np.array(s); m[:3, 3] = nd.get("translation", (0, 0, 0)); return m
    def walk(i, M):
        nd = g["nodes"][i]; M = M @ mat(nd)
        if "mesh" in nd:
            for pr in g["meshes"][nd["mesh"]]["primitives"]:
                p = acc(pr["attributes"]["POSITION"]).astype(float); ix = acc(pr["indices"]).ravel() if "indices" in pr else np.arange(len(p)); mi = pr.get("material", -1)
                out.append((nd["mesh"], mi, g["materials"][mi].get("name") or "", (p @ M[:3, :3].T + M[:3, 3])[ix.astype(int)].reshape(-1, 3, 3)))
        for c in nd.get("children", []): walk(c, M)
    for r in g["scenes"][0]["nodes"]: walk(r, np.eye(4))
    return g, out
class Path:
    def __init__(s, x, y, z):
        s.P = np.c_[x, z].astype(float); s.y = np.array(y, float); d = np.roll(s.P, -1, 0) - np.roll(s.P, 1, 0); s.t = d / np.maximum(1e-6, np.hypot(*d.T))[:, None]; s.tree = cKDTree(s.P)
    def at(s, q): # (sample, metres to the left, height above the road, metres past the ends)
        d, i = s.tree.query(q[:, [0, 2]]); r = q[:, [0, 2]] - s.P[i]; t = s.t[i]; return i, r[:, 0] * t[:, 1] - r[:, 1] * t[:, 0], q[:, 1] - s.y[i], r[:, 0] * t[:, 0] + r[:, 1] * t[:, 1]
def samples(tri, path, reach, step=.6):
    c = tri.mean(1); rad = np.sqrt(((tri - c[:, None]) ** 2).sum(2)).max(1); d, _ = path.tree.query(c[:, [0, 2]]); tri = tri[d < rad + reach]
    if not len(tri): return np.zeros((0, 3))
    e = np.sqrt(((tri - np.roll(tri, 1, 1)) ** 2).sum(2)).max(1); out = []
    for n in np.unique(np.clip(np.ceil(e / step).astype(int), 1, 160)):
        t = tri[np.clip(np.ceil(e / step).astype(int), 1, 160) == n]; a, b = np.meshgrid(np.arange(n + 1), np.arange(n + 1)); k = a + b <= n; a, b = a[k] / n, b[k] / n
        for q in np.array_split(t, max(1, len(t) * len(a) // 2000000)):
            s = q[:, None, 0] * (1 - a - b)[None, :, None] + q[:, None, 1] * a[None, :, None] + q[:, None, 2] * b[None, :, None]; s = s.reshape(-1, 3); d, _ = path.tree.query(s[:, [0, 2]], distance_upper_bound=reach); out.append(s[np.isfinite(d)])
    return np.concatenate(out)
def runs(idx, n, gap=12):
    if not len(idx): return []
    u = np.unique(idx); cut = np.flatnonzero(np.diff(u) > gap) + 1; return [(int(r[0]), int(r[-1])) for r in np.split(u, cut)]
def audit(slug):
    d = json.load(open(f"{T}{slug}/{slug}.track.json")); g, parts = load(slug); tr = Path(d["x"], d["y"], d["z"]); h = d["half"]; wl, wr = np.array(d["wallL"], float), np.array(d["wallR"], float); pit = Path(d["pitX"], d["pitY"], d["pitZ"]) if d.get("hasPit") else None
    if pit: pit.t[0] = pit.P[1] - pit.P[0]; pit.t[-1] = pit.P[-1] - pit.P[-2]; pit.t /= np.hypot(*pit.t.T)[:, None]
    # (which side is left: the exported wall distances say so for the collision walls)
    L = next(w for w in d["walls"] if w["name"] == "RL_Wall_L"); q = np.c_[L["x"], L["y"], L["z"]].astype(float); sg = np.sign(np.median(tr.at(q)[1])); found = []
    for me, mi, name, tri in parts:
        bad = ~np.isfinite(tri).all((1, 2))
        if bad.any(): print(f'!! {slug}: {bad.sum()} broken triangles (not numbers) in {name}'); tri = tri[~bad]
        if name.startswith("rl_ground"): continue
        s = samples(tri, tr, 22)
        if len(s):
            i, lat, dy, al = tr.at(s); lat *= sg; ok = (dy > LOW) & (dy < HIGH)
            road = ok & (np.abs(lat) < h - .05)
            for a, b in runs(i[road], d["n"]): m = road & (i >= a) & (i <= b); found.append(dict(where="road", mesh=me, mat=mi, name=name, a=a, b=b, lat=[round(float(lat[m].min()), 1), round(float(lat[m].max()), 1)], y=[round(float(dy[m].min()), 1), round(float(dy[m].max()), 1)]))
            off = ok & ~road & (np.where(lat > 0, lat < wl[i] - .5, -lat < wr[i] - .5))
            for a, b in runs(i[off], d["n"]): m = off & (i >= a) & (i <= b); found.append(dict(where="runoff", mesh=me, mat=mi, name=name, a=a, b=b, lat=[round(float(lat[m].min()), 1), round(float(lat[m].max()), 1)], y=[round(float(dy[m].min()), 1), round(float(dy[m].max()), 1)], n=int(m.sum())))
        if pit is None: continue
        s = samples(tri, pit, 4)
        if len(s):
            i, lat, dy, al = pit.at(s); bad = (np.abs(lat) < 2.6) & (dy > LOW) & (dy < 3.2) & (np.abs(al) < 2.2)
            for a, b in runs(i[bad], len(pit.y), 4): m = bad & (i >= a) & (i <= b); found.append(dict(where="pit", mesh=me, mat=mi, name=name, a=a, b=b, lat=[round(float(lat[m].min()), 1), round(float(lat[m].max()), 1)], y=[round(float(dy[m].min()), 1), round(float(dy[m].max()), 1)]))
    for w in d["walls"]:
        q = np.c_[w["x"], w["y"], w["z"]].astype(float); s = np.concatenate([q[:-1] + (q[1:] - q[:-1]) * f for f in np.linspace(0, 1, 9)[:-1]])
        for where, pa, lim in (("wall across road", tr, h - .05), ("wall across pit", pit, 2.6)):
            if pa is None: continue
            i, lat, dy, al = pa.at(s); bad = (np.abs(lat) < lim) & (np.abs(dy) < 2.5) & (np.abs(al) < 2.2)
            for a, b in runs(i[bad], len(pa.y), 6): m = bad & (i >= a) & (i <= b); found.append(dict(where=where, name=w["name"], a=a, b=b, lat=[round(float(lat[m].min() * (sg if pa is tr else 1)), 1), round(float(lat[m].max() * (sg if pa is tr else 1)), 1)]))
    return d, found
if __name__ == "__main__":
    av = sys.argv[1:]; js = None
    if "-json" in av: k = av.index("-json"); js = av[k + 1]; av = av[:k] + av[k + 2:]
    allf = {}
    for slug in av or sorted(os.listdir(T)):
        d, f = audit(slug); allf[slug] = f; f = [q for q in f if q["where"] != "runoff" or q["b"] - q["a"] > 3 or q["n"] > 40]
        print(f"== {slug}: {len(f)}")
        for q in sorted(f, key=lambda q: (q["where"], q["a"])): print("  ", q["where"].ljust(16), f'{q["a"]}-{q["b"]}'.ljust(11), "lat", q["lat"], "y", q.get("y"), "mat", q.get("mat"), q["name"])
    if js: json.dump(allf, open(js, "w"))
