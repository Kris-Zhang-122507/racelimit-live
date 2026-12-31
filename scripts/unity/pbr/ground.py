"""The circuits' ground, walls and roofs from photo-scanned materials (ambientCG and Poly Haven, CC0: free for anything).
Each surface gets two pictures and a relief map in Runtime/Resources/RL_HD:
  <name>_a.jpg   20 to 60 m of it, put together from hundreds of shifted and turned pieces of the scan with soft edges, plus
                 the large-scale differences real ground has (worn, damp, patched), so you never see it repeat
  <name>_d.jpg   the close-up, a couple of metres: only its light and dark (grey = no change), multiplied over the first
  <name>_dn.jpg  the close-up's relief (normal map, OpenGL style as Unity wants)
RLLook.cs lays them on in metres.   python3 ground.py [name …]
Scans: SCANS (folder with ambientCG's <Id>_2K-JPG_*.jpg somewhere inside), KTX (the ones converted by ktx.mjs)."""
import cv2, glob, numpy as np, os, sys
SCANS = os.environ.get("SCANS", "/home/claude/papyszoo"); KTX = os.environ.get("KTX", "/tmp/ktx"); OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../unity/com.racelimit.game/Runtime/Resources/RL_HD/")
R = np.random.default_rng(11)
PH = os.environ.get("PH", "/home/claude/zuujis") # (clones of github.com/zuujis-cc0/polyhaven-textures-*)
def find(id_, kind):
    f = glob.glob(f"{PH}/polyhaven-textures-*/{id_}/2k/{id_}_{ {'Color': 'diff', 'NormalGL': 'nor_gl', 'Displacement': 'disp'}[kind]}_2k.jpg")
    if f: return cv2.imread(f[0])
    f = glob.glob(f"{SCANS}/x_*/**/{id_}_2K-JPG_{kind}.jpg", recursive=True) or glob.glob(f"{KTX}/{id_}_*{kind}.png") or glob.glob(f"{KTX}/{id_}_{ {'Color': 'albedo', 'NormalGL': 'normal', 'Displacement': 'height'}[kind]}.png")
    i = cv2.imread(f[0]); return i
lin = lambda i: (i.astype(np.float32) / 255) ** 2.2
srgb = lambda x: (np.clip(x, 0, 1) ** (1 / 2.2) * 255 + .5).astype(np.uint8)
def noise(n, scale, seed, oct_=4):
    """smooth tileable noise, -1..1ish; scale: bumps across the picture"""
    r = np.random.default_rng(seed); out = np.zeros((n, n), np.float32); a = 1
    for o in range(oct_):
        k = int(scale * 2 ** o); g = r.normal(size=(k, k)).astype(np.float32); g = np.pad(g, 3, mode="wrap"); s = n / k
        M = np.float32([[1 / s, 0, 3 - .5 + .5 / s], [0, 1 / s, 3 - .5 + .5 / s]]); out += a * cv2.warpAffine(g, M, (n, n), flags=cv2.INTER_CUBIC | cv2.WARP_INVERSE_MAP); a *= .5
    return out / out.std() / 2
def flat(i, s=.25):
    """evens out the scan's own large light and dark areas, which are what give a repeat away"""
    q = cv2.resize(i, None, fx=.125, fy=.125, interpolation=cv2.INTER_AREA); k = int(q.shape[0] * s) | 1; b = cv2.GaussianBlur(cv2.copyMakeBorder(q, k, k, k, k, cv2.BORDER_WRAP), (0, 0), k / 3)[k:-k, k:-k]
    return i / np.maximum(cv2.resize(b, i.shape[1::-1], interpolation=cv2.INTER_CUBIC), 1e-4) * i.reshape(-1, 3).mean(0)
def scatter(scan, scan_m, big_m, n=2048, turn=True, cover=3.0, least=.55):
    """big_m metres of it from pieces of a scan that is scan_m metres across. A piece takes over where its light bits stand out
    above what's there, so the join runs between the stones or blades and nothing gets blurred"""
    px = max(24, int(round(scan_m / big_m * n))); s = cv2.resize(scan, (px, px), interpolation=cv2.INTER_AREA); g = s.mean(2); g = (g - g.mean()) / (g.std() + 1e-6); s = np.dstack([s, g]).astype(np.float32); reps = int(np.ceil(n / px)) + 1
    out = np.tile(s, (reps, reps, 1))[:n, :n].copy()
    for k in range(int(cover * (n / px) ** 2) * 3):
        w = int(px * R.uniform(least, 1)); x, y = R.integers(0, n, 2); p = np.roll(s, tuple(R.integers(0, px, 2)), (0, 1))[:w, :w]
        if turn: p = np.rot90(p, R.integers(0, 4)); p = p[::-1] if R.random() < .5 else p
        a = np.linspace(-1, 1, w); ang = np.arctan2(a[:, None], a[None]); rad = np.hypot(a[:, None], a[None]); edge = .74 + .12 * np.sin(ang * 3 + R.uniform(0, 6)) + .08 * np.sin(ang * 5 + R.uniform(0, 6)) + .05 * np.sin(ang * 11 + R.uniform(0, 6))
        iy, ix = np.arange(y, y + w) % n, np.arange(x, x + w) % n; q = np.ix_(iy, ix); o = out[q]; al = np.clip((edge - rad) / .1 + (p[..., 3] - o[..., 3]) * .55 * (rad > edge - .3), 0, 1)[..., None]
        out[q] = o * (1 - al) + p * al
    return out[..., :3]
def shine(name, m, n=1024):
    """how smooth the surface is from place to place (1 = as smooth as RLLook says), for the sun's glint: in the clear part of a .png"""
    m = cv2.resize(m.astype(np.float32), (n, n), interpolation=cv2.INTER_AREA); cv2.imwrite(OUT + name + "_s.png", np.dstack([np.zeros((n, n, 3)), np.clip(m, 0, 1) * 255]).round().astype(np.uint8)[..., [0, 1, 2, 3]], [cv2.IMWRITE_PNG_COMPRESSION, 9])
def veins(n, scale, seed, width=.05):
    """1 along the wandering edges of large uneven patches"""
    return np.exp(-(noise(n, scale, seed, 5) / width) ** 2)
def to(i, rgb):
    """to this average colour (sRGB)"""
    t = (np.float32(rgb[::-1]) / 255) ** 2.2; return i * (t / i.reshape(-1, 3).mean(0))
def detail(name, scan, nrm, strength=1.0, n=1024):
    d = cv2.resize(flat(scan, .12), (n, n), interpolation=cv2.INTER_AREA); g = d.mean(2); g = 1 + (g / g.mean() - 1) * strength
    cv2.imwrite(OUT + name + "_d.jpg", (np.clip(g * .5, 0, 1) * 255 + .5).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 93])
    cv2.imwrite(OUT + name + "_dn.jpg", cv2.resize(nrm, (n, n), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_JPEG_QUALITY, 95])
def save(name, i, q=91): cv2.imwrite(OUT + name + "_a.jpg", srgb(i), [cv2.IMWRITE_JPEG_QUALITY, q]); print(name, srgb(i).reshape(-1, 3).mean(0).round()[::-1])
def cracks(n, count, seed, length=300):
    """thin wandering lines, 1 where there's one"""
    r = np.random.default_rng(seed); m = np.zeros((n, n), np.uint8)
    for _ in range(count):
        x, y, a = r.uniform(0, n), r.uniform(0, n), r.uniform(0, 6.28); pts = []
        for _ in range(int(r.uniform(.3, 1) * length / 6)): a += r.normal(0, .28); x += np.cos(a) * 6; y += np.sin(a) * 6; pts.append((x, y))
        p = np.array(pts)
        for ox in (-n, 0, n):
            for oy in (-n, 0, n): cv2.polylines(m, [np.int32((p + (ox, oy)) * 8)], False, 255, 1, cv2.LINE_AA, 3)
    return m.astype(np.float32) / 255
def asphalt():
    """racing asphalt: dark binder worn off the tops of the stones, joins between the laid strips, repairs, fine cracks"""
    n = 2048; c = lin(find("asphalt_track", "Color")); p = lin(find("asphalt_pit_lane", "Color")); nt = lambda i: i / i.reshape(-1, 3).mean(0); g = lambda i: i * .35 + i.mean(2, keepdims=True) * .65
    a1 = scatter(flat(g(nt(c)), .2), 3, 28); a2 = scatter(flat(g(nt(p)), .2), 3, 28); w = np.clip(.5 + 1.1 * noise(n, 5, 1, 6), 0, 1)[..., None]; b = a1 * (1 - w) + a2 * w
    big = .10 * noise(n, 3, 2, 3) + .07 * noise(n, 16, 3, 5) + .045 * noise(n, 90, 4, 3); b *= (1 + big)[..., None]; sm = .78 - .55 * big - .2 * w[..., 0]
    for k in range(5): # (old repairs: cut out square, filled with newer, darker asphalt and sealed round the edge)
        W, H = int(R.uniform(70, 240)), int(R.uniform(50, 120)); x, y = R.integers(0, n - 300, 2); W, H = (W, H) if R.random() < .5 else (H, W); q = np.s_[y:y + H, x:x + W]; b[q] = b[q] * .35 + (a2[q] ** 1.15) * .53 * R.uniform(.88, 1.1); sm[q] += .06
        m = np.zeros((n, n), np.uint8); r = R.normal(0, 1.2, (4, 2)); cv2.polylines(m, [np.int32((np.float32([[x, y], [x + W, y], [x + W, y + H], [x, y + H]]) + r) * 8)], True, 255, 3, cv2.LINE_AA, 3); m = cv2.GaussianBlur(m, (0, 0), .8) / 255. * np.clip(.7 + .4 * noise(n, 60, 8 + k, 2), 0, 1); b *= 1 - .45 * m[..., None]; sm += .35 * m
    cr = np.clip(cracks(n, 20, 3) + cracks(n, 30, 13, 90) * .7, 0, 1); b *= 1 - .5 * cr[..., None]; sm -= .4 * cr
    save("asphalt", to(b, (66, 66, 67)), 92); shine("asphalt", sm); detail("asphalt", c, find("asphalt_track", "NormalGL"), 1.0)
def apron():
    n = 2048; c = lin(find("asphalt_pit_lane", "Color")); k = lin(find("clean_asphalt", "Color")); g = lambda i: (lambda j: j * .3 + j.mean(2, keepdims=True) * .7)(i / i.reshape(-1, 3).mean(0)); a1 = scatter(flat(g(c), .2), 3, 26); a2 = scatter(flat(g(k), .2), 3, 26)
    w = np.clip(.45 + 1.1 * noise(n, 6, 5, 6), 0, 1)[..., None]; b = a1 * (1 - w) + a2 * w; big = .1 * noise(n, 3, 6) + .07 * noise(n, 14, 7, 5) + .04 * noise(n, 80, 9, 3); cr = np.clip(cracks(n, 22, 7) + cracks(n, 30, 17, 90) * .7, 0, 1); b *= (1 + big)[..., None] * (1 - .45 * cr[..., None]); sm = .75 - .5 * big + .15 * w[..., 0] - .4 * cr
    save("apron", to(b, (92, 91, 89))); save("runoff", to(b * (1 + .06 * noise(n, 5, 8, 5))[..., None], (82, 83, 84))); shine("apron", sm); shine("runoff", sm); detail("apron", c, find("asphalt_pit_lane", "NormalGL"), .95)
def tones(l, w, cols):
    """colours a picture's light and dark: one shade at each place in w (0..1), as light as l"""
    k = np.clip(w, 0, 1) * (len(cols) - 1); i = np.minimum(k.astype(int), len(cols) - 2); t = (k - i)[..., None]; c = (np.float32(cols)[:, ::-1] / 255) ** 2.2; return (c[i] * (1 - t) + c[i + 1] * t) * l[..., None]
def grass():
    """mown grass: the blades from a close-up, the patches (lush, dry, thin with the earth showing) from one taken higher up"""
    n = 2048; g = lin(find("Grass004", "Color")); u = lin(find("grass_ground", "Color")); b = scatter(flat(g), 1.7, 34, cover=2.5); hi = scatter(flat(u, .5), 9, 34, cover=2, least=.6)
    l = b.mean(2); l /= l.mean(); hl = hi.mean(2); hl /= hl.mean(); green = hi[..., 1] / (hi[..., 2] + 1e-4); green = (green - green.mean()) / green.std()
    w = .47 + .17 * green + .13 * noise(n, 5, 21, 6) + .05 * noise(n, 60, 24, 3); o = tones(np.clip(l, .3, 2.2) ** .8 * np.clip(hl, .5, 1.6) ** .6, w, [(112, 98, 68), (112, 106, 62), (92, 101, 50), (77, 94, 41), (65, 84, 36), (56, 76, 34)])
    for q in range(26): # (a few clover and weed patches, darker, sharp-edged)
        x, y = R.integers(0, n, 2); rr = R.uniform(8, 30); yy, xx = np.mgrid[0:n, 0:n]; dx, dy = np.minimum(abs(xx - x), n - abs(xx - x)), np.minimum(abs(yy - y), n - abs(yy - y)); o *= 1 - .22 * np.clip((rr - np.hypot(dx, dy)) / 5 + l - 1, 0, 1)[..., None]
    save("grass", o); detail("grass", g, find("Grass004", "NormalGL"), 1.0)
def terrain():
    """the country round the circuit: rough pasture, longer grass, earth and stones showing here and there"""
    n = 2048; r = lin(find("rocky_terrain_02", "Color")); u = lin(find("grass_ground", "Color")); f = lin(find("forrest_ground_01", "Color")) if glob.glob(f"{PH}/polyhaven-textures-*/forrest_ground_01/2k/*diff*") else u
    a = scatter(flat(r, .5), 15, 64, cover=2, least=.6); b = scatter(flat(u, .5), 10, 64, cover=2, least=.6); la, lb = a.mean(2) / a.mean(), b.mean(2) / b.mean(); stone = np.clip((a[..., 2] / (a[..., 1] + 1e-4) - .82) * 3, 0, 1)
    green = b[..., 1] / (b[..., 2] + 1e-4); green = (green - green.mean()) / green.std(); w = .5 + .15 * green + .19 * noise(n, 6, 31, 6) + .05 * noise(n, 70, 34, 3); m = np.clip(.5 + 1.5 * noise(n, 9, 35, 6), 0, 1)
    o = tones(np.clip(la * m + lb * (1 - m), .3, 2.2) ** .85, w, [(122, 108, 76), (112, 106, 64), (90, 98, 52), (74, 88, 43), (60, 76, 37), (50, 66, 33)]); s = (stone * np.clip(-.15 + .8 * noise(n, 8, 36, 4), 0, .85))[..., None]; o = o * (1 - s) + tones(la ** .8, .5 + .3 * noise(n, 40, 37, 3), [(112, 100, 82), (128, 119, 103)]) * s
    save("terrain", o); detail("terrain", u, find("grass_ground", "NormalGL"), 1.0)
def panel():
    """painted metal panels, as pit buildings are clad with: 1.5 x 3 m, a dark joint between them, rain marks under the joints. White: the building's own colour goes over it"""
    n = 2048; c = lin(find("blue_metal_plate", "Color")); g = flat(c, .2).mean(2); g = cv2.resize(g / g.mean(), (n, n)); b = 1 + .25 * (g - 1) + .035 * noise(n, 5, 101) + .03 * noise(n, 40, 102); r = np.random.default_rng(8); PX, PY = n // 4, n // 2; y, x = np.mgrid[0:n, 0:n]; h = np.zeros((n, n), np.float32)
    for i in range(4):
        for j in range(2): b[j * PY:(j + 1) * PY, i * PX:(i + 1) * PX] *= r.uniform(.955, 1.04)
    d = np.minimum(np.minimum(x % PX, PX - x % PX), np.minimum(y % PY, PY - y % PY)); b *= 1 - .75 * np.clip(1 - (d - 2) / 3, 0, 1); b *= 1 + .06 * np.exp(-((d - 8) / 3.) ** 2); s = np.zeros((n, n), np.float32)
    for _ in range(150): X, w, l, t = r.integers(0, n), r.integers(3, 16), int(r.uniform(80, 620)), r.integers(0, 2) * PY; ys = np.arange(t + 4, t + 4 + l) % n; s[np.ix_(ys, np.arange(X, X + w) % n)] += (r.uniform(.03, .1) * np.linspace(1, 0, l) ** 1.4)[:, None]
    b *= 1 - cv2.GaussianBlur(s, (0, 0), 2.5); save("panel", to(np.dstack([b * .985, b, b * 1.0]), (225, 225, 225))); shine("panel", .85 - 1.6 * cv2.GaussianBlur(s, (0, 0), 4) + .06 * noise(n, 30, 103)); detail("panel", c, find("blue_metal_plate", "NormalGL"), .3)
def steel():
    """galvanised steel: barriers, posts and frames, dulled by the weather, with grime low down"""
    n = 2048; c = lin(find("corrugated_iron", "Color")); q = flat(c, .06).mean(2); q = (q / q.mean())[..., None].repeat(3, 2); b = scatter(q, 1.2, 6)[..., 0]; b = 1 + .9 * (b - 1); b *= 1 + .1 * noise(n, 4, 111) + .06 * noise(n, 30, 112); r = np.random.default_rng(4); s = np.zeros((n, n), np.float32)
    for _ in range(400): x, y, l, w = r.integers(0, n), r.integers(0, n), int(r.uniform(20, 160)), r.integers(1, 6); s[np.ix_(np.arange(y, y + l) % n, np.arange(x, x + w) % n)] += (r.uniform(.05, .2) * np.linspace(1, 0, l))[:, None]
    s = cv2.GaussianBlur(s, (0, 0), 1.6); o = np.dstack([b * (1 - s * 1.15), b * (1 - s), b * (1 - s * .8)]); save("steel", to(o, (225, 225, 225))); shine("steel", .8 - .9 * s - .15 * noise(n, 6, 113)); detail("steel", c, cv2.addWeighted(find("smooth_concrete_floor", "NormalGL") if glob.glob(f"{PH}/polyhaven-textures-*/smooth_concrete_floor/2k/*") else np.full((2048, 2048, 3), (255, 128, 128), np.uint8), .5, np.full((2048, 2048, 3), (255, 128, 128), np.uint8), .5, 0), .25)
def water():
    """the surface of the sea: small waves of many lengths and directions, as relief"""
    n = 2048; y, x = np.mgrid[0:n, 0:n].astype(np.float32) / n * 2 * np.pi; r = np.random.default_rng(12); h = np.zeros((n, n), np.float32)
    for _ in range(420): # (90 m across: long enough that it doesn't show itself repeating)
        k = np.exp(r.uniform(np.log(5), np.log(190))); a = r.normal(.6, 1.15); i, j = int(round(k * np.cos(a))), int(round(k * np.sin(a)))
        if i or j: p = i * x + j * y + r.uniform(0, 6.28); h += (1 - np.abs(np.sin(p / 2 * 2 / 2)) if r.random() < .0 else np.sin(p)) * k ** -1.15
    gx, gy = np.gradient(h, axis=1), np.gradient(h, axis=0); s = 1 / np.hypot(gx, gy).std() * .28; m = np.dstack([-gx * s, -gy * s * -1, np.ones((n, n))]); m /= np.linalg.norm(m, axis=2, keepdims=True); cv2.imwrite(OUT + "water_n.jpg", ((m[..., ::-1] * .5 + .5) * 255).round().astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 95]); print("water")
def tiles():
    """a pitched roof's tiles, in rows, each its own shade, moss and dirt between them (nearly white: the roof's colour goes over it)"""
    n = 2048; r = np.random.default_rng(14); h = np.zeros((n, n), np.float32); c = np.ones((n, n), np.float32); rows, cols = 24, 32; rh, cw = n / rows, n / cols; y, x = np.mgrid[0:n, 0:n].astype(np.float32); j = (y // rh).astype(int); xs = (x + (j % 2) * cw / 2) % n; i = (xs // cw).astype(int); fy = (y % rh) / rh; fx = (xs % cw) / cw
    h = (1 - fy) * .5 + .35 * np.sin(fx * np.pi) ** .7; c = r.uniform(.72, 1.18, (rows, cols + 1)).astype(np.float32)[j, i] * (.55 + .45 * np.clip(fy * 7, 0, 1)) * (.8 + .2 * np.sin(fx * np.pi) ** .5); c *= 1 + .1 * noise(n, 5, 121) + .07 * noise(n, 40, 122); moss = np.clip(noise(n, 14, 123, 5) - .7, 0, 1)[..., None]; o = np.dstack([c, c, c]); o = o * (1 - moss * .7) + np.float32([.3, .52, .42]) * moss * .7
    save("tiles", to(o, (225, 225, 225))); h = cv2.GaussianBlur(h, (0, 0), 2.2); gx, gy = np.gradient(h, axis=1) * 40, np.gradient(h, axis=0) * 40; m = np.dstack([-gx, gy, np.ones((n, n))]); m /= np.linalg.norm(m, axis=2, keepdims=True); cv2.imwrite(OUT + "tiles_dn.jpg", cv2.resize(((m[..., ::-1] * .5 + .5) * 255).astype(np.uint8), (1024, 1024), interpolation=cv2.INTER_AREA), [cv2.IMWRITE_JPEG_QUALITY, 94]); cv2.imwrite(OUT + "tiles_d.jpg", np.full((64, 64), 128, np.uint8))
def gravel():
    c = lin(find("Gravel022", "Color")); o = lin(find("Gravel041", "Color")); b = scatter(flat(c), 1.5, 20, cover=2); q = scatter(flat(o), 1.5, 20, cover=2); w = np.clip(.5 + .5 * noise(2048, 5, 41), 0, 1)[..., None]
    g = (to(b, (150, 140, 122)) * (1 - w) + to(q, (158, 146, 124)) * w); g = g * .45 + g.mean(2, keepdims=True) * np.float32([.76, 1.0, 1.13]) * .55; g *= (1 + .07 * noise(2048, 4, 42))[..., None]
    save("gravel", to(g, (154, 144, 125))); detail("gravel", c, find("Gravel022", "NormalGL"), .75)
def sand():
    c = lin(find("Ground054", "Color")); b = scatter(flat(c), 2.2, 40, cover=2) * (1 + .09 * noise(2048, 4, 51) + .05 * noise(2048, 25, 52))[..., None]; save("sand", to(b, (170, 146, 112))); detail("sand", c, find("Ground054", "NormalGL"), 1.2)
def concrete():
    n = 2048; c = lin(cv2.resize(find("Concrete034", "Color"), (2048, 2048))); nr = cv2.resize(find("Concrete034", "NormalGL"), (2048, 2048)); b = scatter(flat(c), 3, 12, turn=False, cover=2); b *= (1 + .07 * noise(n, 4, 61) + .04 * noise(n, 20, 62))[..., None]
    # rain marks running down from the top (the picture's top is the top of the wall; it covers 12 m, so they start every 1 m or so up it)
    s = np.zeros((n, n), np.float32); r = np.random.default_rng(6)
    for _ in range(260): x, y, l = r.integers(0, n), r.integers(0, n), int(r.uniform(40, 170)); w = r.integers(2, 9); ys = np.arange(y, y + l) % n; s[np.ix_(ys, np.arange(x, x + w) % n)] += (r.uniform(.05, .16) * np.linspace(1, 0, l))[:, None]
    b *= (1 - cv2.GaussianBlur(s, (0, 0), 2))[..., None]; save("concrete", to(b, (168, 167, 164))); detail("concrete", c, nr, 1.4)
def paving():
    n = 2048; c = lin(find("concrete_pavement", "Color")); p = cv2.resize(c, (n // 6, n // 6), interpolation=cv2.INTER_AREA); b = np.tile(p, (7, 7, 1))[:n, :n]; k = n / 6 / 6 # (slabs about 0.8 m)
    b = cv2.resize(np.tile(p, (6, 6, 1)), (n, n)); b = b * .6 + b.mean(2, keepdims=True) * .4; b *= (1 + .1 * noise(n, 4, 71) + .07 * noise(n, 13, 72) + .05 * noise(n, 60, 73))[..., None]
    save("paving", to(b, (122, 118, 112))); detail("paving", lin(find("concrete_pavement", "Color")), find("concrete_pavement", "NormalGL"), .9)
def roof():
    n = 2048; c = lin(find("tarred_gravel", "Color")); b = scatter(c, 2, 24, cover=2); b = b * .3 + b.mean(2, keepdims=True) * .7; b = to(b, (120, 119, 116)); b *= (1 + .12 * noise(n, 5, 81) + .06 * noise(n, 22, 82))[..., None]
    for x in range(0, n, n // 24): b[:, x:x + 2] *= .8 # (the felt's seams, 1 m apart)
    pud = np.clip(noise(n, 7, 83) - .8, 0, 1)[..., None]; b *= 1 - .45 * pud; save("roof", b); detail("roof", c, find("tarred_gravel", "NormalGL"), .8)
def kerb():
    """red and white paint on concrete, worn by tyres (across the kerb: left to right; along it: a red block, then a white one)"""
    w, h = 512, 2048; c = lin(cv2.resize(find("Concrete047A", "Color"), (w * 2, h))[:, :w]); g = c.mean(2, keepdims=True); g = g / g.mean(); nz = cv2.resize(noise(1024, 40, 91, 5), (w, h)); lo = cv2.resize(noise(1024, 6, 92), (w, h))
    p = np.zeros((h, w, 3), np.float32); p[:h // 2] = (np.float32([26, 24, 176]) / 255) ** 2.2; p[h // 2:] = (np.float32([216, 219, 222]) / 255) ** 2.2
    wear = np.clip((nz + .7 * lo + (g[..., 0] - 1) * 1.6 - .95) * 2.2, 0, 1)[..., None] * .8; b = p * (.55 + .45 * g) * (1 - wear) + (np.float32([118, 124, 128]) / 255) ** 2.2 * g * wear
    r = np.random.default_rng(9)
    m = np.zeros((h, w), np.float32) # (black marks along it)
    for _ in range(26): x, y, l, t = r.integers(20, w - 20), r.integers(0, h), r.integers(200, 900), r.integers(6, 34); q = np.zeros((h * 3, w), np.uint8); cv2.line(q, (int(x), int(y + h)), (int(x + r.integers(-40, 40)), int(y + h + l)), 255, int(t), cv2.LINE_AA); q = q.astype(np.float32) / 255 * r.uniform(.08, .3); m += q[:h] + q[h:2 * h] + q[2 * h:]
    b *= 1 - np.clip(cv2.GaussianBlur(m, (0, 0), 3), 0, .75)[..., None]
    for y in (0, h // 2): b[y:y + 7] *= .35
    save("kerb", b, 92)
def timber():
    """larch boards lying flat on a wall, 4.8 m of them (four shifted copies, so no knot comes round at the same height), and the close-up"""
    n = 2048; c = lin(cv2.resize(find("hinoki_planks", "Color"), (n // 2, n // 2), interpolation=cv2.INTER_AREA)); c = flat(c, .3); r = np.random.default_rng(31); row = n // 2 // 13
    b = np.vstack([np.hstack([np.roll(c, int(r.integers(0, n // 2)), 1), np.roll(c, int(r.integers(0, n // 2)), 1)]) for _ in range(2)]); b *= (1 + .10 * noise(n, 3, 131) + .05 * noise(n, 14, 132))[..., None]
    save("timber", to(b, (184, 134, 84))); detail("timber", c, find("hinoki_planks", "NormalGL"), .8)
def slats():
    """narrow upright slats of brown timber with dark gaps, 2.4 m of them"""
    n = 1024; c = lin(cv2.resize(find("synthetic_wood", "Color"), (n, n), interpolation=cv2.INTER_AREA)); save("slats", to(c * (1 + .08 * noise(n, 3, 141))[..., None], (134, 92, 62))); detail("slats", c, find("synthetic_wood", "NormalGL"), .7)
def weave():
    """carbon fibre: a 2 x 2 twill under lacquer, 0.6 m of it"""
    n = 1024; cs = 32; y, x = np.mgrid[0:n, 0:n]; h = ((x // cs + y // cs) % 4) < 2; f = np.where(h, (y % cs) / cs, (x % cs) / cs); rd = np.sin(f * np.pi) ** .7; l = .035 + rd * np.where(h, .075, .035); save("weave", np.dstack([l * 1.06, l * 1.02, l]).astype(np.float32) * 5)
    cv2.imwrite(OUT + "weave_d.jpg", np.full((64, 64), 128, np.uint8)); q = np.where(h, .5, 0) + rd * .5; q = cv2.GaussianBlur(q.astype(np.float32), (0, 0), 1); m = np.dstack([-np.gradient(q, axis=1) * 2.2, np.gradient(q, axis=0) * 2.2, np.ones((n, n))]); m /= np.linalg.norm(m, axis=2, keepdims=True); cv2.imwrite(OUT + "weave_dn.jpg", ((m[..., ::-1] * .5 + .5) * 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 95])
def beam():
    """the same timber turned a quarter, its grain upright (posts, walls)"""
    for k, q in (("a", 88), ("d", 88)): cv2.imwrite(OUT + f"beam_{k}.jpg", cv2.rotate(cv2.imread(OUT + f"timber_{k}.jpg"), cv2.ROTATE_90_COUNTERCLOCKWISE), [cv2.IMWRITE_JPEG_QUALITY, q])
    r = cv2.rotate(cv2.imread(OUT + "timber_dn.jpg"), cv2.ROTATE_90_COUNTERCLOCKWISE); cv2.imwrite(OUT + "beam_dn.jpg", np.dstack([r[..., 0], r[..., 2], 255 - r[..., 1]]), [cv2.IMWRITE_JPEG_QUALITY, 92])
def boards():
    """upright boards again, weathered silver grey"""
    a = cv2.imread(OUT + "beam_a.jpg").astype(np.float32); g = a.mean(axis=2, keepdims=True); g = 150 + (g - g.mean()) * .95; cv2.imwrite(OUT + "boards_a.jpg", np.clip(np.dstack([g * 1.0, g * .995, g * .985]) + (a - a.mean(axis=2, keepdims=True) - (a.mean((0, 1)) - a.mean())) * .25, 0, 255).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 88])
    d = cv2.imread(OUT + "beam_d.jpg", 0); cv2.imwrite(OUT + "boards_d.jpg", cv2.cvtColor(d, cv2.COLOR_GRAY2BGR), [cv2.IMWRITE_JPEG_QUALITY, 88]); cv2.imwrite(OUT + "boards_dn.jpg", cv2.imread(OUT + "beam_dn.jpg"), [cv2.IMWRITE_JPEG_QUALITY, 92])
if __name__ == "__main__":
    for f in sys.argv[1:] or ["asphalt", "apron", "grass", "terrain", "gravel", "sand", "concrete", "paving", "roof", "panel", "steel", "water", "tiles", "timber", "slats", "weave", "beam", "boards"]: globals()[f]()
