# The Tecpro's pictures: python3 textures.py  → Runtime/Resources/RL_Tecpro/{blocks,cover_*}.png
# blocks.png: one sheet for all the blocks (two shades of grey for the wall blocks, red for the absorbers): their sides with
# the three moulded channels, their tops, and a strip of webbing and dark plastic (the straps run inside the blocks). TecproModel.cs says where each bit is.
# cover_*.png: one printed sponsor sheet each (made-up brands), 3.96 m of it, repeating; the part folded over the top included.
import numpy as np, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter
R = os.path.abspath(os.path.dirname(__file__) + "/../../../"); OUT = R + "/unity/com.racelimit.game/Runtime/Resources/RL_Tecpro/"; F = R + "/unity/com.racelimit.game/Runtime/Resources/RL_Fonts/"
os.makedirs(OUT, exist_ok=True); rng = np.random.default_rng(11)

def noise(h, w, cells, seed):   # soft noise, about 0 ± 1
    r = np.random.default_rng(seed); a = r.normal(size=(max(2, int(h / cells)) + 2, max(2, int(w / cells)) + 2)).astype(np.float32)
    im = np.asarray(Image.fromarray(a).resize((w, h), Image.BICUBIC)); return im / (im.std() + 1e-6)
def marks(h, w, n, seed, long=(40, 260), thick=(1, 4), tilt=0.06, y0=0.0, y1=1.0):  # scuffs along the block, 0..1
    r = np.random.default_rng(seed); im = Image.new("L", (w, h)); d = ImageDraw.Draw(im)
    for _ in range(n):
        x, y, l, a = r.uniform(-40, w), r.uniform(y0, y1) * h, r.uniform(*long), r.uniform(-tilt, tilt); t = r.uniform(*thick)
        pts = [(x + l * k / 8, y + a * l * k / 8 + r.normal() * 1.1) for k in range(9)]; d.line(pts, fill=int(r.uniform(60, 220)), width=int(max(1, t)))
    return np.asarray(im.filter(ImageFilter.GaussianBlur(0.9)), np.float32) / 255

W, H = 2048, 1024; CW, SH, TH = 680, 544, 264
sheet = np.zeros((H, W, 3), np.float32)
def webbing(h, w, seed):   # nylon strap: charcoal, a fine weave, two pale threads along the edges
    y, x = np.mgrid[0:h, 0:w]; b = np.full((h, w), 0.115, np.float32)
    b += 0.022 * np.sign(np.sin(x * np.pi / 2.0) * np.sin(y * np.pi / 2.0)) + 0.012 * noise(h, w, 30, seed) + 0.012 * np.sin(y * np.pi / 3)
    v = y / h; c = np.repeat(b[..., None], 3, 2) * np.array([1.0, 1.02, 1.08], np.float32)
    for q in (0.13, 0.87): c += (np.exp(-((v - q) / 0.022) ** 2) * 0.2)[..., None]
    c *= (1 - 0.35 * np.exp(-(v / 0.05) ** 2) - 0.35 * np.exp(-((1 - v) / 0.05) ** 2))[..., None]
    return c
def side(col, seed, straps):
    y, x = np.mgrid[0:SH, 0:CW].astype(np.float32); up = 1.2 * (1 - y / SH); c = np.ones((SH, CW, 3), np.float32) * np.array(col, np.float32)
    lum = 1 + 0.022 * noise(SH, CW, 90, seed) + 0.012 * noise(SH, CW, 9, seed + 1) + 0.05 * (up / 1.2 - 0.5)          # rotomoulded plastic: a little cloudy, faded higher up
    if straps:
        for yc in (0.22, 0.60, 0.98):                                                                                     # light and shade at the grooves' lips
            lum *= 1 - 0.05 * np.exp(-((up - yc - 0.075) / 0.012) ** 2) - 0.02 * np.exp(-((up - yc + 0.075) / 0.007) ** 2); lum *= 1 + 0.02 * np.exp(-((up - yc + 0.095) / 0.010) ** 2)
    c *= lum[..., None]
    e = np.minimum(x, CW - 1 - x) / CW * 1.5; c *= (1 - 0.28 * np.exp(-(e / 0.03) ** 2))[..., None]                       # darker by the joints
    wear = marks(SH, CW, 46, seed + 2, (20, 200), (1, 2)); c = c * (1 - 0.35 * wear[..., None]) + 0.35 * wear[..., None] * np.clip(np.array(col) * 1.25 + 0.12, 0, 1)
    rub = marks(SH, CW, 9, seed + 3, (90, 420), (3, 11), 0.035, 0.5, 0.9); rub = np.asarray(Image.fromarray((rub * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.2)), np.float32) / 255; c *= (1 - 0.62 * rub)[..., None]   # tyre rubber, at wheel height
    if straps:
        for yc in (0.22, 0.60, 0.98): c *= (1 - 0.05 * (np.abs(up - yc) < 0.075))[..., None]                              # the channels: same plastic, a little shade
    dirt = np.clip(np.exp(-up / 0.075) * (0.50 + 0.07 * noise(SH, CW, 90, seed + 4) + 0.05 * noise(SH, CW, 5, seed + 5)) + 0.07 * np.exp(-up / 0.4), 0, 0.8)[..., None]
    run = np.clip(noise(SH, CW, 7, seed + 6).mean(0, keepdims=True) * 2.2 - 0.5, 0, 1) * np.clip(1.15 - up, 0, 1) ** 2 * 0.10; dirt = np.clip(dirt + run[..., None], 0, 0.8)     # and what the rain washes down
    return c * (1 - dirt) + np.array([0.36, 0.33, 0.28], np.float32) * dirt
def top(col, seed):
    c = np.ones((TH, CW, 3), np.float32) * np.array(col, np.float32); d = np.clip(0.15 + 0.03 * noise(TH, CW, 110, seed) + 0.025 * noise(TH, CW, 3, seed + 1), 0, 0.4)[..., None]   # dust lies on top
    c *= (1 + 0.02 * noise(TH, CW, 70, seed + 2))[..., None]; return c * (1 - d) + np.array([0.47, 0.44, 0.39], np.float32) * d
GREY, WORN, RED = (0.575, 0.58, 0.58), (0.52, 0.52, 0.515), (0.64, 0.085, 0.075)
for k, (col, st) in enumerate(((GREY, True), (WORN, True), (RED, False))): sheet[0:SH, k * CW:(k + 1) * CW] = side(col, 100 + 40 * k, st); sheet[SH:SH + TH, k * CW:(k + 1) * CW] = top(col, 300 + 40 * k)
y0 = SH + TH + 8; sheet[y0:y0 + 72, 0:1024] = webbing(72, 1024, 9)
st = 0.52 + 0.03 * noise(128, 128, 3, 5) + 0.05 * noise(128, 128, 40, 6); sheet[y0:y0 + 128, 1040:1168] = st[..., None] * np.array([1, 1.01, 1.04])
sheet[y0:y0 + 128, 1184:1312] = np.array([0.035, 0.037, 0.042]) * (1 + 0.1 * noise(128, 128, 20, 7))[..., None]
sheet[y0 + 80:, 0:1024] = np.array([0.035, 0.037, 0.042])
srgb = lambda a: Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8))
srgb(np.where(sheet > 0, sheet, 0.035) ** (1 / 1.0)).save(OUT + "blocks.png")

# ---- the sheets ----
CWX, CHY = 2048, 512; MX = CWX / 3.96; MY = CHY / 1.46       # pixels per metre; from the bottom hem up the face (1.16 m) and 0.30 m over the top
FACE = int(CHY - 1.16 * MY)                                    # (the face starts this far down the picture)
def font(p, s): return ImageFont.truetype(p, s)
def text(d, cx, cy, s, f, fill, track=0, stretch=1.0):
    ws = [d.textlength(ch, font=f) + track for ch in s]; w = sum(ws) - track; x = cx - w / 2
    for ch, q in zip(s, ws): d.text((x, cy), ch, font=f, fill=fill, anchor="lm"); x += q
    return w
def cover(name, bg, art):
    S = 2; im = Image.new("RGB", (CWX * S, CHY * S), bg); d = ImageDraw.Draw(im); art(d, S, CWX * S, (FACE + CHY) / 2 * S, (CHY - FACE) * S, im)
    a = np.asarray(im.resize((CWX, CHY), Image.LANCZOS), np.float32) / 255; y, x = np.mgrid[0:CHY, 0:CWX].astype(np.float32); up = (CHY - 1 - y) / MY; mx = x / MX
    # woven vinyl stretched over blocks: soft pulls from the eyelets, a crease at the fold, grime along the bottom (all repeating across)
    r = np.random.default_rng(sum(map(ord, name))); lum = np.ones_like(up)
    for q in range(1, 9): lum += 0.010 / q ** 0.5 * np.sin(2 * np.pi * (q * mx / 3.96 + r.uniform()) + up * r.uniform(-3, 3)) * r.uniform(0.4, 1)
    pitch = 0.44; ph = (mx / pitch) % 1 - 0.5
    for edge, sgn in ((0.03, 1), (1.13, -1)):
        dv = np.clip((up - edge) * sgn, 0, None); lum += 0.075 * np.exp(-dv / 0.10) * np.cos(ph * 2 * np.pi * 1.0) * np.exp(-np.abs(ph) * 2.2) * np.sin(ph * 26 / (1 + dv * 14))
    lum *= 1 - 0.18 * np.exp(-((up - 1.16) / 0.012) ** 2); lum *= np.where(up < 0.045, 0.90, 1); lum *= 1 - 0.25 * np.exp(-((up - 0.047) / 0.004) ** 2)
    a = a * lum[..., None]; a = a * 0.985 + 0.012
    ex, ey = ph * pitch, up - 0.024; rr = np.hypot(ex, ey)                                                                    # eyelets, with the cord through them
    a = np.where((rr < 0.017)[..., None], np.array([0.62, 0.63, 0.65]) * (0.8 + 14 * np.clip(ey, -0.02, 0.02))[..., None], a); a = np.where((rr < 0.009)[..., None], 0.05, a); a = np.where(((np.abs(ex) < 0.006) & (up < 0.024))[..., None], 0.08, a)
    n = np.tile(noise(CHY, CWX // 2, 60, 77), (1, 2)); g = np.clip(np.exp(-up / 0.07) * (0.36 + 0.05 * n), 0, 0.6)[..., None]; a = a * (1 - g) + np.array([0.52, 0.49, 0.44]) * g
    Image.fromarray((np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)).save(OUT + "cover_" + name + ".png"); print(name)
SA7, SC7, SI8 = F + "Saira_700.ttf", F + "SairaCondensed_700.ttf", F + "SairaItalic_800.ttf"
import glob
def pick(*names):
    for n in names:
        for p in glob.glob("/usr/share/fonts/**/*", recursive=True) + glob.glob(R + "/public/fonts/*"):
            if n.lower() in os.path.basename(p).lower() and p.lower().endswith((".ttf", ".otf")): return p
    return SA7
POP, SERIF, ROUND, MONO = pick("Poppins-Bold", "Montserrat-Bold", "OpenSans-Bold"), pick("PlayfairDisplay-Bold", "Lora-Bold", "DejaVuSerif-Bold", "LiberationSerif-Bold"), pick("Nunito-Black", "Quicksand-Bold", "Comfortaa-Bold", "Ubuntu-B"), pick("SpaceMono-Bold", "DejaVuSansMono-Bold")
def northwind(d, S, w, cy, h, im):   # freight: a compass needle, wide capitals, a pale lower band
    f = font(SA7, int(h * 0.40)); x = w * 0.155; r = h * 0.27; d.ellipse([x - r, cy - r, x + r, cy + r], outline="#F4F6FA", width=int(h * 0.035)); d.polygon([(x + r * 0.62, cy - r * 0.62), (x + r * 0.17, cy + r * 0.17), (x - r * 0.17, cy - r * 0.17)], fill="#F05A28"); d.polygon([(x - r * 0.62, cy + r * 0.62), (x + r * 0.17, cy + r * 0.17), (x - r * 0.17, cy - r * 0.17)], fill="#F4F6FA")
    text(d, w * 0.585, cy - h * 0.045, "NORTHWIND", f, "#F4F6FA", h * 0.022); text(d, w * 0.585, cy + h * 0.27, "WORLDWIDE FREIGHT", font(SA7, int(h * 0.115)), "#9DC3F2", h * 0.05)
def arclight(d, S, w, cy, h, im):    # lighting: an arc of light over the name, on white
    x = w * 0.5; f = font(SI8, int(h * 0.56)); text(d, x + w * 0.05, cy + h * 0.02, "ARCLIGHT", f, "#E2402A", h * 0.0); q = w * 0.13; r = h * 0.34
    for k, c in enumerate(("#E2402A", "#F2803A", "#F8B84A")): rr = r - k * h * 0.085; d.arc([q - rr, cy + h * 0.17 - rr, q + rr, cy + h * 0.17 + rr], 195, 345, fill=c, width=int(h * 0.055))
    d.ellipse([q - h * 0.045, cy + h * 0.125, q + h * 0.045, cy + h * 0.215], fill="#E2402A")
def tideline(d, S, w, cy, h, im):    # watches: a thin serif, a wave through it
    f = font(SERIF, int(h * 0.46)); text(d, w * 0.5, cy - h * 0.05, "Tideline", f, "#F5F1E4", h * 0.015); pts = [(w * 0.27 + i * w * 0.46 / 80, cy + h * 0.29 + np.sin(i / 80 * np.pi * 6) * h * 0.028) for i in range(81)]; d.line(pts, fill="#8FE0D3", width=int(h * 0.022), joint="curve")
def quillon(d, S, w, cy, h, im):     # tools: black on yellow, slanted blocks either side
    for x in (0.02, 0.055, 0.09): d.polygon([(w * x + h * 0.16, cy - h * 0.5), (w * (x + 0.018) + h * 0.16, cy - h * 0.5), (w * (x + 0.018) - h * 0.16, cy + h * 0.5), (w * x - h * 0.16, cy + h * 0.5)], fill="#15161A")
    for x in (0.892, 0.927, 0.962): d.polygon([(w * x + h * 0.16, cy - h * 0.5), (w * (x + 0.018) + h * 0.16, cy - h * 0.5), (w * (x + 0.018) - h * 0.16, cy + h * 0.5), (w * x - h * 0.16, cy + h * 0.5)], fill="#15161A")
    text(d, w * 0.5, cy + h * 0.01, "QUILLON", font(SI8, int(h * 0.68)), "#15161A", h * 0.01)
def bluefern(d, S, w, cy, h, im):    # energy drink: lower case and round, two leaves
    text(d, w * 0.56, cy - h * 0.02, "bluefern", font(ROUND, int(h * 0.56)), "#F3FBF2", -h * 0.005); x = w * 0.165; y = cy + h * 0.02
    for s in (-1, 1):
        p = [(x + s * h * 0.29 * np.sin(np.pi * t) * (0.55 + 0.45 * t), y + h * 0.29 - t * h * 0.60 - (h * 0.05 if s > 0 else 0) * t) for t in np.linspace(0, 1, 40)]; q = [(x + s * h * 0.05 * np.sin(np.pi * t), y + h * 0.29 - t * h * 0.60) for t in np.linspace(1, 0, 40)]; d.polygon(p + q, fill="#BFE86B" if s > 0 else "#F3FBF2")
def racelimit(d, S, w, cy, h, im):   # the game's own: its slash mark
    d.polygon([(w * 0.115, cy + h * 0.27), (w * 0.115 + h * 0.13, cy + h * 0.27), (w * 0.115 + h * 0.38, cy - h * 0.27), (w * 0.115 + h * 0.25, cy - h * 0.27)], fill="#FF9F1C"); d.polygon([(w * 0.115 + h * 0.19, cy + h * 0.27), (w * 0.115 + h * 0.24, cy + h * 0.27), (w * 0.115 + h * 0.49, cy - h * 0.27), (w * 0.115 + h * 0.44, cy - h * 0.27)], fill="#FFFFFF")
    f = font(SI8, int(h * 0.60)); a, b = d.textlength("Race", font=f), d.textlength("Limit", font=f); x = w * 0.60 - (a + b) / 2; d.text((x, cy), "Race", font=f, fill="#FFFFFF", anchor="lm"); d.text((x + a, cy), "Limit", font=f, fill="#FF9F1C", anchor="lm")
if __name__ == "__main__":
    print(POP, SERIF, ROUND)
    for n, bg, a in (("northwind", "#17498F", northwind), ("arclight", "#F3F3F1", arclight), ("tideline", "#0B5F60", tideline), ("quillon", "#F5BE12", quillon), ("bluefern", "#1E7A46", bluefern), ("racelimit", "#17181C", racelimit)): cover(n, bg, a)
