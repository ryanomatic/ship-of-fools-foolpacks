# Keiko's paw swipe (replaces the paddle), its blurred spin frames, and the Paw Blast trinket. Writes packs/Keiko/gear/*.png
import math, os
from PIL import Image, ImageDraw, ImageFilter
HERE = os.path.dirname(os.path.abspath(__file__)); OUT = os.path.join(HERE, '..', 'packs', 'Keiko', 'gear'); os.makedirs(OUT, exist_ok=True)
INK, FUR, SHADE, STRIPE, WHITE, PINK, CLAW = (20, 16, 20, 255), (158, 148, 138, 255), (122, 112, 108, 255), (66, 58, 56, 255), (250, 246, 240, 255), (236, 142, 152, 255), (238, 234, 220, 255)

def arm(W=256, H=717, S=3):
    """Forearm coming up from the bottom, open paw at the top, claws out."""
    im = Image.new('RGBA', (W * S, H * S)); u = W * S / 200; cx = 100 * u; h = H * S / u
    def shape(grow):   # one silhouette, drawn bigger first for the ink line
        m = Image.new('L', im.size); q = ImageDraw.Draw(m); g = grow * u
        q.polygon([(cx - 40 * u - g, 150 * u), (cx + 40 * u + g, 150 * u), (cx + 29 * u + g, (h - 34) * u), (cx - 29 * u - g, (h - 34) * u)], fill=255); q.ellipse([cx - 29 * u - g, (h - 63) * u - g, cx + 29 * u + g, (h - 7) * u + g], fill=255)
        q.ellipse([cx - 66 * u - g, 62 * u - g, cx + 66 * u + g, 186 * u + g], fill=255)
        for x, y, r in ((-57, 78, 25), (-21, 53, 28), (21, 53, 28), (57, 78, 25)): q.ellipse([cx + (x - r) * u - g, (y - r) * u - g, cx + (x + r) * u + g, (y + r) * u + g], fill=255)
        return m
    d = ImageDraw.Draw(im)
    for x, y, a in ((-62, 56, -20), (-23, 27, -6), (23, 27, 6), (62, 56, 20)):
        t = math.radians(a); tip = (cx + x * u + math.sin(t) * 24 * u, y * u - math.cos(t) * 24 * u); b1 = (cx + (x - 9) * u, (y + 8) * u); b2 = (cx + (x + 9) * u, (y + 8) * u); d.polygon([b1, tip, b2], fill=CLAW); d.line([b1, tip, b2], fill=INK, width=int(6 * u), joint='curve')
    im.paste(INK, (0, 0), shape(0)); inside = shape(-7); body = Image.new('RGBA', im.size, FUR); b = ImageDraw.Draw(body)
    b.rectangle([cx + 12 * u, 0, W * S, H * S], fill=SHADE)
    for y in range(225, int(h) - 30, 52): b.polygon([(0, (y - 14) * u), (cx + 6 * u, y * u), (0, (y + 13) * u)], fill=STRIPE); b.polygon([(W * S, (y + 10) * u), (cx + 2 * u, (y + 25) * u), (W * S, (y + 36) * u)], fill=STRIPE)
    b.ellipse([-20 * u, -60 * u, 220 * u, 196 * u], fill=WHITE); im.paste(body, (0, 0), inside); d = ImageDraw.Draw(im)
    d.ellipse([cx - 34 * u, 96 * u, cx + 34 * u, 152 * u], fill=PINK, outline=INK, width=int(4 * u))
    for x, y in ((-55, 80), (-21, 55), (21, 55), (55, 80)): d.ellipse([cx + (x - 13) * u, (y - 16) * u, cx + (x + 13) * u, (y + 16) * u], fill=PINK, outline=INK, width=int(4 * u))
    return im.resize((W, H), Image.LANCZOS)

def spin(phase):
    A = arm(128, 358); out = Image.new('RGBA', (1024, 1024))
    for k in (5, 4, 3, 2, 1, 0):   # oldest first, fading and blurring behind the paw that leads
        a = phase - k * 52; card = Image.new('RGBA', (1024, 1024)); card.paste(A, (448, 512 - 358 - 60), A); acc = None; n = 1 + 3 * k
        for j in range(n): r = card.rotate(a + j * 4, Image.BICUBIC); acc = r if acc is None else Image.blend(acc, r, 1 / (j + 1))
        acc = acc.filter(ImageFilter.GaussianBlur(k * 1.2)); acc.putalpha(acc.split()[3].point(lambda v, q=1 - k * .15: int(v * q))); out.alpha_composite(acc)
    return out.resize((512, 266), Image.LANCZOS).crop((0, 5, 512, 261))

def blast(n=256, S=3):
    N = n * S; im = Image.new('RGBA', (N, N)); d = ImageDraw.Draw(im); u = N / 100
    def star(r1, r2, c): d.polygon([((50 + (r1 if i % 2 == 0 else r2) * math.cos(math.pi * i / 10 - math.pi / 2)) * u, (50 + (r1 if i % 2 == 0 else r2) * math.sin(math.pi * i / 10 - math.pi / 2)) * u) for i in range(20)], fill=c)
    star(49, 36, INK); star(44, 33, (247, 178, 58, 255)); star(37, 29, (255, 226, 120, 255))
    def pad(x, y, a, b): d.ellipse([(x - a - 2.2) * u, (y - b - 2.2) * u, (x + a + 2.2) * u, (y + b + 2.2) * u], fill=INK); d.ellipse([(x - a) * u, (y - b) * u, (x + a) * u, (y + b) * u], fill=PINK)
    pad(50, 60, 13, 10.5)
    for x, y in ((31, 47), (43, 36), (57, 36), (69, 47)): pad(x, y, 5.6, 7)
    return im.resize((n, n), Image.LANCZOS)

A = arm(); A.save(OUT + '/paw.png'); F = [spin(p) for p in (180, 215, 150, 240)]
for i, f in enumerate(F): f.save(f'{OUT}/swing{i + 1}.png')
B = blast(); B.save(OUT + '/paw_blast.png')
S = Image.new('RGBA', (1420, 760), (74, 140, 156, 255)); S.alpha_composite(A, (30, 20)); S.alpha_composite(B, (560, 20)); [S.alpha_composite(f, (320 + (i % 2) * 540, 260 + i // 2 * 250)) for i, f in enumerate(F)]; os.makedirs(os.path.join(HERE, '..', 'previews'), exist_ok=True); S.convert('RGB').save(os.path.join(HERE, '..', 'previews', 'paw_parts.png'))