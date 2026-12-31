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

def crowd():
    W, H = 2048, 128; s, c = surface(W, H)
    c.set_source_rgb(0.2, 0.22, 0.26); c.paint()
    shirts = [(0.78, 0.06, 0.18), (0.95, 0.95, 0.95), (0.12, 0.3, 0.6), (0.96, 0.77, 0.1), (1, 0.5, 0), (0.18, 0.49, 0.2), (0.09, 0.09, 0.11), (0.56, 0.6, 0.69), (0.88, 0.27, 0.48), (0.15, 0.95, 0.82), (0.45, 0.3, 0.2), (0.3, 0.32, 0.36)]
    skins = [(0.95, 0.79, 0.65), (0.85, 0.64, 0.49), (0.66, 0.44, 0.3), (0.42, 0.27, 0.19), (0.91, 0.73, 0.58)]
    hair = [(0.1, 0.08, 0.06), (0.3, 0.2, 0.1), (0.55, 0.42, 0.25), (0.8, 0.7, 0.45), (0.5, 0.5, 0.5)]
    seat_w = W / 160
    seatc = [(0.18, 0.36, 0.66), (0.79, 0.19, 0.19), (0.9, 0.9, 0.9)]
    for i in range(160):
        x = i * seat_w; col = seatc[(i // 32) % 3]
        c.rectangle(x + 2, 62, seat_w - 4, 60); c.set_source_rgb(*col); c.fill()
        c.rectangle(x + 2, 62, seat_w - 4, 5); c.set_source_rgba(1, 1, 1, 0.18); c.fill()
        if R.random() < 0.68:
            cx = x + seat_w / 2 + R.uniform(-2, 2); top = R.uniform(14, 24); sh = R.choice(shirts)
            # body and shoulders
            c.move_to(cx - 10, 124); c.curve_to(cx - 11, top + 34, cx - 9, top + 26, cx - 5, top + 24); c.line_to(cx + 5, top + 24); c.curve_to(cx + 9, top + 26, cx + 11, top + 34, cx + 10, 124); c.close_path()
            c.set_source_rgb(*sh); c.fill()
            if R.random() < 0.35:   # arms up, cheering, or holding a flag (solid colours, nothing moves)
                c.move_to(cx - 7, top + 28); c.line_to(cx - 12, top + 4); c.set_line_width(4); c.set_source_rgb(*R.choice(skins)); c.stroke()
                if R.random() < 0.4: c.rectangle(cx - 22, top - 8, 14, 10); c.set_source_rgb(*R.choice(shirts)); c.fill()
            sk = R.choice(skins); c.arc(cx, top + 14, 6.5, 0, 2 * math.pi); c.set_source_rgb(*sk); c.fill()
            if R.random() < 0.3: c.rectangle(cx - 8, top + 4, 16, 5); c.set_source_rgb(*R.choice(shirts)); c.fill()   # a cap
            else: c.arc(cx, top + 11, 6.6, math.pi * 1.05, math.pi * 1.95); c.set_source_rgb(*R.choice(hair)); c.fill()
    c.rectangle(0, H - 8, W, 8); c.set_source_rgba(0, 0, 0, 0.35); c.fill()
    save(s, "crowd_a", alpha=False)

if __name__ == "__main__":
    carbon(); crowd() # (leaves, needles, fronds, bark and tufts are photographed ones now: pbr/plants.py)
