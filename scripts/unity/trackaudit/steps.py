"""Looks for steps in the solid ground between the barriers (and under the Tecpro): where a wheel rolling along or across would
drop or climb more than 12 cm at once. The car's springs used to throw it over ones like that.   python3 steps.py [slug …]"""
import json, os, sys, numpy as np
from audit import T, Path, load
def grid(slug, step=.5):
    d = json.load(open(f"{T}{slug}/{slug}.track.json")); g, parts = load(slug); tr = Path(d["x"], d["y"], d["z"]); L = next(w for w in d["walls"] if w["name"] == "RL_Wall_L"); sg = np.sign(np.median(tr.at(np.c_[L["x"], L["y"], L["z"]].astype(float))[1]))
    tris = np.concatenate([t for _, _, n, t in parts if n.startswith("rl_ground") and not n.startswith("rl_ground_line")]); n = d["n"]; O = np.arange(-30, 30 + step / 2, step); wl, wr = np.array(d["wallL"], float), np.array(d["wallR"], float)
    soft = [np.array(d[k]) > 0 for k in ("tecL", "tecR")]; lim = [wl + np.where(soft[0], 1.4, -.2), wr + np.where(soft[1], 1.4, -.2)]
    P = tr.P; nx, nz = tr.t[:, 1] * sg, -tr.t[:, 0] * sg; X = P[:, :1] + nx[:, None] * O; Z = P[:, 1:] + nz[:, None] * O; ok = np.where(O >= 0, O <= lim[0][:, None], -O <= lim[1][:, None]); Y = np.full(X.shape, -99.); y0 = tr.y[:, None]
    # every triangle's points on a 25 cm net, put into a hash of the query points' cells
    cell = .5; idx = {}; ii, jj = np.nonzero(ok)
    for a, b, kx, kz in zip(ii, jj, np.floor(X[ii, jj] / cell).astype(int), np.floor(Z[ii, jj] / cell).astype(int)): idx.setdefault((kx, kz), []).append((a, b))
    c = tris.mean(1); rad = np.sqrt(((tris - c[:, None]) ** 2).sum(2)).max(1); dd, _ = tr.tree.query(c[:, [0, 2]]); tris = tris[dd < rad + 31]
    for A, B, C in tris:
        x0, x1 = min(A[0], B[0], C[0]), max(A[0], B[0], C[0]); z0, z1 = min(A[2], B[2], C[2]), max(A[2], B[2], C[2]); D = (B[2] - C[2]) * (A[0] - C[0]) + (C[0] - B[0]) * (A[2] - C[2])
        if abs(D) < 1e-9: continue
        for kx in range(int(np.floor(x0 / cell)), int(np.floor(x1 / cell)) + 1):
            for kz in range(int(np.floor(z0 / cell)), int(np.floor(z1 / cell)) + 1):
                for a, b in idx.get((kx, kz), ()):
                    x, z = X[a, b], Z[a, b]; l1 = ((B[2] - C[2]) * (x - C[0]) + (C[0] - B[0]) * (z - C[2])) / D; l2 = ((C[2] - A[2]) * (x - C[0]) + (A[0] - C[0]) * (z - C[2])) / D
                    if l1 > -1e-6 and l2 > -1e-6 and l1 + l2 < 1 + 1e-6:
                        y = l1 * A[1] + l2 * B[1] + (1 - l1 - l2) * C[1]
                        if y0[a, 0] - 3 < y < y0[a, 0] + 3 and y > Y[a, b]: Y[a, b] = y
    Y[~ok] = np.nan; Y[Y < -90] = np.nan; return d, O, Y, ok
def steps(slug):
    d, O, Y, ok = grid(slug); out = []
    for name, D in (("across", np.abs(np.diff(Y, axis=1)) - .09), ("along", np.abs(np.diff(Y, axis=0)) - np.abs(np.diff(np.array(d["y"], float)))[:, None] - .09)):
        q = np.argwhere(D > .06)
        if not len(q): continue
        i = np.unique(q[:, 0]); cut = np.flatnonzero(np.diff(i) > 8) + 1
        for r in np.split(i, cut): m = (q[:, 0] >= r[0]) & (q[:, 0] <= r[-1]); o = O[q[m, 1]]; out.append((name, int(r[0]), int(r[-1]), float(o.min()), float(o.max()), round(float(np.nanmax(D[r[0]:r[-1] + 1])) + .09, 2), int(m.sum())))
    hole = np.isnan(Y) & ok; return d, out, int(hole.sum())
if __name__ == "__main__":
    for s in sys.argv[1:] or sorted(os.listdir(T)):
        d, out, h = steps(s); print(f"== {s}: {len(out)} places with a step, {h} points with no ground", flush=True)
        for q in sorted(out, key=lambda q: -q[5])[:14]: print("  ", q[0], f"{q[1]}-{q[2]}", f"{q[3]:.1f}..{q[4]:.1f} m left", f"{q[5]*100:.0f} cm", q[6], "points")
