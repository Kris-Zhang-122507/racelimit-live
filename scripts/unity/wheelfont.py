# The letters for the steering wheel's display (Runtime/WheelScreen.cs), drawn from Barlow Condensed Bold at the exact sizes it
# uses, as 8-bit coverage: python3 wheelfont.py <Fonts folder> <Runtime/Resources/RL_WheelFont.bytes>
import sys, struct; from PIL import Image, ImageDraw, ImageFont
D = "0123456789"; UP = "ABCDEFGHIJKLMNOPQRSTUVWXYZ"
SETS = [(300, "NR12345678"), (128, D + "PLBOX+.− "), (76, UP + D + " "), (60, D + ":.+−% "), (46, UP + D + ".%:+−/ "), (34, UP + D + "kmh/ .:+−%")]
K = 0.75; out = []
for size, chars in SETS:
    f = ImageFont.truetype(sys.argv[1] + "/BarlowCondensed_700Bold.ttf", round(size * K * 4)); cap = -f.getbbox("H", anchor="ls")[1] / 4
    for c in chars:
        x0, y0, x1, y1 = f.getbbox(c, anchor="ls"); adv = f.getlength(c) / 4
        if c == " " or x1 <= x0: out.append((size, c, 0, 0, 0, 0, adv, b"")); continue
        L, T = x0 // 4 - 1, y0 // 4 - 1; w, h = (x1 + 3) // 4 + 1 - L, (y1 + 3) // 4 + 1 - T
        im = Image.new("L", (w * 4, h * 4)); ImageDraw.Draw(im).text((-L * 4, -T * 4), c, font=f, fill=255, anchor="ls")
        out.append((size, c, w, h, L, round(T + cap / 2), adv, im.resize((w, h), Image.BOX).tobytes()))
b = struct.pack("<i", len(out))
for s, c, w, h, x, y, a, d in out: b += struct.pack("<hhhhhhf", s, ord(c), w, h, x, y, a) + d
open(sys.argv[2], "wb").write(b); print(len(out), "letters,", len(b) // 1024, "KB")
