#!/usr/bin/env python3
"""The skies (Runtime/Resources/RL_Sky): real sky photographs from Poly Haven's "pure skies" (CC0), turned into pictures
Unity's own Skybox/Panoramic shader shows, and skies.json: for each one where its sun stands, how strong and what colour
its light is, and the colour of the haze at its horizon, so the sun, the shadows and the distance all match the photo.

  python3 -I sky.py <folder with <name>_puresky/<name>_puresky_2k.hdr> <RL_Sky folder>
  (photos: github.com/zuujis-cc0/polyhaven-hdris-pure-skies)

Each picture is 4096 x 2048, whole sphere; brightness is stored divided by `range` (the sky's own light, sun left out,
averages LIGHT). Under the horizon the photo is replaced by haze and ground, as that is what the light from below is.
Night skies are made here: the same clouds, lit from beneath by the town, or clear with the Milky Way. The stars
themselves are drawn by the game as sharp points (RLSky.Stars) from stars.txt, which this writes too: thousands over the
desert, a handful over a city. The brightest stand where they do in the real sky (from 26 degrees north, a March evening)."""
import sys, os, json
import numpy as np, cv2
SRC, OUT = sys.argv[1], sys.argv[2]; os.makedirs(OUT, exist_ok=True)
W, H, LIGHT = 4096, 2048, 0.5
lum = lambda a: a @ np.array([.2126, .7152, .0722], np.float32)
el = (90 - (np.arange(H) + .5) * 180 / H).astype(np.float32)[:, None]            # each row's height over the horizon, degrees
smooth = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))

def load(name):
    a = cv2.imread(f"{SRC}/{name}_puresky/{name}_puresky_2k.hdr", cv2.IMREAD_UNCHANGED)
    if a is None: sys.exit("no photo of " + name)
    return a[..., ::-1].astype(np.float32)

def big(a):
    "twice the size, in logarithms (the sun is 100,000 times the sky), wrapped round, with the clouds' edges kept crisp"
    p = 16; l = np.log(np.maximum(a, 1e-4)); l = np.concatenate([l[:, -p:], l, l[:, :p]], 1)
    l = cv2.resize(l, None, fx=2, fy=2, interpolation=cv2.INTER_CUBIC); s = cv2.GaussianBlur(l, (0, 0), 2.2); s2 = cv2.GaussianBlur(l, (0, 0), 9)
    l = l + np.clip(l - s, -.12, .12) * .9 + np.clip(l - s2, -.2, .2) * .18
    return np.exp(l[:, 2 * p:-2 * p])

def below(a, ground):
    "the haze carries on down from the horizon, then the ground's colour"
    row = cv2.GaussianBlur(np.tile(a[int(H * .488):int(H * .497)].mean(0, keepdims=True), (1, 3, 1)), (0, 0), 90, sigmaY=.1)[:, W:2 * W]
    mid = np.median(row, 1, keepdims=True); row = np.minimum(row, mid * 2.2)                                    # (a setting sun doesn't shine through the ground)
    k = smooth(.6, -.6, el)[..., None]; g = smooth(-1, -16, el)[..., None]
    return a * (1 - k) + (row * (1 - g) + np.array(ground, np.float32) * g) * k

def save(name, a, rng):
    a = np.where(a > rng * .5, rng * .5 + rng * .5 * (1 - np.exp(-(a - rng * .5) / (rng * .5))), a) / rng       # (what's brighter fades into the brightest)
    s = np.where(a <= .0031308, a * 12.92, 1.055 * np.maximum(a, 1e-6) ** (1 / 2.4) - .055) * 255
    s = s + np.random.default_rng(3).normal(0, .45, s.shape[:2])[..., None]                                  # (a grain finer than the eye sees, so smooth skies don't band)
    cv2.imwrite(f"{OUT}/{name}.jpg", np.clip(np.round(s), 0, 255).astype(np.uint8)[..., ::-1], [cv2.IMWRITE_JPEG_QUALITY, 93, cv2.IMWRITE_JPEG_SAMPLING_FACTOR, cv2.IMWRITE_JPEG_SAMPLING_FACTOR_444])

skies = []; CLOUD = dict(clear=.22, noon=.22, cumulus=.27, summer=.26, wisps=.3, heavy=.33, evening=.28, dusk=.28, night_city=.4, night_clear=0.) # (how much moving cloud Ultra adds in front)
def day(name, photo, sun=None, light=1., tint=(1, 1, 1), night=False, colour=None, soft=.9):
    a = load(photo); h, w = a.shape[:2]; L = lum(a); up = L[:h // 2]
    y, x = np.unravel_index(cv2.GaussianBlur(up, (0, 0), 4).argmax(), up.shape); th = (np.arange(h // 2) + .5) * np.pi / h
    p97 = np.percentile(up, 97); wt = (np.sin(th) * np.cos(th))[:, None]; E = (np.minimum(up, p97) * wt).sum() / (wt.sum() * w)
    S = (np.maximum(up - p97, 0) * np.sin(th)[:, None]).sum() * (np.pi / h) * (2 * np.pi / w) / np.pi
    c = a[max(0, y - 3):y + 4, max(0, x - 3):x + 4].mean((0, 1)); c = c / c.max(); c = c * .55 + np.array([1, .95, .88]) * .45
    k = LIGHT * light / E; a = big(a) * k * np.array(tint, np.float32); g = lum(a)[..., None]; a = g + (a - g) * soft # (the photos' blue is stronger than the eye's)
    hz = a[int(H * .470):int(H * .494)]; far = np.ones(W, bool); sx = int((x + .5) / w * W); far[np.arange(sx - W // 7, sx + W // 7) % W] = False
    haze = np.minimum(hz[:, far].mean((0, 1)), 1.1)
    a = below(a, np.array([.21, .20, .175]) * (.35 + .65 * light) * (1 if not night else .5)); save(name, a, 4. if not night else 1.)
    skies.append(dict(name=name, night=night, range=4. if not night else 1., sunU=round((x + .5) / w, 4), sunHeight=round(float(90 - (y + .5) * 180 / h), 1),
        sun=round(float(sun if sun is not None else np.clip(S / E * LIGHT, .9, 2.1)), 2), colour=[round(float(v), 3) for v in (colour or c / c.max())], haze=[round(float(v), 3) for v in haze]))
    print(skies[-1])

# the sky's own coordinates (right ascension in hours, declination in degrees) to where a thing stands here: its place in the picture (0..1) and its height
LAT, LST = np.radians(26.), 9.2
def stand(ra, dec):
    t = np.radians((LST - np.asarray(ra, float)) * 15); d = np.radians(dec); h = np.arcsin(np.sin(LAT) * np.sin(d) + np.cos(LAT) * np.cos(d) * np.cos(t)); az = np.arctan2(-np.cos(d) * np.sin(t), np.cos(LAT) * np.sin(d) - np.sin(LAT) * np.cos(d) * np.cos(t)); return (az / (2 * np.pi)) % 1, np.degrees(h)
def milky():
    "the Milky Way: a soft uneven band, a few degrees wide, with darker lanes in it"
    y, x = np.mgrid[0:H, 0:W].astype(np.float32); az = x / W * 2 * np.pi; h = np.radians(np.clip(90 - y * 180 / H, 0, 90)); d = np.arcsin(np.clip(np.sin(LAT) * np.sin(h) + np.cos(LAT) * np.cos(h) * np.cos(az), -1, 1)); t = np.arctan2(-np.sin(az) * np.cos(h), np.cos(LAT) * np.sin(h) - np.sin(LAT) * np.cos(h) * np.cos(az)); ra = np.radians(LST * 15) - t
    pr, pd = np.radians(192.86), np.radians(27.13); b = np.arcsin(np.sin(pd) * np.sin(d) + np.cos(pd) * np.cos(d) * np.cos(ra - pr)); r = np.random.default_rng(5); n = np.zeros((H, W), np.float32)
    for k, w in ((90, .5), (36, .3), (14, .2)): q = cv2.GaussianBlur(np.tile(r.normal(0, 1, (H // 4, W // 4)).astype(np.float32), (1, 3)), (0, 0), k / 4)[:, W // 4:W // 2]; n += cv2.resize(q / q.std(), (W, H), interpolation=cv2.INTER_CUBIC) * w
    b = np.degrees(b) + n * 3.2; return np.clip(np.exp(-(b / 8.5) ** 2) * (1 + .42 * n) - .5 * np.exp(-((b - 1.2) / 1.7) ** 2) * np.clip(.4 + n, 0, 1), 0, 2)
# name: right ascension, declination, magnitude, how blue (-1 orange .. 1 blue)
REAL = [(6.752, -16.7, -1.46, .7), (6.399, -52.7, -.74, .4), (14.261, 19.2, -.05, -.8), (18.616, 38.8, .03, .8), (5.278, 46.0, .08, -.1), (5.242, -8.2, .13, 1), (7.655, 5.2, .37, .2), (5.919, 7.4, .5, -1), (4.599, 16.5, .86, -.8), (13.420, -11.2, .97, 1), (7.755, 28.0, 1.14, -.5), (7.577, 31.9, 1.58, .7),
 (10.139, 12.0, 1.4, .8), (5.418, 6.3, 1.64, 1), (5.438, 28.6, 1.65, .8), (5.603, -1.2, 1.69, 1), (5.679, -1.9, 1.74, 1), (5.533, -.3, 2.23, 1), (5.796, -9.7, 2.06, 1), (5.588, -5.9, 2.77, 1), (5.585, 9.9, 3.4, 1), (6.378, -18.0, 1.98, 1), (6.977, -29.0, 1.5, 1), (7.140, -26.4, 1.84, .4), (7.402, -29.3, 2.45, 1), (6.629, 16.4, 1.93, .7),
 (11.062, 61.8, 1.79, -.5), (11.031, 56.4, 2.37, .7), (11.897, 53.7, 2.44, .7), (12.257, 57.0, 3.31, .7), (12.900, 56.0, 1.77, .7), (13.399, 54.9, 2.27, .7), (13.792, 49.3, 1.86, 1), (2.530, 89.3, 1.98, 0), (14.845, 74.2, 2.08, -.8), (15.345, 71.8, 3.05, .5), (10.333, 19.8, 2.08, -.6), (11.235, 20.5, 2.56, .6), (11.818, 14.6, 2.14, .6), (10.122, 16.8, 3.52, .4), (9.764, 23.8, 2.98, -.2), (11.237, 15.4, 3.34, .7), (9.460, -8.7, 1.98, -.7),
 (12.263, -17.5, 2.59, .9), (12.573, -23.4, 2.65, -.1), (12.498, -16.5, 2.95, .8), (12.169, -22.6, 3.0, -.5), (8.745, -54.7, 1.96, .6), (8.375, -59.5, 1.86, -.7), (9.220, -69.7, 1.68, .7), (8.159, -47.3, 1.78, 1), (9.133, -43.4, 2.21, -.8), (8.060, -40.0, 2.25, 1), (3.791, 24.1, 2.87, .9), (3.782, 24.4, 3.7, .9), (3.763, 24.1, 3.7, .9), (3.819, 24.05, 3.6, .9), (3.405, 49.9, 1.79, .1), (3.136, 41.0, 2.12, .8), (5.992, 44.9, 1.9, .5), (5.995, 37.2, 2.62, .7), (4.950, 33.2, 2.69, -.7), (5.627, 21.1, 3.0, .9), (4.477, 15.9, 3.4, -.3), (4.330, 15.6, 3.65, -.4), (4.382, 17.5, 3.76, -.4)]
STARS = []
def heaven(name, n, cloud, strong):
    r = np.random.default_rng(17); u, h = stand([q[0] for q in REAL], [q[1] for q in REAL]); mag = np.array([q[2] for q in REAL]); blue = np.array([q[3] for q in REAL], float)
    # (the rest are made up, as many of each brightness as there really are: three and a half times more for every step fainter)
    m = n * 2; faint = np.clip(6.1 + np.log10(np.maximum(r.random(m), 1e-9)) / .52, 2.6, 6.1); u = np.concatenate([u, r.random(m)]); h = np.concatenate([h, np.degrees(np.arcsin(r.random(m) * 2 - 1))]); mag = np.concatenate([mag, faint]); blue = np.concatenate([blue, np.clip(r.normal(.15, .55, m), -1, 1)])
    if name == "dusk": keep = mag < 2.1
    elif cloud is not None: x = np.minimum((u * W).astype(int), W - 1); y = np.clip(((90 - h) / 180 * H).astype(int), 0, H - 1); keep = (mag < 2.7) & (cloud[y, x] < .92) # (over a town: the brightest, in the gaps between the clouds)
    else: keep = np.ones(len(u), bool)
    air = smooth(3 if n > 1000 else 14, 34, h); b = strong * np.clip(10 ** (-.24 * (mag - 1.2)), 0, 2.4) * air; keep &= (h > 2) & (b > .015)
    for i in np.flatnonzero(keep): c = np.array([1 - .16 * max(blue[i], 0), .97 - .10 * abs(blue[i]) * (blue[i] < 0), 1 - .30 * max(-blue[i], 0)]); STARS.append(f"{name} {u[i]:.5f} {h[i]:.2f} {b[i]:.3f} {c[0]:.2f} {c[1]:.2f} {c[2]:.2f}")
    print(name, int(keep.sum()), "stars")

def dark(name, photo, clouds, glow, base, stars):
    a = big(load(photo)); l = lum(a); l = l / cv2.GaussianBlur(l, (0, 0), 160); l = np.clip(l, .3, 2.2)[..., None]
    up = np.maximum(el, 0)[..., None]; g = np.exp(-up / 11) * 1.0 + np.exp(-up / 34) * .32
    s = np.array(base, np.float32) * (1 + .5 * np.exp(-up / 30)) + np.array(glow, np.float32) * g * (1 - clouds + clouds * l)
    if stars: s += milky()[..., None] * np.array([.021, .0205, .022], np.float32) * smooth(4, 30, el)[..., None] * stars
    heaven(name, 3600 if stars else 90, None if stars else l[..., 0], 1. if stars else .55)
    hz = s[int(H * .47):int(H * .494)].mean((0, 1)); s = below(np.broadcast_to(s, (H, W, 3)).astype(np.float32), np.array(base) * .8); save(name, s, .5)
    skies.append(dict(name=name, night=True, range=.5, sunU=.5, sunHeight=0, sun=0, colour=[1, 1, 1], haze=[round(float(v), 4) for v in hz])); print(skies[-1])

day("clear", "kloofendal_43d_clear")
day("noon", "qwantani_noon")
day("cumulus", "kloofendal_48d_partly_cloudy", sun=1.7, soft=.72)
day("summer", "sunflowers", tint=(1.0, 1.0, 1.06))
day("wisps", "kloofendal_38d_partly_cloudy", sun=1.5)
day("heavy", "kloppenheim_03", sun=1.05, light=.9)
day("evening", "table_mountain_1", sun=1.8)
day("dusk", "industrial_sunset_02", sun=0, light=.16, night=True)
dark("night_city", "kloppenheim_03", .8, (.060, .046, .042), (.0045, .006, .012), 0)
dark("night_clear", "kloofendal_43d_clear", 0, (.024, .021, .024), (.003, .0045, .011), .5)
heaven("dusk", 60, None, .6)
for q in skies:
    if q["name"] == "evening": q["haze"] = [.60, .66, .67] # (the low sun's own glare isn't the colour of the distance)
open(f"{OUT}/stars.txt", "w").write("\n".join(STARS) + "\n")
for q in skies: q['cloud'] = CLOUD[q['name']]
json.dump(dict(skies=skies), open(f"{OUT}/skies.json", "w"), indent=1)
