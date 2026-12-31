# More high-detail textures for the Unity version (Resources/RL_HD), drawn with cairo:
#   leaf_a       a cluster of leaves on a clear background (the broad-leaved trees' and bushes' leaf cards)
#   needle_a     a fir branch: a twig with drooping needles (the firs' branch cards)
#   frond_a      a palm frond: a long midrib with leaflets (the palms' fronds)
#   bark_a/_n    bark with ridges running up the trunk
#   tuft_a       a tuft of grass blades (the 3D grass by the track)
#   carbon_a/_n  carbon fibre twill, 16 weave cells across as the web game's, much finer
#   crowd_a      one row of a grandstand: seats, and people in them, about two thirds full
# RLTrees.cs, RLGrass.cs and RLLook.cs use them.   python3 scripts/unity/hdtextures2.py
import math, os, random
import numpy as np, cairocffi as cairo
from PIL import Image

OUT = __file__.rsplit("/scripts/", 1)[0] + "/unity/com.racelimit.game/Runtime/Resources/RL_HD/"
os.makedirs(OUT, exist_ok=True)
R = random.Random(11)

def surface(w, h): s = cairo.ImageSurface(cairo.FORMAT_ARGB32, w, h); return s, cairo.Context(s)
def save(s, name, alpha=True):
    w, h = s.get_width(), s.get_height(); buf = np.frombuffer(s.get_data(), np.uint8).reshape(h, w, 4).astype(np.float32)
    a = buf[..., 3:4] / 255.0; rgb = np.where(a > 0, buf[..., [2, 1, 0]] / np.maximum(a, 1e-3), 0)   # (cairo stores premultiplied BGRA)
    if alpha:
        # colour bled outwards under the clear parts, so mipmaps don't fringe the leaves with black
        rgb8 = np.clip(rgb, 0, 255).astype(np.uint8); m = (buf[..., 3] > 8)
        fill = rgb8.copy(); known = m.copy()
        for _ in range(24):
            if known.all(): break
            sh = [np.roll(fill, d, ax) for ax in (0, 1) for d in (-1, 1)]; kn = [np.roll(known, d, ax) for ax in (0, 1) for d in (-1, 1)]
            acc = np.zeros_like(fill, np.float32); cnt = np.zeros(known.shape, np.float32)
            for f_, k_ in zip(sh, kn): acc += f_ * k_[..., None]; cnt += k_
            new = (~known) & (cnt > 0); fill[new] = (acc[new] / cnt[new][:, None]).astype(np.uint8); known |= new
        img = np.dstack([fill, buf[..., 3].astype(np.uint8)])
        Image.fromarray(img, "RGBA").save(OUT + name + ".png")
    else:
        Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8), "RGB").save(OUT + name + ".png")
    print(name)

def normal_png(h, strength, name):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(OUT + name + ".png"); print(name)

def leaf_shape(c, x, y, L, W, ang):
    c.save(); c.translate(x, y); c.rotate(ang)
    c.move_to(0, 0); c.curve_to(L * 0.25, -W, L * 0.75, -W * 0.8, L, 0); c.curve_to(L * 0.75, W * 0.8, L * 0.25, W, 0, 0); c.close_path(); c.restore()

def leaves():
    S = 1024; s, c = surface(S, S)
    # an irregular cluster: twigs from the bottom centre, leaves along them, denser in the middle
    for k in range(560):
        a = R.gauss(0, 1) * 0.95; r = abs(R.gauss(0, 1)) * 0.3 + R.random() * 0.12
        x = S * (0.5 + math.sin(a) * r * 1.05); y = S * (0.52 - math.cos(a) * r * 0.95 + R.gauss(0, 0.05))
        if not (40 < x < S - 40 and 40 < y < S - 40): continue
        L = R.uniform(34, 60); W = L * R.uniform(0.32, 0.45); ang = R.uniform(0, 2 * math.pi)
        light = R.uniform(0.75, 1.15) * (1.08 - 0.5 * (y / S - 0.2))
        g = R.uniform(0.36, 0.5) * light; rr = g * R.uniform(0.45, 0.6); bb = g * R.uniform(0.18, 0.3)
        leaf_shape(c, x, y, L, W, ang); c.set_source_rgba(rr, g, bb, 1); c.fill_preserve()
        c.set_source_rgba(rr * 0.6, g * 0.6, bb * 0.6, 0.5); c.set_line_width(1.2); c.stroke()
        c.save(); c.translate(x, y); c.rotate(ang); c.move_to(2, 0); c.line_to(L * 0.9, 0); c.set_source_rgba(rr * 1.25, g * 1.2, bb * 1.1, 0.5); c.set_line_width(1.1); c.stroke(); c.restore()
    save(s, "leaf_a")

def needles():
    # a fir branch seen from above: a main twig along the card, side twigs off it, all thick with short needles,
    # filling a long leaf-shaped spray that narrows to the tip
    W, H = 1024, 512; s, c = surface(W, H); c.set_line_cap(cairo.LINE_CAP_ROUND)
    def twig(x0, y0, x1, y1, n, nl, wid, g0):
        c.move_to(x0, y0); c.line_to(x1, y1); c.set_source_rgba(0.22, 0.16, 0.1, 1); c.set_line_width(wid); c.stroke()
        for k in range(n):
            t = k / max(1, n - 1); x = x0 + (x1 - x0) * t; y = y0 + (y1 - y0) * t; ang = math.atan2(y1 - y0, x1 - x0)
            for side in (-1, 1):
                a = ang + side * R.uniform(0.7, 1.25); L = nl * R.uniform(0.7, 1.15) * (1 - 0.45 * t)
                g = g0 * R.uniform(0.8, 1.2); c.move_to(x, y); c.line_to(x + math.cos(a) * L, y + math.sin(a) * L)
                c.set_source_rgba(g * 0.45, g, g * 0.42, 1); c.set_line_width(R.uniform(2.2, 3.4)); c.stroke()
    yc = H * 0.5
    for k in range(34):
        t = k / 33; x = W * (0.05 + 0.88 * t); spread = H * 0.42 * math.sin(math.pi * min(1, 0.15 + t * 0.95)) ** 0.8
        for side in (-1, 1):
            if R.random() < 0.12: continue
            ex = x + R.uniform(30, 90); ey = yc + side * spread * R.uniform(0.7, 1.0)
            twig(x, yc, ex, ey, 16, 22, 3, R.uniform(0.26, 0.38))
    twig(W * 0.03, yc, W * 0.97, yc + 6, 90, 26, 6, 0.3)
    save(s, "needle_a")

def frond():
    W, H = 1024, 256; s, c = surface(W, H); y0 = H * 0.42
    c.set_line_cap(cairo.LINE_CAP_ROUND)
    for t in np.linspace(0.02, 0.98, 70):
        x = W * t; y = y0 + (t ** 2) * H * 0.12; L = H * 0.5 * math.sin(math.pi * min(1, t * 1.15)) + 10
        for side in (-1, 1):
            g = R.uniform(0.34, 0.5); a = side * (math.pi / 2 - 0.55) + 0.35
            c.move_to(x, y); c.curve_to(x + math.cos(a) * L * 0.3, y + math.sin(a) * L * 0.5, x + math.cos(a) * L * 0.6 + 10, y + math.sin(a) * L * 0.9, x + math.cos(a) * L * 0.7 + 22, y + math.sin(a) * L)
            c.set_source_rgba(g * 0.6, g * 1.1, g * 0.35, 1); c.set_line_width(R.uniform(9, 13)); c.stroke()
    c.move_to(0, y0)
    for t in np.linspace(0, 1, 40): c.line_to(W * t, y0 + (t ** 2) * H * 0.12)
    c.set_source_rgba(0.42, 0.4, 0.2, 1); c.set_line_width(6); c.stroke()
    save(s, "frond_a")

def bark():
    S = 512; rng = np.random.default_rng(3)
    x = np.arange(S)[None, :]; y = np.arange(S)[:, None]
    ridges = np.zeros((S, S))
    for k in range(26):
        x0 = rng.uniform(0, S); wob = rng.uniform(4, 14); f = rng.uniform(1, 3)
        cx = (x0 + wob * np.sin(y / S * 2 * np.pi * f + k)) % S
        d = np.minimum(np.abs(x - cx), S - np.abs(x - cx)); ridges = np.maximum(ridges, np.clip(1 - d / rng.uniform(6, 14), 0, 1))
    cracks = np.clip(1 - ridges, 0, 1) ** 3
    n = rng.normal(size=(S, S)); n = (n + np.roll(n, 1, 0) + np.roll(n, 1, 1)) / 3
    h = ridges * 0.8 + n * 0.08
    lum = 0.22 + 0.16 * ridges - 0.1 * cracks + 0.03 * n
    rgb = np.dstack([lum * 1.05, lum * 0.86, lum * 0.68])
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(OUT + "bark_a.png"); print("bark_a")
    normal_png(h, 3.0, "bark_n")

def tuft():
    W, H = 512, 512; s, c = surface(W, H); c.set_line_cap(cairo.LINE_CAP_ROUND)
    for k in range(150):
        x0 = W * 0.5 + R.gauss(0, W * 0.15); bend = R.gauss(0, 0.35); L = R.uniform(0.45, 0.95) * H
        g = R.uniform(0.34, 0.6); dry = R.random() < 0.15
        col = (g * (0.85 if dry else 0.5), g * (0.85 if dry else 1), g * (0.45 if dry else 0.3))
        c.move_to(x0, H - 2); c.curve_to(x0 + bend * L * 0.2, H - L * 0.5, x0 + bend * L * 0.5, H - L * 0.8, x0 + bend * L * 0.75, H - L)
        c.set_source_rgba(*col, 1); c.set_line_width(R.uniform(3, 6)); c.stroke()
    save(s, "tuft_a")

def carbon():
    S, cells = 2048, 16; cs = S // cells
    y, x = np.mgrid[0:S, 0:S]; cx, cy = x // cs, y // cs; horiz = ((cx + cy) % 4) < 2
    f = np.where(horiz, (y % cs) / cs, (x % cs) / cs); along = np.where(horiz, (x % cs) / cs, (y % cs) / cs)
    ridge = np.sin(f * np.pi) ** 0.7
    rng = np.random.default_rng(5); fib = rng.normal(size=(S, S))
    # fibres: fine streaks along each tow
    fh = np.cumsum(fib, axis=1); fv = np.cumsum(fib, axis=0)
    streak = np.where(horiz, np.roll(fib, 1, 1) + fib + np.roll(fib, -1, 1), np.roll(fib, 1, 0) + fib + np.roll(fib, -1, 0)) / 3
    lum = 0.06 + ridge * np.where(horiz, 0.12, 0.07) + streak * 0.012 + 0.02 * np.sin(along * np.pi)
    rgb = np.dstack([lum, lum * 1.02, lum * 1.07])
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(OUT + "carbon_a.png"); print("carbon_a")
    normal_png(ridge * np.where(horiz, 1, 0.85) + streak * 0.02, 2.2, "carbon_n")

def crowd(): # eight rows, 40 m of them, nearly full: each person shaded round, the rows in front hiding the legs of the ones behind
    W, H, ROW = 4096, 1024, 128; s, c = surface(W, H); c.set_source_rgb(.1, .11, .13); c.paint()
    h = lambda t: tuple(int(t[i:i + 2], 16) / 255 for i in (0, 2, 4))
    plain = [h(t) for t in "1B1D22 24282F 2E3440 3B3F45 1E2A3D 55595F 8B8F94 C9CBCC E4E3DF 4A3F38 6A2B2C 37506E 151618 23262B 7A6A58".split()]; team = [h(t) for t in "B5142B E0801E 1F4E9A 0F7C79 E3B62B 2E6B45 EDEDED".split()]; skins = [h(t) for t in "E3B998 CF9F7C A8764F 6E4A34 EBC7A8".split()]; hair = [h(t) for t in "17130F 2A1D13 4A3522 6E5638 777472".split()]
    def lit(x0, x1, col, k=1.0): # (rounded: light from the upper left)
        g = cairo.LinearGradient(x0, 0, x1, 0)
        for t, m in ((0, .82), (.3, 1.12), (.6, .92), (1, .5)): g.add_color_stop_rgb(t, *[min(1, v * m * k) for v in col])
        return g
    for r in range(9):
        y0 = r * ROW - 20; c.rectangle(0, y0 + 80, W, 60); c.set_source_rgba(.03, .035, .045, .6); c.fill(); x = R.uniform(-20, 0)
        while x < W:
            if R.random() < .965:
                y = y0 + R.uniform(0, 20); col = R.choice(team) if R.random() < .2 else R.choice(plain); u = sum(col) / 3; col = tuple((u + (v - u) * .8) * .82 for v in col); w = R.uniform(44, 54); m = x + w / 2; sk = R.choice(skins)
                for xx in ([0, W] if x < 0 else [0, -W] if x + w > W else [0]):
                    q = m + xx; c.move_to(q - w / 2 - 1, y + 190); c.line_to(q - w / 2, y + 66); c.curve_to(q - w / 2 + 2, y + 52, q - 14, y + 48, q - 8, y + 44); c.line_to(q + 8, y + 44); c.curve_to(q + 14, y + 48, q + w / 2 - 2, y + 52, q + w / 2, y + 66); c.line_to(q + w / 2 + 1, y + 190); c.close_path(); c.set_source(lit(q - w / 2, q + w / 2, col)); c.fill()
                    if R.random() < .5: c.move_to(q, y + 48); c.line_to(q + R.uniform(-2, 2), y + 120); c.set_line_width(1.6); c.set_source_rgba(0, 0, 0, .35); c.stroke() # (a zip)
                    for d in (-1, 1): c.move_to(q + d * (w / 2 - 9), y + 70); c.line_to(q + d * (w / 2 - 11), y + 130); c.set_line_width(1.8); c.set_source_rgba(0, 0, 0, .3); c.stroke()
                    a = R.random()
                    if a < .1: # (a phone held up)
                        for d in (-1, 1): c.move_to(q + d * w / 2.3, y + 66); c.line_to(q + d * 20, y + 30); c.line_to(q + d * 7, y + 6); c.set_line_width(9); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_source_rgb(*[v * .85 for v in sk]); c.stroke()
                        c.rectangle(q - 9, y - 3, 18, 10); c.set_source_rgb(.05, .05, .06); c.fill()
                    elif a < .16: c.move_to(q - w / 2.2, y + 66); c.line_to(q - 30, y + 24); c.line_to(q - 24, y - 6); c.set_line_width(9); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_source_rgb(*[v * .9 for v in sk]); c.stroke()
                    c.rectangle(q - 5.5, y + 36, 11, 12); c.set_source_rgb(*[v * .6 for v in sk]); c.fill()
                    c.save(); c.translate(q, y + 26); c.scale(11.5, 15); c.arc(0, 0, 1, 0, 2 * math.pi); c.restore(); c.set_source(lit(q - 11, q + 12, sk)); c.fill()
                    c.rectangle(q - 7.5, y + 24, 5.5, 2.4); c.rectangle(q + 2, y + 24, 5.5, 2.4); c.set_source_rgba(.05, .03, .02, .55 if R.random() < .7 else .95); c.fill()
                    if R.random() < .34: # (a cap)
                        k = R.choice(team) if R.random() < .6 else R.choice(plain); c.save(); c.translate(q, y + 19); c.scale(12.5, 11); c.arc(0, 0, 1, math.pi, 2 * math.pi); c.restore(); c.set_source(lit(q - 12, q + 13, k)); c.fill(); c.rectangle(q - 13, y + 18, 26, 3.6); c.set_source_rgb(*[v * .6 for v in k]); c.fill()
                    else: c.save(); c.translate(q, y + 20); c.scale(12.6, 11.5); c.arc(0, 0, 1, math.pi * .97, 2.03 * math.pi); c.restore(); c.set_source(lit(q - 12, q + 13, R.choice(hair), 1.2)); c.fill()
            x += R.uniform(42, 52)
    save(s, "crowd_a", alpha=False)

if __name__ == "__main__":
    carbon(); crowd() # (leaves, needles, fronds, bark and tufts are photographed ones now: pbr/plants.py)
