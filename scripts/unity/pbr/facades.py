"""Building fronts for the circuits' towns: 24 x 24 m each (8 windows by 8 floors, 3 m a floor), real plaster, brick,
concrete and metal (ambientCG, CC0) with windows, shutters, balconies and cornices set in or standing out of them.
Writes to Runtime/Resources/RL_HD:  facade_<name>_a.jpg  colour,  _n.jpg  relief,  _m.jpg  roughness (green) and metal
(blue), as glTF packs them,  _e.jpg  what's lit at night.  Saved upside down: the importer turns the model's texture
coordinates over (RLLook.Facades puts them on).   python3 facades.py [name …]"""
import cv2, numpy as np, sys, os
from ground import find, lin, srgb, flat, scatter, noise, OUT
import ground
N = 2048; P = N / 24; M = lambda m: int(round(m * P))
class Wall:
    def __init__(s, base, rough=.85, metal=0., seed=1):
        s.c = base.astype(np.float32).copy(); s.h = np.zeros((N, N), np.float32); s.r = np.full((N, N), rough, np.float32); s.m = np.full((N, N), metal, np.float32); s.e = np.zeros((N, N, 3), np.float32); s.ao = np.ones((N, N), np.float32); s.R = np.random.default_rng(seed)
    # x, y in metres from the top left corner; it carries on over the edges
    def idx(s, x, y, w, h):
        x0, y0 = M(x), M(y); return np.ix_(np.arange(y0, max(y0 + 1, M(y + h))) % N, np.arange(x0, max(x0 + 1, M(x + w))) % N)
    def box(s, x, y, w, h, col=None, z=None, rough=None, metal=None, mul=None, emit=None):
        g = s.idx(x, y, w, h)
        if col is not None: s.c[g] = np.float32(col[::-1]) ** 2.2 if max(col) <= 1 else (np.float32(col[::-1]) / 255) ** 2.2
        if mul is not None: s.c[g] *= mul
        if z is not None: s.h[g] = z
        if rough is not None: s.r[g] = rough
        if metal is not None: s.m[g] = metal
        if emit is not None: s.e[g] = np.float32(emit[::-1])
    def shade(s, x, y, w, h, top, bottom=0):
        """a shadow fading downwards"""
        g = s.idx(x, y, w, h); n = g[0].shape[0]; f = 1 - (top + (bottom - top) * np.linspace(0, 1, n) ** .7)[:, None]; s.ao[g] *= f
    def glass(s, x, y, w, h, lit=.4, tint=(46, 58, 70), curtain=.35, z=-.16):
        g = s.idx(x, y, w, h); n, m = g[0].shape[0], g[1].shape[1]; k = s.R.uniform(.75, 1.25); t = np.float32(tint[::-1]) / 255
        sky = np.linspace(1.5, .6, n)[:, None, None]; diag = 1 + .22 * (np.abs(((np.arange(m)[None] / m + np.arange(n)[:, None] / n * .6 + s.R.uniform(0, 1)) % 1) - .5) < .16)[..., None]
        s.c[g] = (t ** 2.2) * sky * diag * k; s.h[g] = z; s.r[g] = .08; s.m[g] = 0.0; on = s.R.random() < lit; warm = np.float32([(.45, .72, 1.), (.62, .82, 1.), (.85, .95, 1.)][s.R.integers(0, 3)]) * s.R.uniform(.45, 1)
        if on: s.e[g] = warm * np.linspace(.75, 1, n)[:, None, None]
        if s.R.random() < curtain: # curtains or a blind, a little way in
            cc = np.float32([.55, .6, .62]) * s.R.uniform(.5, 1)
            if s.R.random() < .5: b = int(n * s.R.uniform(.2, .8)); q = (g[0][:b], g[1]); s.c[q] = cc * .5; s.r[q] = .3; s.e[q] *= .5
            else:
                b = int(m * s.R.uniform(.16, .34)); f = .4 + .12 * np.sin(np.arange(b) * .9)[None, :, None]
                for q in ((g[0], g[1][:, :b]), (g[0], g[1][:, -b:])): s.c[q] = cc * f; s.r[q] = .3; s.e[q] *= .55
    def window(s, x, y, w, h, frame=(235, 235, 232), fw=.07, bars=1, trans=0, lit=.4, depth=.16, sill=True, **k):
        s.box(x, y, w, h, frame, -depth + .05, .5); iw = (w - fw * (bars + 1)) / bars
        for b in range(bars):
            gx = x + fw + b * (iw + fw)
            if trans: s.glass(gx, y + fw, iw, trans, lit, z=-depth, **k); s.glass(gx, y + trans + 2 * fw, iw, h - trans - 3 * fw, lit, z=-depth, **k)
            else: s.glass(gx, y + fw, iw, h - 2 * fw, lit, z=-depth, **k)
        s.shade(x, y, w, min(.45, h * .3), .62); g = s.idx(x, y, .1, h); s.ao[g] *= .72
        if sill: s.box(x - .1, y + h, w + .2, .1, None, .09, mul=1.18); s.shade(x - .1, y + h + .1, w + .2, .22, .4); s.streak(x, y + h + .1, w)
    def streak(s, x, y, w):
        for _ in range(s.R.integers(1, 4)):
            a = x + s.R.uniform(-.05, w); l = s.R.uniform(.3, 1.3); s.shade(a, y, s.R.uniform(.03, .12), l, s.R.uniform(.05, .16))
    def save(s, name):
        ao = cv2.GaussianBlur(np.tile(s.ao, (1, 1)), (0, 0), 1.6); c = s.c * ao[..., None]; h = cv2.GaussianBlur(cv2.copyMakeBorder(s.h, 8, 8, 8, 8, cv2.BORDER_WRAP), (0, 0), 1.1)[8:-8, 8:-8]
        gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * P * .32; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * P * .32
        if getattr(s, "bump", None) is not None: b = s.bump * (s.h > -.05); gx += np.roll(b, -1, 1) - np.roll(b, 1, 1); gy += np.roll(b, -1, 0) - np.roll(b, 1, 0)
        n = np.stack([np.ones_like(gx), gy, -gx], 2); n /= np.linalg.norm(n, axis=2, keepdims=True) # (b, g, r: z, up, right; up turns over with the picture)
        w = lambda k, i, q: cv2.imwrite(OUT + f"facade_{name}_{k}.jpg", i[::-1], [cv2.IMWRITE_JPEG_QUALITY, q])
        w("a", srgb(c), 90); nn = n[::-1] * np.float32([1, -1, 1]); cv2.imwrite(OUT + f"facade_{name}_n.jpg", (nn * 127.5 + 128).clip(0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 92])
        o = np.zeros((N, N, 3), np.float32); o[..., 1] = s.r; o[..., 0] = s.m; o[..., 2] = 1; w("m", (o * 255).astype(np.uint8), 88)
        e = cv2.resize(srgb(s.e), (1024, 1024), interpolation=cv2.INTER_AREA); w("e", e, 88); cv2.imwrite(f"/tmp/fac_{name}.jpg", srgb(c)); print(name, srgb(c).reshape(-1, 3).mean(0).round()[::-1], flush=True)
def plaster(rgb, id_="Plaster002", seed=1, dirt=.1):
    ground.R = np.random.default_rng(seed); s = cv2.resize(lin(find(id_, "Color")), (512, 512), interpolation=cv2.INTER_AREA); b = np.tile(cv2.resize(flat(s), (N // 8, N // 8), interpolation=cv2.INTER_AREA), (8, 8, 1)); b = b / b.reshape(-1, 3).mean(0) * (np.float32(rgb[::-1]) / 255) ** 2.2
    b *= (1 + dirt * noise(N, 5, seed) + .4 * dirt * noise(N, 40, seed + 1))[..., None]; return b
def bump_of(scan, reps, k): d = cv2.resize(find(scan, "Displacement"), (N // reps, N // reps), interpolation=cv2.INTER_AREA)[..., 0].astype(np.float32) / 255; return np.tile(d, (reps, reps))[:N, :N] * k
def bay(f):
    for i in range(8):
        for j in range(8): f(i * 3., j * 3., i, j)
def flats0(): # the Riviera: warm plaster, tall windows with louvred shutters, some with a little iron balcony
    w = Wall(plaster((226, 205, 170), seed=3), seed=3); w.bump = bump_of("Plaster002", 8, .8); sh = (92, 118, 104)
    for j in range(8): w.box(0, j * 3 + 2.86, 24, .14, (238, 228, 208), .07); w.shade(0, j * 3 + 3., 24, .3, .32)
    def one(x, y, i, j):
        bal = (i + j * 3) % 4 == 1; h = 2.15 if bal else 1.65; y0 = y + .5; w.window(x + .95, y0, 1.1, h, bars=2, trans=.42, lit=.38, sill=not bal); closed = w.R.random() < .14
        for sx in ((x + .95, x + 1.5) if closed else (x + .38, x + 2.07)):
            w.box(sx, y0, .55, h, sh, .05, .6); [w.box(sx + .05, y0 + .08 + q * .09, .45, .035, None, .02, mul=.55) for q in range(int((h - .16) / .09))]; w.shade(sx, y0 + h, .55, .1, .4)
        if bal:
            w.box(x + .45, y + 2.62, 2.1, .14, (228, 220, 204), .5); w.shade(x + .45, y + 2.76, 2.1, .55, .55)
            for q in range(18): w.box(x + .5 + q * .117, y + 1.7, .03, .92, (30, 32, 34), .45, .5, .6)
            w.box(x + .47, y + 1.66, 2.06, .06, (30, 32, 34), .47, .5, .6)
    bay(one); w.save("flats0")
def flats1(): # modern white flats: long balconies with glass fronts, sliding doors behind
    w = Wall(plaster((236, 234, 228), "Plaster001", 5, .06), seed=5); w.bump = bump_of("Plaster001", 8, .4)
    def one(x, y, i, j):
        w.window(x + .2, y + .35, 2.6, 2.3, (70, 74, 78), .06, 3 if (i + j) % 3 else 2, lit=.45, sill=False, depth=.2, curtain=.5); w.shade(x, y, 3, 1.4, .55)
        if i % 4 == 0: w.box(x - .12, y, .24, 3, (226, 224, 220), .5)
    bay(one)
    for j in range(8):
        y = j * 3; w.box(0, y + 2.72, 24, .28, (240, 239, 235), .6, .8); w.shade(0, y + 3., 24, .8, .6)
        for i in range(16): # the balcony's glass front
            x = i * 1.5; g = w.idx(x + .03, y + 1.75, 1.44, .97); w.c[g] = w.c[g] * .55 + np.float32([.3, .3, .27]) * .28; w.r[g] = .1; w.h[g] = .55; w.box(x, y + 1.72, 1.5, .05, (180, 184, 188), .6, .35, .8)
    w.save("flats1")
def flats2(): # older flats: pale stone colour, plain windows in raised surrounds
    w = Wall(plaster((214, 196, 176), "Plaster007", 7, .1), seed=7); w.c = w.c * .5 + plaster((222, 200, 178), "Plaster002", 8, .06) * .5; w.bump = bump_of("Plaster002", 8, .9)
    for j in (0, 4): w.box(0, j * 3, 24, .3, (225, 214, 198), .14); w.shade(0, j * 3 + .3, 24, .4, .45)
    def one(x, y, i, j):
        two = i % 2 == 0; ww = 1.5 if two else .9; a = x + (3 - ww) / 2; w.box(a - .16, y + .58, ww + .32, 1.86, (232, 224, 210), .06); w.shade(a - .16, y + 2.44, ww + .32, .16, .35); w.window(a, y + .74, ww, 1.54, bars=2 if two else 1, lit=.4)
        if two and w.R.random() < .22: # an air conditioner
            w.box(a + .2, y + 2.5, .85, .42, (214, 214, 210), .3, .6); w.box(a + .28, y + 2.55, .4, .32, (70, 72, 74), .28); w.shade(a + .2, y + 2.92, .85, .3, .5)
    bay(one); [w.box(6 * k + .02, 0, .1, 24, (196, 186, 172), .1) for k in range(4)]; w.save("flats2")
def brickwall(id_, seed, tint=(1, 1, 1), m=2.4):
    c = lin(find(id_, "Color")); k = int(round(24 / m)); hgt = N // k; s = cv2.resize(c, (hgt * 2, hgt), interpolation=cv2.INTER_AREA) if c.shape[1] == 2 * c.shape[0] else cv2.resize(c, (hgt, hgt), interpolation=cv2.INTER_AREA)
    b = cv2.resize(np.tile(flat(s, .5), (k, k, 1))[:hgt * k, :hgt * (k // 2) * 2], (N, N)); d = cv2.resize(find(id_, "Displacement"), (s.shape[1], hgt), interpolation=cv2.INTER_AREA)[..., 0].astype(np.float32) / 255; d = cv2.resize(np.tile(d, (k, k))[:hgt * k, :hgt * (k // 2) * 2], (N, N))
    return b * np.float32(tint[::-1]) * (1 + .1 * noise(N, 5, seed) + .05 * noise(N, 30, seed + 1))[..., None], d * 1.6
def brick0(): # red brick, white sash windows with stone lintels
    b, d = brickwall("Bricks097", 9, (.92, .86, .84), 1.7); w = Wall(b, .9, seed=9); w.bump = d
    def one(x, y, i, j):
        a = x + .9; w.box(a - .14, y + .5, 1.48, .26, (206, 196, 178), .05); w.window(a, y + .76, 1.2, 1.6, bars=2, trans=.7, lit=.4); w.box(a - .1, y + 2.36, 1.4, .13, (206, 196, 178), .1)
    bay(one); w.box(0, 0, 24, .22, (198, 188, 170), .12); w.shade(0, .22, 24, .35, .4); w.save("brick0")
def brick1(): # darker brick, wide dark-framed windows
    b, d = brickwall("Bricks104", 11, (.6, .54, .5), 1.0); w = Wall(b, .9, seed=11); w.bump = d
    def one(x, y, i, j): w.window(x + .4, y + .7, 2.2, 1.7, (44, 46, 48), .07, 3, lit=.5); w.box(x + .3, y + .5, 2.4, .2, (120, 112, 104), .04)
    bay(one); w.save("brick1")
def office0(): # concrete frame, ribbon windows
    c = lin(find("Concrete034", "Color")); ground.R = np.random.default_rng(13); s = cv2.resize(c, (N // 6, N // 6), interpolation=cv2.INTER_AREA); b = np.tile(s, (7, 7, 1))[:N, :N]; b = cv2.resize(np.tile(s, (6, 6, 1)), (N, N)); b = b / b.reshape(-1, 3).mean(0) * (np.float32([176, 180, 184]) / 255) ** 2.2 * (1 + .09 * noise(N, 5, 13))[..., None]
    w = Wall(b, .8, seed=13)
    def one(x, y, i, j):
        w.window(x, y + .85, 3, 1.6, (84, 90, 96), .06, 2, lit=.5, depth=.22, sill=False, curtain=.45); w.box(x + 2.99, y, .02, .85, None, -.02, mul=.55); w.box(x + 2.99, y + 2.45, .02, .55, None, -.02, mul=.55)
        if i % 2 == 0: w.box(x - .16, y, .32, 3, (190, 187, 182), .16); w.shade(x + .16, y, .12, 3, .3, .3)
        w.streak(x, y + 2.45, 3)
    bay(one); w.save("office0")
def office1(): # pale panels, square windows in pairs
    w = Wall(plaster((222, 224, 226), "Plaster001", 15, .05), .45, .0, seed=15)
    def one(x, y, i, j):
        w.window(x + .35, y + .6, 2.3, 1.85, (58, 64, 70), .06, 2, lit=.5, depth=.2, sill=False, tint=(40, 54, 66)); w.box(x, y, 3, .03, None, -.03, mul=.4); w.box(x, y, .03, 3, None, -.03, mul=.4)
        if (i * 5 + j * 3) % 7 == 0: w.box(x + .35, y + .6, .75, 1.85, (150, 158, 164), 0, .4, .3)
    bay(one); w.save("office1")
def tower(name, tint, seed, frame, spandrel):
    w = Wall(np.full((N, N, 3), .03, np.float32), .1, 0, seed)
    def one(x, y, i, j):
        for h in (0, 1.5): w.glass(x + h, y + .75, 1.5, 2.25, .24, (lambda k: tuple(t * k for t in tint))(w.R.uniform(.84, 1.14)), .16, 0); w.box(x + h, y, 1.5, .75, spandrel, 0, .16, .2)
        for h in (0, 1.5): w.box(x + h - .035, y, .07, 3, frame, .1, .35, .8); w.shade(x + h + .035, y, .05, 3, .35, .35)
        w.box(x, y + .72, 3, .06, frame, .06, .35, .8); w.box(x, y - .03, 3, .06, frame, .06, .35, .8)
    bay(one); w.c *= (1 + .08 * noise(N, 3, seed))[..., None]; w.save(name)
def glass0(): tower("glass0", (74, 112, 128), 17, (150, 158, 164), (52, 78, 90))
def glass1(): tower("glass1", (62, 72, 86), 19, (44, 46, 50), (40, 44, 52))
def metal0(): # a shed or a hall: ribbed metal sheets, a strip of windows, stains under the joints
    b = np.full((N, N, 3), 1, np.float32) * (np.float32([196, 198, 200][::-1]) / 255) ** 2.2 * (1 + .05 * noise(N, 6, 21) + .03 * noise(N, 60, 22))[..., None]; w = Wall(b, .42, .55, 21); x = np.arange(N) / P; rib = .035 * np.clip(np.sin(x * 2 * np.pi / .3) * 2.2, -1, 1); w.h += rib[None].astype(np.float32); w.c *= (1 - .1 * (np.sin(x * 2 * np.pi / .3 + .9) > .55))[None, :, None]
    for j in (0, 12): w.box(0, j, 24, .1, (120, 124, 128), .06); w.shade(0, j + .1, 24, .3, .3); [w.streak(k * 1.5, j + .1, 1.5) for k in range(16)]
    for i in range(8):
        for j in (4, 16): w.window(i * 3 + .15, j, 2.7, 1.3, (90, 94, 98), .06, 2, lit=.35, sill=False, depth=.12)
    w.save("metal0")
if __name__ == "__main__":
    for f in sys.argv[1:] or ["flats0", "flats1", "flats2", "brick0", "brick1", "office0", "office1", "glass0", "glass1", "metal0"]: globals()[f]()
