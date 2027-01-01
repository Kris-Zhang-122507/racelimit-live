"""Surfaces that lie exactly on top of each other in the exported circuits (they flicker): square metres by pair of materials, with
the three biggest places (x, height, z, and the nearest metre of the lap).   python3 zfight.py [slug …] [-t 0.006] [-all]"""
import sys, os, subprocess, json, numpy as np
from audit import load, T
from scipy.spatial import cKDTree
H = os.path.dirname(os.path.abspath(__file__)); EXE = "/tmp/zfight"
def scan(slug, th, every):
    g, parts = load(slug); names = [m.get("name") or "#%d %s" % (i, "".join("%02x" % round(255 * c) for c in m.get("pbrMetallicRoughness", {}).get("baseColorFactor", [1, 1, 1])[:3])) for i, m in enumerate(g["materials"])]; rec = np.dtype([("m", "<i4"), ("d", "<i4"), ("v", "<f4", 9)]); out = []
    for me, mi, name, tri in parts:
        if not every and name.startswith(("rl_ground", "rl_tree", "rl_leaf", "rl_plant", "rl_rubber")): continue
        r = np.zeros(len(tri), rec); r["m"] = mi; r["d"] = bool(g["materials"][mi].get("doubleSided")); r["v"] = tri.reshape(-1, 9); out.append(r)
    f = f"/tmp/zf_{slug}.bin"; np.concatenate(out).tofile(f); q = subprocess.run([EXE, f, str(th)], capture_output=True, text=True).stdout; os.remove(f)
    d = json.load(open(f"{T}{slug}/{slug}.track.json")); tr = cKDTree(np.c_[d["x"], d["z"]]); res = []
    for l in q.splitlines():
        w = l.split(); ex = [tuple(map(float, e.split(","))) for e in w[4:]]; res.append((float(w[2]), int(w[3]), names[int(w[0])], names[int(w[1])], [(e[0], e[1], e[2], e[3], int(tr.query([e[1], e[3]])[1]), round(float(tr.query([e[1], e[3]])[0])), e[4:]) for e in ex]))
    return sorted(res, reverse=True)
if __name__ == "__main__":
    av = sys.argv[1:]; th = .006; every = "-all" in av
    if "-t" in av: k = av.index("-t"); th = float(av[k + 1]); av = av[:k] + av[k + 2:]
    if not os.path.exists(EXE) or os.path.getmtime(EXE) < os.path.getmtime(H + "/zfight.cpp"): subprocess.check_call(["g++", "-O2", "-std=c++17", "-o", EXE, H + "/zfight.cpp"])
    for s in [a for a in av if a[0] != "-"] or sorted(os.listdir(T)):
        r = scan(s, th, every); print(f"== {s}: {sum(x[0] for x in r):.0f} m2")
        for a, n, m1, m2, ex in r[:14]: print(f"  {a:8.1f} m2 {n:5d}x  {m1} / {m2}   " + "  ".join(f"[{e[0]} at {e[1]:.0f},{e[2]:.1f},{e[3]:.0f} s{e[4]} {e[5]}m n{e[6][0]:.0f},{e[6][1]:.0f},{e[6][2]:.0f}]" for e in ex))
