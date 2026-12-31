#!/usr/bin/env python3
"""The skies (Runtime/Resources/RL_Sky): real sky photographs from Poly Haven's "pure skies" (CC0), turned into pictures
Unity's own Skybox/Panoramic shader shows, and skies.json: for each one where its sun stands, how strong and what colour
its light is, and the colour of the haze at its horizon, so the sun, the shadows and the distance all match the photo.

  python3 -I sky.py <folder with <name>_puresky/<name>_puresky_2k.hdr> <RL_Sky folder>
  (photos: github.com/zuujis-cc0/polyhaven-hdris-pure-skies)

Each picture is 4096 x 2048, whole sphere; brightness is stored divided by `range` (the sky's own light, sun left out,
averages LIGHT). Under the horizon the photo is replaced by haze and ground, as that is what the light from below is.
Night skies are made here: the same clouds, lit from beneath by the town, or clear with a few stars."""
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

def dark(name, photo, clouds, glow, base, stars):
    a = big(load(photo)); l = lum(a); l = l / cv2.GaussianBlur(l, (0, 0), 160); l = np.clip(l, .3, 2.2)[..., None]
    up = np.maximum(el, 0)[..., None]; g = np.exp(-up / 11) * 1.0 + np.exp(-up / 34) * .32
    s = np.array(base, np.float32) * (1 + .5 * np.exp(-up / 30)) + np.array(glow, np.float32) * g * (1 - clouds + clouds * l)
    if stars:
        r = np.random.default_rng(11); n = 5200; z = r.random(n); yy = (np.arccos(z) / np.pi * H).astype(int); xx = r.integers(0, W, n); m = r.random(n) ** 7
        st = np.zeros((H, W), np.float32); np.maximum.at(st, (yy, xx), (.05 + .8 * m)); st = np.maximum(st * .6, cv2.GaussianBlur(st, (0, 0), .7))
        s += st[..., None] * np.array([.95, .97, 1.05], np.float32) * smooth(6, 28, el)[..., None] * stars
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
for q in skies: q['cloud'] = CLOUD[q['name']]
json.dump(dict(skies=skies), open(f"{OUT}/skies.json", "w"), indent=1)
