#!/usr/bin/env python3
"""Where the FIA's light panels really stand, put on our circuits.

    python3 lights.py <folder of MultiViewer circuit files> [--write]

The files are MultiViewer's (the same data FastF1 reads: marshalLights, marshalSectors, and x / y of a real lap). Both outlines are laid on top of
each other (turn, size, place, and where the lap starts), and each light goes to the nearest place on our lap, in order. With --write they go in real.json
as "lights": [sample, side], side 0 for not known. Prints how well each fits."""
import sys, os, json, glob
import numpy as np
from common import real
U = os.path.join(os.path.dirname(__file__), "../../../unity/com.racelimit.game/Tracks")
NAME = {"Losail": "lusail", "Mexico": "mexico-city", "Yas-Marina": "yas-marina-circuit", "Spa-Francorchamps": "spa-francorchamps", "Las-Vegas": "las-vegas", "Monte-Carlo": "monte-carlo"}
def resample(p, n):
    q = np.vstack([p, p[:1]]); d = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]; t = np.linspace(0, d[-1], n, endpoint=False); return np.c_[np.interp(t, d, q[:, 0]), np.interp(t, d, q[:, 1])], d[-1]
def fit(a, b):  # the turn, size and shift (and mirror) that lay a on b
    ma, mb = a.mean(0), b.mean(0); A, B = a - ma, b - mb; u, s, vt = np.linalg.svd(B.T @ A); R = u @ vt; k = s.sum() / (A ** 2).sum(); return k, R, mb - k * R @ ma
def put(T, p): k, R, t = T; return k * (R @ p.T).T + t
def near(P, q): d = ((P[None] - q[:, None]) ** 2).sum(2); j = d.argmin(1); return j, np.sqrt(d[np.arange(len(q)), j])
out = {}
for f in sorted(glob.glob(os.path.join(sys.argv[1], "*.json"))):
    nm = os.path.basename(f)[:-5]; slug = NAME.get(nm, nm.lower()); tf = os.path.join(U, slug, slug + ".track.json")
    if not os.path.exists(tf): continue
    d = json.load(open(f)); t = json.load(open(tf)); L = d.get("marshalLights") or []
    if not L: print(f"{slug:20s} no lights"); continue
    P = np.c_[t["x"], t["z"]]; n = len(P); M = np.c_[d["x"], d["y"]].astype(float); m, ml = resample(M, 800); p, pl = resample(P, 800); best = None
    for way in (1, -1):
        for sh in range(0, 800, 4):
            a = np.roll(m[::way], sh, axis=0); T = fit(a, p); e = np.sqrt(((put(T, a) - p) ** 2).sum(1).mean())
            if best is None or e < best[0]: best = (e, T, way, sh)
    T = best[1]
    for _ in range(40):  # closer: each place of theirs to the nearest of ours
        q = put(T, m); j, e = near(P, q); ok = e < max(12, np.percentile(e, 85)); T = fit(m[ok], P[j[ok]])
    q = put(T, m); _, e = near(P, q); ll = np.array([[l["trackPosition"]["x"], l["trackPosition"]["y"]] for l in L]); s = put(T, ll); j, off = near(P, s)
    dx = np.roll(P, -2, 0)[j] - np.roll(P, 2, 0)[j]; dx /= np.hypot(*dx.T)[:, None]; r = s - P[j]; lat = r[:, 0] * dx[:, 1] - r[:, 1] * dx[:, 0]
    o = np.argsort(j); gaps = np.diff(np.r_[j[o], j[o][0] + n]) * pl / n; num = [L[k]["number"] for k in o]
    print(f"{slug:20s} {len(L):2d} lights, outlines {np.median(e):4.1f} m apart (90%: {np.percentile(e,90):4.1f}), {1/T[0]:5.2f} to a metre, mirror {np.linalg.det(T[1])<0}, lights {np.median(off):4.1f} m off the middle (most {off.max():4.1f}), {gaps.min():3.0f}-{gaps.max():3.0f} m apart, in order {sum((b-a)%len(L)==1 for a,b in zip(num,num[1:]+num[:1]))}/{len(L)}; lat {' '.join(f'{v:.0f}' for v in lat[:8])}")
    out[slug] = [[int(j[k]), 0] for k in o]
    if "--write" in sys.argv: real(slug, n, lights=[v for k in o for v in (int(j[k]), 0)])
