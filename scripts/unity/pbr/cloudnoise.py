"""The three-dimensional noise the clouds are made of (RLStorm.hlsl), tiling in every direction.
  python3 cloudnoise.py  ->  Runtime/Resources/RL_Weather/RL_CloudShape.bytes  (96 x 96 x 96, 2 bytes: billowy puffs, and round cells on their own)
                             Runtime/Resources/RL_Weather/RL_CloudDetail.bytes (32 x 32 x 32, 1 byte: small round cells that eat into the edges)"""
import numpy as np, os
from scipy.spatial import cKDTree
rng = np.random.default_rng(11)
def worley(n, f): # 1 at a cell's middle, 0 far from any
    g = (np.stack(np.meshgrid(*[np.arange(f)] * 3, indexing="ij"), -1) + rng.random((f, f, f, 3))).reshape(-1, 3) / f
    c = np.concatenate([g + np.array(o) for o in np.ndindex(3, 3, 3)]) - 1; c = c[((c > -1.01 / f) & (c < 1 + 1.01 / f)).all(1)]
    p = (np.stack(np.meshgrid(*[np.arange(n)] * 3, indexing="ij"), -1).reshape(-1, 3) + .5) / n; d, _ = cKDTree(c).query(p); return np.clip(1 - d * f, 0, 1).reshape(n, n, n)
def perlin(n, f):
    G = rng.normal(size=(f, f, f, 3)); G /= np.linalg.norm(G, axis=-1, keepdims=True); x = (np.arange(n) + .5) / n * f; i = np.floor(x).astype(int); t = x - i; s = t * t * t * (t * (t * 6 - 15) + 10); out = 0
    for a in (0, 1):
        for b in (0, 1):
            for c in (0, 1):
                g = G[np.ix_((i + a) % f, (i + b) % f, (i + c) % f)]; dot = g[..., 0] * (t - a)[:, None, None] + g[..., 1] * (t - b)[None, :, None] + g[..., 2] * (t - c)[None, None, :]
                out = out + dot * (s if a else 1 - s)[:, None, None] * (s if b else 1 - s)[None, :, None] * (s if c else 1 - s)[None, None, :]
    return out
def remap(x, a, b, c, d): return c + (x - a) / (b - a) * (d - c)
N = 96; p = sum(perlin(N, f) * .5 ** k for k, f in enumerate((4, 8, 16, 32))); p = np.clip(remap(p, np.percentile(p, .5), np.percentile(p, 99.5), 0, 1), 0, 1)
w = [worley(N, f) for f in (4, 8, 16, 32)]; wf = w[0] * .625 + w[1] * .25 + w[2] * .125; pw = np.clip(remap(p, 0, 1, wf, 1), 0, 1); wl = w[1] * .625 + w[2] * .25 + w[3] * .125
n1 = lambda x: np.clip(remap(x, np.percentile(x, .3), np.percentile(x, 99.7), 0, 1), 0, 1); S = np.stack([n1(pw), n1(wl)], -1)
n = 32; d = n1(worley(n, 3) * .6 + worley(n, 6) * .28 + worley(n, 12) * .12)
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../unity/com.racelimit.game/Runtime/Resources/RL_Weather/")
# (x fastest, then y, then z, as Unity's 3D textures are)
(S.transpose(2, 1, 0, 3) * 255 + .5).astype(np.uint8).tofile(D + "RL_CloudShape.bytes"); (d.transpose(2, 1, 0) * 255 + .5).astype(np.uint8).tofile(D + "RL_CloudDetail.bytes"); print(S.mean((0, 1, 2)), S.std((0, 1, 2)), d.mean())
