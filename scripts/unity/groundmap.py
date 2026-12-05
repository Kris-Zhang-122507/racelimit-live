# Overhead picture of the solid ground round one spot of an exported circuit: colour = surface, brightness = height,
# yellow = a step of more than 8 cm between neighbouring points, magenta = only the invisible safety ground (a hole).
#   python3 scripts/unity/groundmap.py <slug> <track index> [radius m] [out.png]
import sys, numpy as np; sys.path.insert(0, __file__.rsplit("/", 1)[0]); import groundprobe as gp
from PIL import Image, ImageDraw
slug, i0 = sys.argv[1], int(sys.argv[2]); R = float(sys.argv[3]) if len(sys.argv) > 3 else 30; out = sys.argv[4] if len(sys.argv) > 4 else "groundmap.png"
d, G = gp.load(slug); X, Y, Z = map(np.array, (d["x"], d["y"], d["z"]))
cx, cz = X[i0], Z[i0]; st = 0.25; n = int(2 * R / st)
H = np.full((n, n), np.nan); K = np.empty((n, n), object)
for a in range(n):
    for b in range(n):
        h, k = G.under(cx - R + b * st, cz - R + a * st, Y[i0] + 6)
        if h is not None: H[a, b] = h; K[a, b] = k
cols = {"track": (90, 90, 95), "runoff": (120, 140, 170), "terrain": (60, 120, 50), "grass": (80, 160, 60), "kerb": (220, 60, 60), "line": (240, 240, 240), "apron": (150, 150, 140), "SAFETY": (255, 0, 255), "gravel": (200, 180, 120), "escape": (110, 110, 130)}
lo, hi = np.nanmin(H), np.nanmax(H); img = np.zeros((n, n, 3), np.uint8)
for a in range(n):
    for b in range(n):
        if K[a, b] is None: continue
        img[a, b] = np.clip(np.array(cols.get(K[a, b], (0, 0, 0)), float) * (0.55 + 0.6 * (H[a, b] - lo) / max(1e-6, hi - lo)), 0, 255)
        if K[a, b] != "SAFETY" and a and b and not np.isnan(H[a - 1, b]) and not np.isnan(H[a, b - 1]) and (abs(H[a, b] - H[a - 1, b]) > 0.08 or abs(H[a, b] - H[a, b - 1]) > 0.08) and "kerb" not in (K[a - 1, b], K[a, b - 1], K[a, b]): img[a, b] = (255, 255, 0)
im = Image.fromarray(img).resize((n * 2, n * 2), Image.NEAREST); dr = ImageDraw.Draw(im)
P = lambda x, z: ((x - cx + R) / st * 2, (z - cz + R) / st * 2)
for i in range(len(X)):
    if abs(X[i] - cx) < R and abs(Z[i] - cz) < R:
        dr.point(P(X[i], Z[i]), fill=(0, 255, 255))
        if i % 10 == 0: dr.text(P(X[i], Z[i]), str(i), fill=(0, 255, 255))
if d.get("hasPit"):
    for x, z in zip(d["pitX"], d["pitZ"]):
        if abs(x - cx) < R and abs(z - cz) < R: dr.point(P(x, z), fill=(255, 128, 0))
im.save(out); print("heights", round(lo, 2), "to", round(hi, 2), "->", out)
