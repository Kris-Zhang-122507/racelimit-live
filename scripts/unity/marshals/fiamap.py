#!/usr/bin/env python3
"""The real marshal posts and light panels, read off the FIA's circuit maps and put on our circuits.

    python3 fiamap.py <folder with <slug>.pdf, the FIA's "Circuit Map" documents> [--write] [slug …]

The maps are drawings, so the road, each post's label (M7.2) and each panel's yellow box have exact places on the page. Our lap is laid over the
drawn road (turn, size, place), and each label goes to the nearest bit of road, on the side it's drawn. Checked against `lights` (lights.py), which come
from somewhere else. Labels drawn as shapes, not text, are read by tesseract. With --write: `realposts` and `realpanels` in real.json,
[sample, side (1 left, -1 right), number x 10] for each (M7.2 is 72; M7B, as at Spa, is 1072); posts.py finds the nearest place with room for them. Needs pdfplumber, scipy, tesseract."""
import sys, os, json, re, subprocess, collections
import numpy as np, pdfplumber
from scipy.spatial import cKDTree
from common import real
T = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../unity/com.racelimit.game/Tracks/")
# The labels on the maps drawn as shapes, read by eye, to put right what tesseract can't
EYE = {"suzuka": "0.5 1 2 3 4 5 6 7.2 7.4 7.6 7.8 8 9 9.5 10 11 12.3 12.5 12.7 13 14 14.3 14.5 14.7 15 15.5 16 18",
  "shanghai": "1 1.3 1.5 1.7 1.8 2 2.7 3 4 4.2 4.4 4.5 5 5.5 6 6.3 6.5 6.7 6.8 7 7.2 7.3 7.4 7.7 7.8 8 8.3 8.5 8.7 9 9.4 10 10.2 10.4 10.7 11 11.6 12 12.3 12.5 12.6 12.7 13 13.1 13.4 13.5 13.7 14.3 14.5 15 16 16.1 16.2 16.5",
  "sakhir": "0.7 1.1 1.3 2 3.3 3.5 3.8 4.1 6 6.3 7.2 8.1 8.5 8.7 9 10 10.2 10.5 10.8 11.4 12.1 12.5 13 13.1 13.5 13.6 13.8 14.1 15.1 15.2",
  "jeddah": "0 1 1.5 2 3.1 3.7 4 5 6 6.3 7.3 8 9 10 12 12.3 12.5 12.8 13 13.3 13.8 14.4 15 16 17 17.7 18.4 18.9 19.7 20 20.5 21.1 21.7 22 23 23.4 24.1 24.5 25 25.2 25.8 26.1 26.4 26.7 27 27.1 27.2 27.4 27.6 27.7"}
# … and a few whose label sits on something else or between two roads: number: (metres round the lap, side)
FIX = {"shanghai": {2: (805, 1), 16: (5152, -1)}, "suzuka": {16: (5330, 1), 9.5: (2640, -1)}, "jeddah": {1.5: (485, 1), 6: (1283, 1), 19.7: (3695, 1), 21.1: (4113, 1), 21.7: (4256, 1)}}
PANELS = {"mexico-city": ([3004, 3176, 3925], []), "suzuka": ([2343], [(13, 3215, 1), (20, 4990, -1)])} # (away with the ones at, and these as well)
def col(c): c = list(c) if isinstance(c, (list, tuple)) else [c]; return tuple(float(v or 0) for v in (c * 3 if len(c) == 1 else c))[:3]
def red(c): r, g, b = col(c); return r > .9 and g < .55 and b < .1
def yellow(c): r, g, b = col(c); return r > .9 and g > .9 and b < .2
def page(f):
    for k, p in enumerate(pdfplumber.open(f).pages):
        if k and p.width < p.height and len(p.curves) > 1500: return k, p
def fit(a, b): ma, mb = a.mean(0), b.mean(0); A, B = a - ma, b - mb; u, s, vt = np.linalg.svd(B.T @ A); D = np.diag([1, -np.sign(np.linalg.det(u @ vt))]); R = u @ D @ vt; k = (s * np.diag(D)).sum() / (A ** 2).sum(); return k, R, mb - k * R @ ma
def put(F, p): return F[0] * (F[1] @ p.T).T + F[2]
def lay(P, C): # our lap P over the drawn road C (our z runs the other way from the page's y, so it's always a mirror of it)
    tr = cKDTree(C); best = None; lo, hi = np.percentile(C, 1, 0), np.percentile(C, 99, 0)
    for r in range(0, 360, 6):
        q = np.radians(r); R = np.array([[np.cos(q), np.sin(q)], [np.sin(q), -np.cos(q)]]); z = P @ R.T; a, b = z.min(0), z.max(0); k = ((hi - lo) / (b - a)).mean(); F = (k, R, (lo + hi) / 2 - k * (a + b) / 2)
        for it in range(25): d, j = tr.query(put(F, P)); ok = d <= np.percentile(d, 90); F = fit(P[ok], C[j[ok]])
        q = put(F, P); e = np.percentile(tr.query(q)[0], 90) + np.percentile(cKDTree(q).query(C)[0], 80)
        if best is None or e < best[0]: best = (e, F)
    F = best[1] # finer: to the middle of the drawn road
    for it in range(40):
        q = put(F, P); t = np.roll(q, -2, 0) - np.roll(q, 2, 0); t /= np.hypot(*t.T)[:, None]; n = np.c_[-t[:, 1], t[:, 0]]; d, j = cKDTree(q).query(C); ok = d < 4; m = np.zeros(len(P)); c = np.zeros(len(P)); la = ((C - q[j]) * n[j]).sum(1); np.add.at(m, j[ok], la[ok]); np.add.at(c, j[ok], 1); w = 12; m, c = (np.convolve(np.r_[v[-w:], v, v[:w]], np.ones(2 * w + 1), "valid") for v in (m, c)); g = c > 0; F = fit(P[g], (q + n * (m / np.maximum(1, c))[:, None])[g])
    return best[0], F
def groups(B, gap): # boxes that (nearly) touch, as one
    B = [list(b) for b in B]; ch = True
    while ch:
        ch = False; out = []
        for b in B:
            for o in out:
                if b[0] < o[2] + gap[0] and b[2] > o[0] - gap[0] and b[1] < o[3] + gap[1] and b[3] > o[1] - gap[1]: o[:] = [min(o[0], b[0]), min(o[1], b[1]), max(o[2], b[2]), max(o[3], b[3])]; ch = True; break
            else: out.append(b)
        B = out
    return B
def labels(f, k, p):
    H = p.height; posts, panels = [], []; ys = [(o["x0"], o["top"], o["x1"], o["bottom"]) for o in p.curves + p.rects if o.get("fill") and yellow(o.get("non_stroking_color")) and 5 < o["x1"] - o["x0"] < 40 or o["object_type"] == "curve" and yellow(o.get("non_stroking_color"))]; ys = [b for b in groups(ys, (.3, .3)) if 4 < b[2] - b[0] < 24 and 2.5 < b[3] - b[1] < 12]
    if len(p.chars) > 300:
        W = p.filter(lambda o: o["object_type"] == "char" and red(o["non_stroking_color"])).extract_words(x_tolerance=1.2, y_tolerance=1.5)
        for w in W:
            b = (w["x0"], w["top"], w["x1"], w["bottom"]); t = w["text"]
            for m in re.finditer(r"(?:MP?)(\d+(?:\.\d+)?)([A-H]?)", t): u = (b[2] - b[0]) / len(t); posts.append((float(m[1]) + (0.1001 * (ord(m[2]) - 64) if m[2] else 0), (b[0] + u * m.start(), b[1], b[0] + u * m.end(), b[3])))
            if re.fullmatch(r"\d{1,2}", t): panels.append((int(t), b))
        return posts, panels, ys
    R = [(o["x0"], o["top"], o["x1"], o["bottom"]) for o in p.curves if o.get("fill") and red(o["non_stroking_color"]) or o.get("fill") and red(o.get("stroking_color")) and not o.get("stroke")]; R = [b for b in R if b[3] - b[1] < 9 and b[2] - b[0] < 9 and b[1] > 130]; G = [b for b in groups(R, (3.1, .2)) if b[3] - b[1] > 1.2 and b[2] - b[0] < 34]; png = f"/tmp/fm_{os.path.basename(f)[:-4]}"; Z = 600
    subprocess.run(["pdftoppm", "-r", str(Z), "-f", str(k + 1), "-l", str(k + 1), "-png", "-singlefile", f, png], check=True); from PIL import Image; im = Image.open(png + ".png").convert("RGB"); s = Z / 72
    for b in G:
        c = ((b[0] + b[2]) / 2, (b[1] + b[3]) / 2); pan = any(y[0] - 1 < c[0] < y[2] + 1 and y[1] - 1 < c[1] < y[3] + 1 for y in ys); a = np.asarray(im.crop([int((b[0] - .3) * s), int((b[1] - .3) * s), int((b[2] + .3) * s), int((b[3] + .3) * s)])).astype(int); ink = (a[:, :, 0] > 140) & (a[:, :, 1] < 130) & (a[:, :, 2] < 130); g = Image.fromarray(np.where(ink, 0, 255).astype("uint8")); h = 60 / g.height; g = g.resize((max(1, int(g.width * h)), 60)); q = Image.new("L", (g.width + 60, 120), 255); q.paste(g, (30, 30)); q.save("/tmp/fm_c.png")
        def read(psm, img): return subprocess.run(["tesseract", img, "-", "--psm", str(psm), "-c", "tessedit_char_whitelist=" + ("0123456789" if pan else "MP.0123456789")], capture_output=True, text=True).stdout.strip().replace(" ", "")
        want = r"\d{1,2}" if pan else r"M+P?\.?\d{1,2}(\.\d)?"; t = ""
        for psm, th in ((7, 60), (8, 60), (7, 44), (8, 90), (13, 60), (7, 34)):
            g2 = g.resize((max(1, g.width * th // 60), th), Image.LANCZOS); q = Image.new("L", (g2.width + 60, th + 60), 255); q.paste(g2, (30, 30)); q.save("/tmp/fm_c.png"); u = read(psm, "/tmp/fm_c.png"); t = t or u
            if re.fullmatch(want, u) and (pan or "." in u or len(re.sub(r"\D", "", u)) < 3): t = u; break
        if pan: panels.append((int(re.sub(r"\D", "", t) or 0), b))
        elif b[2] - b[0] > 4.5: m = re.search(r"M+P?\.?(\d+(?:\.\d+)?)", t); m = m or re.fullmatch(r"(\d{1,2}\.\d)", t); posts.append((float(m[1]) if m else -1, b, t))
    return posts, panels, ys
def main():
    a = [v for v in sys.argv[1:] if not v.startswith("-")]; D = a[0]
    for s in a[1:] or sorted(os.listdir(T)):
        f = f"{D}/{s}.pdf"; tf = f"{T}{s}/{s}.track.json"
        if not os.path.exists(f): print(s, "no map"); continue
        d = json.load(open(tf)); P = np.c_[d["x"], d["z"]].astype(float); n = len(P); ds = d["len"] / n; k, p = page(f); H = p.height; st = max(1, n // 1200); C = collections.defaultdict(list)
        for o in p.curves + p.lines + p.rects:
            if not o.get("fill") or o["x1"] - o["x0"] > 15 or o["bottom"] - o["top"] > 15 or o["top"] < 160 or o["bottom"] > H - 75: continue
            c = col(o["non_stroking_color"])
            if max(c) - min(c) < .05 and (.7 < c[0] < .88 or .47 < c[0] < .52): C[round(c[0], 2)].append(((o["x0"] + o["x1"]) / 2, H - (o["top"] + o["bottom"]) / 2))
        best = None; C = {c: q for c, q in C.items() if len(q) >= 250}; C[0] = sum(C.values(), [])
        for c, q in C.items():
            if len(q) > 8000: q = q[::2]
            e, F = lay(P[::st], np.array(q)); 
            if best is None or e < best[0]: best = (e, F, c, len(q))
        e, F, c, m = best; Q = put(F, P); tr = cKDTree(Q); t = np.roll(Q, -2, 0) - np.roll(Q, 2, 0); t /= np.hypot(*t.T)[:, None]; scale = 1 / F[0]
        posts, panels, ys = labels(f, k, p)
        def where(b): # the nearest bit of road to the label's box, and its side
            x = np.clip(np.linspace(b[0], b[2], 9), b[0], b[2]); y = H - np.linspace(b[1] , b[3], 5); g = np.array([(u, v) for u in x for v in y]); r, j = tr.query(g); i = j[r.argmin()]; cx = np.array([(b[0] + b[2]) / 2, H - (b[1] + b[3]) / 2]); v = cx - Q[i]; return int(i), 1 if t[i, 0] * v[1] - t[i, 1] * v[0] > 0 else -1, r.min() * scale
        def sort_out(Q): # a label between two bits of road belongs to the one its number says
            A = [(num, b, where(b)) for num, b, *_ in Q]
            for it in range(2):
                R = []
                for num, b, w in A:
                    c = np.array([(b[0] + b[2]) / 2, H - (b[1] + b[3]) / 2]); dd = np.hypot(*(Qs - c).T) * scale; o = sorted((q for q in A if q[1] is not b and q[0] >= 0), key=lambda q: abs(q[0] - num))[:4]
                    if num < 0 or len(o) < 4 or dd.min() > 200: R.append((num, b, w)); continue
                    off = sorted(((q[2][0] - w[0] + n / 2) % n - n / 2) * ds for q in o); md = (off[1] + off[2]) / 2
                    if abs(md) < 750: R.append((num, b, w)); continue
                    i2 = int(w[0] + md / ds) % n; k = (i2 + np.arange(-int(450 / ds), int(450 / ds))) % n; j = k[dd[k].argmin()]
                    if dd[j] < dd.min() + 90: v = c - Qs[j]; w = (int(j), 1 if t[j, 0] * v[1] - t[j, 1] * v[0] > 0 else -1, dd[j])
                    R.append((num, b, w))
                A = R
            return [(num, *w) for num, b, w in A]
        Qs = Q
        if s in EYE:
            E = [float(v) for v in EYE[s].split()]; seen = {}; left = []
            for q in posts:
                if q[0] in E and q[0] not in seen: seen[q[0]] = q
                elif where(q[1])[2] < 170: left.append(q)
            for num in E:
                if num in seen or not left: continue
                lo, hi = max([v for v in seen if v < num], default=None), min([v for v in seen if v > num], default=None); at_ = [where(seen[v][1])[0] for v in (lo, hi) if v is not None]; mid = at_[0] if len(at_) < 2 else at_[0] + ((at_[1] - at_[0]) % n if (at_[1] - at_[0]) % n < n / 2 else 0) * (num - lo) / (hi - lo); dd = [np.hypot(*(Q[int(mid) % n] - ((q[1][0] + q[1][2]) / 2, H - (q[1][1] + q[1][3]) / 2))) * scale for q in left]; j = int(np.argmin(dd))
                if dd[j] < 420: seen[num] = (num, left.pop(j)[1])
            posts = list(seen.values()); print("   by eye: not found", [v for v in E if v not in seen], "left over", [q[2] for q in left])
        ps = sort_out(posts); pn = [(v, *where(b)) for v, b in panels] if s in EYE else sort_out(panels); far = 130
        ps = [q for q in ps if q[0] not in FIX.get(s, {})] + [(v, int(m / ds), sd, 0) for v, (m, sd) in FIX.get(s, {}).items()]; away, more = PANELS.get(s, ([], [])); pn = [q for q in pn if all(abs(q[1] * ds - a) > 30 for a in away)] + [(v, int(m / ds), sd, 0) for v, m, sd in more]
        ps = [(q[0] / 10 if q[0] > 40 else q[0], *q[1:]) for q in ps]; ps = [q for k_, q in enumerate(ps) if not any(o[0] == q[0] and min((o[1] - q[1]) % n, (q[1] - o[1]) % n) * ds < 150 for o in ps[:k_])]; ps = [q for q in ps if q[3] < far]; pn = [q for q in pn if q[3] < far]; ps.sort(key=lambda q: q[1]); pn.sort(key=lambda q: q[1]); L = real(s, n).get("lights") or []; L = L[::2]; near = [min((min((q[1] - v) % n, (v - q[1]) % n) * ds for v in L), default=-1) for q in pn]
        seq = [q[0] for q in pn]; good = sum((y - x) in (1, 1 - max(seq or [0])) for x, y in zip(seq, seq[1:] + seq[:1]))
        print(f"{s:20s} road {c} x{m}, fits to {e * scale:4.1f} m, {scale:4.1f} m a point | {len(ps):2d} posts ({sum(q[0] < 0 for q in ps)} unread), {len(pn):2d} panels in order {good}, {np.median(near) if near else -1:3.0f} m from the other map's (most {max(near or [-1]):3.0f})"); odd = [f"{b[0]:g}@{b[1] * ds:.0f}" for a, b, c in zip(ps[-1:] + ps, ps, ps[1:] + ps[:1]) if abs(b[0] - a[0]) > 1.6 and abs(b[0] - c[0]) > 1.6]; print("   odd", odd) if odd else None; "-v" in sys.argv and print("   posts", " ".join(f"{q[0]:g}{'L' if q[2] > 0 else 'R'}@{q[1] * ds:.0f}" for q in ps)); "-v" in sys.argv and print("   panels", " ".join(f"{q[0]}{'L' if q[2] > 0 else 'R'}@{q[1] * ds:.0f}" for q in pn), flush=True)
        sys.stdout.flush()
        if "--write" in sys.argv: real(s, n, realposts=[v for q in ps for v in (q[1], q[2], round(q[0] * 10) + (1000 if q[0] * 10 % 1 > 1e-4 and q[0] * 10 % 1 < .5 else 0))], realpanels=[v for q in pn for v in (q[1], q[2], q[0] * 10)])
main()
