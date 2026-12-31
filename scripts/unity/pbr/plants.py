"""The trees' leaves, needles, fronds and bark and the grass's tufts, put together from photographed ones (CC0):
ambientCG's LeafSet014/019/024 and Foliage001/006/007/008, and Poly Haven's bark scans. Each picture is one card: a whole
twig, branch or tuft, its leaves laid over one another from the back (in shade) to the front.
  python3 plants.py <folder with the zuujis-cc0 clones: ambientcg-atlases, polyhaven-textures-wood, …>
Writes leaf_a, needle_a, frond_a, tuft_a (.png, clear round the edges) and bark/firbark/palmbark _a, _n (.jpg) into RL_HD."""
import cv2, glob, numpy as np, os, sys
SRC = sys.argv[1]; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../../../unity/com.racelimit.game/Runtime/Resources/RL_HD/")
R = np.random.default_rng(5)
def sprites(id_, least=2500):
    """the leaves in a scan, each on its own: colour (light, not sRGB) and opacity"""
    d = f"{SRC}/ambientcg-atlases/{id_}/2K-JPG/{id_}_2K-JPG_"; c = (cv2.imread(d + "Color.jpg").astype(np.float32) / 255) ** 2.2; o = cv2.imread(d + "Opacity.jpg", 0).astype(np.float32) / 255
    n, lab, st, _ = cv2.connectedComponentsWithStats((o > .5).astype(np.uint8)); out = []
    for k in range(1, n):
        x, y, w, h, a = st[k]
        if a < least: continue
        m = cv2.dilate((lab[y:y + h, x:x + w] == k).astype(np.uint8), np.ones((3, 3))); out.append(np.dstack([c[y:y + h, x:x + w], o[y:y + h, x:x + w] * m]))
    return out
def lay(cv, s, root, ang, length, width=1., shade=1., tint=(1, 1, 1), up=True):
    """lays leaf s (its stalk at the bottom, or with up=False at the right) on the canvas: stalk at `root`, pointing along `ang` (0 = right, clockwise)"""
    h, w = s.shape[:2]; f = length / (h if up else w); d, n = np.array([np.cos(ang), np.sin(ang)]) * f, np.array([-np.sin(ang), np.cos(ang)]) * f * width
    if up: M = np.column_stack([n, -d, np.array(root) - n * w / 2 + d * h])
    else: M = np.column_stack([-d, n, np.array(root) + d * w - n * h / 2])
    H, W = cv.shape[:2]; k = f if f < .5 else 1
    if k < 1: s = cv2.resize(s, (max(2, int(w * k * 1.5)), max(2, int(h * k * 1.5))), interpolation=cv2.INTER_AREA); M[:, 0] *= w / s.shape[1]; M[:, 1] *= h / s.shape[0]
    q = np.float32([[0, 0], [s.shape[1], 0], [0, s.shape[0]], [s.shape[1], s.shape[0]]]) @ M[:, :2].T + M[:, 2]; x0, y0 = np.maximum(np.floor(q.min(0)).astype(int) - 1, 0); x1, y1 = np.minimum(np.ceil(q.max(0)).astype(int) + 2, [W, H])
    if x1 <= x0 or y1 <= y0: return
    M = M.copy(); M[:, 2] -= (x0, y0); p = cv2.warpAffine(s, M.astype(np.float32), (int(x1 - x0), int(y1 - y0)), flags=cv2.INTER_LINEAR); a = p[..., 3:]; g = cv[y0:y1, x0:x1]
    g[..., :3] = g[..., :3] * (1 - a) + p[..., :3] * np.float32(tint)[::-1] * shade * a; g[..., 3:] = g[..., 3:] * (1 - a) + a
def stick(cv, a, b, w, col=(.045, .06, .085)):
    m = np.zeros(cv.shape[:2], np.uint8); cv2.line(m, tuple(int(v * 8) for v in a), tuple(int(v * 8) for v in b), 255, max(1, int(w)), cv2.LINE_AA, 3); m = (m / 255.)[..., None].astype(np.float32); cv[..., :3] = cv[..., :3] * (1 - m) + np.float32(col) * m; cv[..., 3:] = np.maximum(cv[..., 3:], m)
def save(name, cv, size, mean=None):
    """smaller, with the colour carried on into the clear part (so no dark or white edges), as a .png"""
    a = cv[..., 3:]; c = cv[..., :3] * a; c = cv2.resize(c, size, interpolation=cv2.INTER_AREA); a = cv2.resize(cv[..., 3], size, interpolation=cv2.INTER_AREA)[..., None]
    if mean: k = (np.float32(mean[::-1]) / 255) ** 2.2 / (c.reshape(-1, 3).sum(0) / a.sum()); c = c * k
    c = np.where(a > 0, c / np.maximum(a, 1e-3), 0); g = c.mean(2, keepdims=True); c = (g + (c - g) * .85) * a # (a touch less green than the scanner's lamps made them)
    f, w = c.copy(), a.copy()
    for s in (2, 6, 20, 80, 300): f += cv2.GaussianBlur(c, (0, 0), s) * .02; w += cv2.GaussianBlur(a[..., 0], (0, 0), s)[..., None] * .02
    col = np.where(a > .6, c / np.maximum(a, 1e-3), f / np.maximum(w, 1e-5)); g = np.clip(col, 0, 1) ** (1 / 2.2) * 255; al = np.clip((a - .12) / .72, 0, 1) * 255
    cv2.imwrite(OUT + name + ".png", np.dstack([g, al]).round().astype(np.uint8), [cv2.IMWRITE_PNG_COMPRESSION, 9]); print(name, "cover", round(float((al > 107).mean()), 2))
def leaf():
    N = 2048; cv = np.zeros((N, N, 4), np.float32); L = sprites("LeafSet024") * 2 + sprites("LeafSet014"); U = np.array([N / 2, N * .62])
    for shade, count in [(.34, 15), (.55, 15), (.8, 14), (1.12, 12)]:
        tw = [] # (each layer its own twigs, spreading from the middle, more of them upwards; each with a couple of side shoots)
        for k in range(count):
            a = -np.pi / 2 + (k / count - .5) * 6.0 + R.uniform(-.2, .2); ln = N * R.uniform(.27, .44) * (.72 + .28 * np.cos((a + np.pi / 2) * .7)); shoots = [(U + R.normal(0, .05, 2) * N, a, ln)]
            for (p, a, ln) in shoots:
                bend = R.uniform(-.7, .7); seg = 14
                for i in range(seg):
                    q = p + np.array([np.cos(a), np.sin(a)]) * ln / seg; a += bend / seg; stick(cv, p, q, 6 * (1 - i / seg) + 2); tw.append((q, a, i / seg)); p = q
                    if ln > N * .2 and i in (4, 8): shoots.append((q, a + R.choice([-1, 1]) * R.uniform(.5, .9), ln * R.uniform(.35, .5)))
        R.shuffle(tw)
        for (p, a, t) in tw:
            for side in (-1, 1):
                if R.random() < .12: continue
                g = R.uniform(.8, 1.2); lay(cv, L[R.integers(len(L))], p + R.normal(0, 7, 2), a + side * R.uniform(.35, 1.25), N * R.uniform(.036, .056) * (1 - .2 * t), R.uniform(.45, 1), shade * g, (R.uniform(.86, 1.16), 1, R.uniform(.8, 1.05)))
    save("leaf_a", cv, (1024, 1024), (74, 100, 42))
def needle():
    """a spruce branch: a stem with side shoots of different lengths, gaps between them, ragged at the ends"""
    W, H = 2048, 1024; cv = np.zeros((H, W, 4), np.float32); S = sorted(sprites("LeafSet019", 20000), key=lambda s: s.shape[1]); y = lambda x: H / 2 + 14 * np.sin(x / W * 5)
    for shade, n in ((.45, 9), (.75, 10), (1.05, 9)):
        for s in (-1, 1):
            for k in range(n):
                t = (k + R.uniform(0, .9)) / n; x = W * (.02 + .84 * t); ln = H * (.56 * (1 - t) ** .6 + .15) * R.uniform(.55, 1.12); a = s * R.uniform(.55, 1.0) * (1 - .35 * t)
                lay(cv, S[R.integers(len(S))], (x, y(x)), a, ln, R.uniform(.42, .62), shade * R.uniform(.8, 1.15), up=False)
                if ln > H * .4 and R.random() < .6: q = ln * R.uniform(.3, .55); lay(cv, S[0], (x + np.cos(a) * q, y(x) + np.sin(a) * q), a + R.choice([-1, 1]) * .6, ln * R.uniform(.3, .45), .55, shade * R.uniform(.85, 1.15), up=False)
    lay(cv, S[-1], (W * .72, y(W * .8)), 0, W * .275, .45, 1.05, up=False)
    for x in range(0, int(W * .9), 32): stick(cv, (x, y(x)), (x + 34, y(x + 34)), 13 * (1 - x / W) + 3, (.03, .045, .07))
    save("needle_a", cv, (1024, 512), (58, 80, 48))
def frond():
    W, H = 2048, 512; cv = np.zeros((H, W, 4), np.float32); L = [s for s in sprites("Foliage001", 6000) if s.shape[0] > 6 * s.shape[1]]
    for shade, off in ((.55, 0), (1.05, .5)):
        n = 62
        for k in range(n):
            t = (k + off) / n; x = W * (.015 + .95 * t); ln = H * .56 * np.clip(np.sin(np.pi * min(1, t * .9 + .12)) ** .6, .15, 1) / np.sin(.95)
            for s in (-1, 1): lay(cv, L[R.integers(len(L))], (x, H / 2), s * (.98 - .55 * t + R.normal(0, .05)), ln * R.uniform(.9, 1.06), 1.25, shade * R.uniform(.85, 1.15), (R.uniform(.9, 1.2), 1, .8))
    stick(cv, (0, H / 2), (W * .97, H / 2), 13, (.06, .13, .16)); save("frond_a", cv, (1024, 256), (86, 104, 52))
def tuft():
    N = 1536; cv = np.zeros((N, N, 4), np.float32); B = [s for s in sprites("Foliage001", 6000) if s.shape[0] > 5 * s.shape[1]] * 2 + [s for s in sprites("Foliage006", 6000) if s.shape[0] > 5 * s.shape[1]]; T = sprites("Foliage007", 4000)
    for shade, n in ((.75, 120), (.88, 120), (1.0, 90)):
        for k in range(n):
            x = N * R.normal(.5, .15); a = -np.pi / 2 + (x / N - .5) * 1.5 + R.normal(0, .17); ln = N * R.uniform(.3, .9) * (1 - abs(x / N - .5) * .9); dry = R.random() < .1
            lay(cv, B[R.integers(len(B))] if R.random() < .75 else T[R.integers(len(T))], (x, N * 1.005), a, ln, R.uniform(.3, .55), shade * R.uniform(.8, 1.2) * (.85 if dry else 1), (1.7, 1.15, .9) if dry else (R.uniform(.9, 1.15), 1, .9))
    save("tuft_a", cv, (768, 768), (106, 117, 58))
def blades():
    """a strip of lawn seen from the side, 1.2 m long and 22 cm high, joining up with itself: fine blades of many lengths, dark at the root"""
    W, H, K = 2048, 384, 2; cv = np.zeros((H * K, W * K, 4), np.float32); r = np.random.default_rng(9); pal = np.float32([(96, 112, 46), (84, 102, 42), (108, 120, 56), (120, 124, 66), (76, 94, 40), (134, 128, 78)]) / 255.
    for layer, (n, shade) in enumerate(((620, .62), (560, .82), (420, 1.0))):
        for _ in range(n):
            x = r.uniform(0, W) * K; ln = H * K * np.clip(r.gamma(5, .085), .12, .97); lean = r.normal(0, .2) * ln; bend = r.normal(0, .16) * ln; w = r.uniform(3.2, 7.5) * K; c = pal[r.integers(0, 6) if r.random() < .3 else r.integers(0, 3)] ** 2.2 * shade * r.uniform(.8, 1.22); t = np.linspace(0, 1, 12); cx = x + lean * t + bend * t * t; cy = H * K - ln * t; hw = w / 2 * (1 - t ** 1.7) + .4
            for j in range(11):
                col = c * (.42 + .72 * ((t[j] + t[j + 1]) / 2) ** .7); quad = np.array([[cx[j] - hw[j], cy[j]], [cx[j] + hw[j], cy[j]], [cx[j + 1] + hw[j + 1], cy[j + 1]], [cx[j + 1] - hw[j + 1], cy[j + 1]]])
                for o in (-W * K, 0, W * K):
                    if (quad[:, 0] + o).max() < 0 or (quad[:, 0] + o).min() > W * K: continue
                    cv2.fillConvexPoly(cv, np.round((quad + [o, 0]) * 16).astype(np.int32), (float(col[2]), float(col[1]), float(col[0]), 1.), cv2.LINE_8, 4)
    save("blades_a", cv, (W, H), (101, 111, 55))
def bark():
    P = {"bark": ("polyhaven-textures-wood", "bark_brown_02", (104, 94, 80), .55), "firbark": ("polyhaven-models-nature-2", "fir_tree_01", (92, 78, 66), .9), "palmbark": ("polyhaven-textures-wood-2", "palm_bark", (128, 112, 92), .9)}
    for k, (repo, n, mean, sat) in P.items():
        q = f"{SRC}/{repo}/{n}/2k/"; f = lambda m: (glob.glob(q + f"{n}_{m}_2k.jpg") or glob.glob(q + f"textures/{n}_bark_{m}_2k.jpg"))[0]
        c = (cv2.imread(f("diff")).astype(np.float32) / 255) ** 2.2; c = cv2.resize(c, (1024, 1024), interpolation=cv2.INTER_AREA); g = c.mean(2, keepdims=True); c = g + (c - g) * sat; c *= (np.float32(mean[::-1]) / 255) ** 2.2 / c.reshape(-1, 3).mean(0)
        cv2.imwrite(OUT + k + "_a.jpg", (np.clip(c, 0, 1) ** (1 / 2.2) * 255).round().astype(np.uint8), [1, 91]); cv2.imwrite(OUT + k + "_n.jpg", cv2.resize(cv2.imread(f("nor_gl")), (1024, 1024), interpolation=cv2.INTER_AREA), [1, 93]); print(k)
if __name__ == "__main__":
    for f in sys.argv[2:] or ["leaf", "needle", "frond", "tuft", "bark"]: globals()[f]()
