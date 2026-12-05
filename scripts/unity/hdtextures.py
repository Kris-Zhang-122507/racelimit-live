# High-detail ground textures for the Unity version (seamless, 1024 × 1024): colour (*_a.png) and surface relief as a
# normal map (*_n.png) for asphalt, kerb-less run-off, grass, gravel, sand and concrete. Written to
# unity/com.racelimit.game/Runtime/Resources/RL_HD/. RLLook.cs puts them on the circuit's ground, mapped to real metres.
#   python3 scripts/unity/hdtextures.py
import numpy as np, os
from PIL import Image

OUT = __file__.rsplit("/scripts/", 1)[0] + "/unity/com.racelimit.game/Runtime/Resources/RL_HD/"
S = 1024
rng = np.random.default_rng(7)
fx = np.fft.fftfreq(S)[:, None]; fy = np.fft.fftfreq(S)[None, :]; F = np.sqrt(fx ** 2 + fy ** 2); F[0, 0] = 1

def noise(beta=2.0, lo=0.0, hi=0.5, aniso=(1, 1)):
    """tileable noise with a power-law spectrum (beta: 0 white … 3 smooth), band-limited, scaled to 0..1"""
    f = np.sqrt((fx * aniso[0]) ** 2 + (fy * aniso[1]) ** 2); f[0, 0] = 1
    spec = (rng.normal(size=(S, S)) + 1j * rng.normal(size=(S, S))) / f ** (beta / 2)
    spec[(F < lo) | (F > hi)] = 0; spec[0, 0] = 0
    n = np.real(np.fft.ifft2(spec)); n -= n.min(); return n / max(1e-9, n.max())

def stones(count, rmin, rmax, seed):
    """round pebbles on a tileable sheet: returns height (0..1 bumps) and an id per pixel for colour"""
    r = np.random.default_rng(seed); h = np.zeros((S, S)); ids = np.full((S, S), -1, int)
    yy, xx = np.mgrid[0:S, 0:S]
    for k in range(count):
        cx, cy, rad = r.uniform(0, S), r.uniform(0, S), r.uniform(rmin, rmax)
        x0, x1, y0, y1 = int(cx - rad - 1), int(cx + rad + 2), int(cy - rad - 1), int(cy + rad + 2)
        ys = np.arange(y0, y1) % S; xs = np.arange(x0, x1) % S
        dy = (np.arange(y0, y1) - cy)[:, None]; dx = (np.arange(x0, x1) - cx)[None, :]
        e = r.uniform(0.6, 1.0); d = np.sqrt((dx * e) ** 2 + (dy / e) ** 2) / rad
        bump = np.clip(1 - d ** 2, 0, None) ** 0.6
        sub = h[np.ix_(ys, xs)]; take = bump > sub
        sub[take] = bump[take]; h[np.ix_(ys, xs)] = sub
        si = ids[np.ix_(ys, xs)]; si[take] = k; ids[np.ix_(ys, xs)] = si
    return h, ids

def normal_map(h, strength):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength; gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-gx, gy, np.ones_like(h)]); n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8))

def save(name, rgb, h, strength):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(np.clip(rgb * 255, 0, 255).astype(np.uint8)).save(OUT + name + "_a.png", optimize=True)
    normal_map(h, strength).save(OUT + name + "_n.png", optimize=True)
    print(name)

def asphalt(base, spread, name, speck=0.55, wear=0.0):
    fine = noise(1.0, 0.05, 0.5); grit, _ = stones(26000, 1.2, 3.2, hash(name) % 1000)
    macro = noise(2.6, 0.0, 0.02); patches = noise(2.2, 0.002, 0.03)
    lum = base + spread * (fine - 0.5) * 0.6 + spread * (macro - 0.5) * 1.2 - 0.025 * (patches > 0.62)
    lum = lum + speck * spread * (grit > 0.55) * (noise(0.0, 0, 0.5) > 0.45)        # (light stones in the mix)
    if wear: lum = lum - wear * np.exp(-((np.arange(S)[None, :] - S / 2) / (S * 0.18)) ** 2)   # (a darker worn line down the middle)
    rgb = np.dstack([lum, lum * 1.005, lum * 1.02])
    return rgb, grit * 0.7 + fine * 0.3

def grass(tint, name, dry=0.0):
    blades = noise(1.2, 0.08, 0.5, aniso=(1, 6)); clumps = noise(2.4, 0.004, 0.06); fine = noise(0.8, 0.1, 0.5)
    g = np.dstack([tint[0] + 0.05 * (clumps - 0.5) + dry * 0.12 * (clumps > 0.6), tint[1] + 0.09 * (blades - 0.5) + 0.07 * (clumps - 0.5), tint[2] + 0.03 * (fine - 0.5)])
    g *= (0.8 + 0.35 * blades)[..., None]
    return g, blades * 0.6 + fine * 0.4

def gravel(name, warm=1.0):
    h, ids = stones(16000, 4, 10, 3)
    r = np.random.default_rng(5); cols = r.uniform(0.45, 0.80, size=(16000 + 1, 1)) * np.array([[1.0, 0.95 * warm, 0.86 * warm]])
    rgb = cols[ids] * (0.55 + 0.55 * h)[..., None]
    rgb[ids < 0] = np.array([0.33, 0.30, 0.26])
    return rgb, h

def sand():
    ripples = noise(2.0, 0.01, 0.12, aniso=(1, 3)); fine = noise(0.5, 0.15, 0.5)
    lum = 0.66 + 0.06 * (ripples - 0.5) + 0.05 * (fine - 0.5)
    return np.dstack([lum, lum * 0.86, lum * 0.66]), ripples * 0.5 + fine * 0.5

def concrete():
    pores = noise(0.4, 0.2, 0.5); stains = noise(2.6, 0.002, 0.03); fine = noise(1.4, 0.03, 0.4)
    lum = 0.68 + 0.05 * (fine - 0.5) - 0.07 * (stains - 0.5) - 0.06 * (pores > 0.8)
    return np.dstack([lum, lum, lum * 1.01]), fine * 0.7 + pores * 0.3

if __name__ == "__main__":
    save("asphalt", *asphalt(0.215, 0.10, "asphalt", wear=0.0), 3.0)
    save("apron", *asphalt(0.34, 0.08, "apron", speck=0.35), 2.2)
    save("runoff", *asphalt(0.30, 0.07, "runoff", speck=0.3), 2.0)
    save("grass", *grass((0.20, 0.40, 0.12), "grass"), 2.5)
    save("terrain", *grass((0.23, 0.38, 0.14), "terrain", dry=0.5), 2.0)
    save("gravel", *gravel("gravel"), 6.0)
    save("sand", *sand(), 2.5)
    save("concrete", *concrete(), 1.5)
