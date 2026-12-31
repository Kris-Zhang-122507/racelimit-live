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
def find(id_, kind):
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
    f = i.copy(); k = int(i.shape[0] * s) | 1; b = cv2.GaussianBlur(cv2.copyMakeBorder(i, k, k, k, k, cv2.BORDER_WRAP), (0, 0), k / 3)[k:-k, k:-k]; return f / np.maximum(b, 1e-4) * i.reshape(-1, 3).mean(0)
def scatter(scan, scan_m, big_m, n=2048, turn=True, cover=3.0):
    """big_m metres of it from pieces of a scan that is scan_m metres across"""
    px = max(24, int(round(scan_m / big_m * n))); s = cv2.resize(scan, (px, px), interpolation=cv2.INTER_AREA); m = px // 2; reps = int(np.ceil(n / px)) + 1
    out = np.tile(s, (reps, reps, 1))[:n, :n].copy(); yy, xx = np.mgrid[-1:1:px * 1j, -1:1:px * 1j]
    for k in range(int(cover * (n / px) ** 2) * 2):
        w = int(px * R.uniform(.55, 1)); x, y = R.integers(0, n, 2); p = np.roll(s, tuple(R.integers(0, px, 2)), (0, 1))[:w, :w]
        if turn: p = np.rot90(p, R.integers(0, 4)); p = p[::-1] if R.random() < .5 else p
        a = np.linspace(-1, 1, w); ang = np.arctan2(a[:, None], a[None]); rad = np.hypot(a[:, None], a[None]); edge = .72 + .12 * np.sin(ang * 3 + R.uniform(0, 6)) + .08 * np.sin(ang * 5 + R.uniform(0, 6)); al = np.clip((edge - rad) / .22, 0, 1).astype(np.float32)[..., None]
        iy, ix = np.arange(y, y + w) % n, np.arange(x, x + w) % n; g = np.ix_(iy, ix); out[g] = out[g] * (1 - al) + p * al
    return out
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
    c = lin(find("Asphalt031", "Color")); b = scatter(flat(c), 2.4, 28); n = 2048
    b *= (1 + .085 * noise(n, 3, 1) + .05 * noise(n, 14, 2))[..., None]
    for k in range(7): # (old repairs: a shade darker or lighter, with a sealed edge)
        w, h = int(R.uniform(60, 260)), int(R.uniform(40, 130)); x, y = R.integers(0, n - 300, 2); f = R.choice([.86, .9, 1.07]); w, h = (w, h) if R.random() < .5 else (h, w)
        b[y:y + h, x:x + w] *= f; m = np.zeros((n, n), np.uint8); cv2.rectangle(m, (x, y), (x + w, y + h), 255, 2, cv2.LINE_AA); b *= 1 - .3 * (m / 255.)[..., None]
    b *= 1 - .38 * cracks(n, 16, 3)[..., None]
    save("asphalt", to(b, (60, 60, 62))); detail("asphalt", c, find("Asphalt031", "NormalGL"), .8)
def apron():
    c = lin(find("Asphalt023S", "Color")); b = scatter(flat(c), 2.6, 26); b *= (1 + .08 * noise(2048, 3, 5) + .05 * noise(2048, 12, 6))[..., None]; b *= 1 - .3 * cracks(2048, 14, 7)[..., None]
    save("apron", to(b, (88, 88, 87))); save("runoff", to(b * (1 + .04 * noise(2048, 5, 8))[..., None], (78, 79, 81))); detail("apron", c, find("Asphalt023S", "NormalGL"), .8)
def grass():
    g = lin(find("Grass004", "Color")); b = scatter(flat(g), 1.6, 34, cover=2.5); n = 2048; w = np.clip(.5 + .5 * noise(n, 4, 21), 0, 1)[..., None]; dry = np.clip(noise(n, 9, 22) - .55, 0, 1)[..., None]
    b = b / b.reshape(-1, 3).mean(0); b = b * (np.float32([.024, .098, .05]) * (1 - w) + np.float32([.028, .125, .072]) * w); b = b * (1 - dry * .6) + b.mean(2, keepdims=True) * np.float32([.55, 1.15, 1.25]) * dry * .6 * 1.6
    save("grass", b * (1 + .07 * noise(n, 30, 23))[..., None]); detail("grass", g, find("Grass004", "NormalGL"), .9)
def terrain():
    n = 2048; g = lin(find("Grass004", "Color")); m = lin(find("Ground037", "Color")); b = scatter(flat(g), 1.8, 64, cover=1.6); t = scatter(flat(m, .4), 2.4, 64, cover=1.6)
    b = b / b.reshape(-1, 3).mean(0) * np.float32([.026, .105, .058]); t = t / t.reshape(-1, 3).mean(0) * np.float32([.045, .13, .105]); w = np.clip(.42 + .55 * noise(n, 6, 31, 5), 0, 1)[..., None]
    b = (b * (1 - w) + t * w) * (1 + .1 * noise(n, 3, 32) + .08 * noise(n, 40, 33))[..., None]; save("terrain", b); detail("terrain", m, find("Ground037", "NormalGL"), .8)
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
if __name__ == "__main__":
    for f in sys.argv[1:] or ["asphalt", "apron", "grass", "terrain", "gravel", "sand", "concrete", "paving", "roof"]: globals()[f]()
