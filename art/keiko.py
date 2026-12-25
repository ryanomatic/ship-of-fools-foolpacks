"""Draws Keiko's original art and writes the character recipe, then the menu portrait. pack.json is edited by hand.
Sheet coordinates are pixels of the 512x1024 base sheet. Head: x139-283, y439-564, centre 211,501."""
import json, math, os, sys
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.join(ROOT, 'tools'))
OUT = os.path.join(ROOT, 'packs', 'Keiko', 'character'); os.makedirs(OUT, exist_ok=True)
TAN, GREY, DARK, WHITE = '#b89d7c', '#94897b', '#3d3631', '#f6f0e6'
PINK, EYE, INK = '#e08d84', '#93b4bd', '#0d0a09'
Q = 4; S = 2*Q                      # supersampling; sheet px -> drawing px
soft = lambda im, r: im.filter(ImageFilter.GaussianBlur(r))

class Pad:
    def __init__(s, w, h): s.im = Image.new('RGBA', (w*Q, h*Q)); s.d = ImageDraw.Draw(s.im)
    def done(s): return s.im.resize((s.im.width//Q, s.im.height//Q), Image.LANCZOS)

def curve(pts, n=60):
    """smooth line through the points (Catmull-Rom)"""
    p = [pts[0]]+list(pts)+[pts[-1]]; out = []
    for i in range(1, len(p)-2):
        for j in range(n//(len(pts)-1)+1):
            t = j/(n//(len(pts)-1)+1); f = lambda k: .5*(2*p[i][k]+(p[i+1][k]-p[i-1][k])*t+(2*p[i-1][k]-5*p[i][k]+4*p[i+1][k]-p[i+2][k])*t*t+(3*p[i][k]-p[i-1][k]-3*p[i+1][k]+p[i+2][k])*t**3)
            out.append((f(0), f(1)))
    return out+[pts[-1]]
def taper(d, pts, w, col, k):
    P = curve(pts); n = len(P)-1
    for i, (x, y) in enumerate(P):
        r = w/2*math.sin(math.pi*(0.10+0.82*i/n)); d.ellipse([(x-r)*k, (y-r)*k, (x+r)*k, (y+r)*k], fill=col)
def stroke(d, pts, w, col, k):
    for x, y in curve(pts, 90): d.ellipse([(x-w/2)*k, (y-w/2)*k, (x+w/2)*k, (y+w/2)*k], fill=col)
def ell(d, cx, cy, rx, ry, col, k): d.ellipse([(cx-rx)*k, (cy-ry)*k, (cx+rx)*k, (cy+ry)*k], fill=col)

def body(d, k, front):
    d.rectangle([184*k, 708*k, 236*k, 790*k], fill=TAN)
    if front: ell(d, 210, 748, 14, 40, WHITE, k)
    else:
        for y in (728, 744, 760): taper(d, [(192, y), (210, y-5), (228, y)], 5, DARK, k)
    for x0, y0, x1, y1 in ((132, 664, 106, 742), (284, 664, 310, 742)):
        for i in range(6):
            t = 0.12+i*0.13; x, y = x0+(x1-x0)*t, y0+(y1-y0)*t; taper(d, [(x-9, y-2), (x+9, y+2)], 4.6, DARK, k)
    for cx in (104, 312): ell(d, cx, 757, 13, 14, WHITE, k)
    for cx in (163, 257):
        for i in range(5): y = 893+i*13; taper(d, [(cx-12, y), (cx, y+3), (cx+12, y)], 5.2, DARK, k)
        d.rectangle([(cx-16)*k, 956*k, (cx+16)*k, 1006*k], fill=WHITE)
    for cx, s in ((162, 1), (258, -1)):
        for i in range(3): y = 828+i*13; taper(d, [(cx-10, y+3*s), (cx+10, y-3*s)], 4.6, DARK, k)

FX, EY, EXS = 214, 492, (180, 248)         # face centre, eye height, eye positions
def head_front(im, k):
    b = Image.new('RGBA', im.size); d = ImageDraw.Draw(b)
    ell(d, FX, 452, 84, 36, GREY, k)                                     # grey striped crown
    for x in EXS: ell(d, x, EY, 27, 25, '#e6dac6', k)                    # pale rings round the eyes
    ell(d, FX, 536, 33, 21, WHITE, k); ell(d, FX, 562, 56, 13, WHITE, k) # muzzle and chin
    d.polygon([((FX-6)*k, 476*k), ((FX+6)*k, 476*k), ((FX+9)*k, 516*k), ((FX-9)*k, 516*k)], fill='#c1946a')
    im.alpha_composite(soft(b, 2.4*k)); d = ImageDraw.Draw(im)
    for s in (-1, 1):                                                    # tabby M, temples, cheeks
        taper(d, [(FX+s*5, 440), (FX+s*7, 452), (FX+s*4, 466)], 5, DARK, k); taper(d, [(FX+s*17, 440), (FX+s*20, 451), (FX+s*15, 463)], 5.4, DARK, k)
        taper(d, [(FX+s*33, 443), (FX+s*36, 452), (FX+s*33, 461)], 5, DARK, k)
        for i in range(3): taper(d, [(FX+s*(69-i*5), 505+i*13), (FX+s*(57-i*5), 511+i*12), (FX+s*(46-i*4), 514+i*11)], 5, DARK, k)
    for x in EXS: eye(im, x, k)
    d = ImageDraw.Draw(im)
    n = curve([(FX-9, 514), (FX, 512.5), (FX+9, 514), (FX+4, 520), (FX, 523), (FX-4, 520), (FX-9, 514)])
    d.polygon([(x*k, y*k) for x, y in n], fill=PINK); stroke(d, [(FX-9, 514), (FX, 512.5), (FX+9, 514), (FX+4, 520), (FX, 523), (FX-4, 520), (FX-9, 514)], 1.5, INK, k)
    stroke(d, [(FX, 523), (FX, 530)], 1.7, INK, k)
    for s in (-1, 1):
        stroke(d, [(FX, 530), (FX+s*7, 535), (FX+s*15, 531)], 1.9, INK, k)
        for dx, y in ((17, 539), (22, 535), (23, 542)): ell(d, FX+s*dx, y, 1.2, 1.2, DARK, k)

def eye(im, cx, k):
    rx, ry = 21, 19.5; d = ImageDraw.Draw(im); ell(d, cx, EY, rx+2.6, ry+2.6, INK, k)
    g = Image.new('RGBA', im.size); q = ImageDraw.Draw(g); ell(q, cx, EY, rx, ry, '#5d7f8b', k)
    h = Image.new('RGBA', im.size); q = ImageDraw.Draw(h); ell(q, cx, EY+3, rx*.76, ry*.78, EYE, k); ell(q, cx, EY+8, rx*.5, ry*.42, '#bcd3d6', k); g.alpha_composite(soft(h, 1.6*k))
    s = 1 if cx < FX else -1; q = ImageDraw.Draw(g); ell(q, cx+s*3, EY+3, 8.2, 11.5, INK, k); ell(q, cx+s*3-3, EY-3, 2.9, 3.4, '#ffffff', k)
    q.polygon([((cx-26)*k, (EY-24)*k), ((cx+26)*k, (EY-24)*k), ((cx+26)*k, (EY-7+s*2.2)*k), ((cx-26)*k, (EY-7-s*2.2)*k)], fill=GREY)   # sleepy lid
    q.line([((cx-26)*k, (EY-7-s*2.2)*k), ((cx+26)*k, (EY-7+s*2.2)*k)], fill=INK, width=int(2.6*k))
    m = Image.new('L', im.size); ell(ImageDraw.Draw(m), cx, EY, rx, ry, 255, k); im.paste(g, (0, 0), m)

def blink():
    """closed eyes, 160x64 sheet px, centred on the eyes; laid over the face for a moment"""
    p = Pad(320, 128); k = S; ox, oy = FX-80, EY-32
    for cx in EXS:
        x, y = cx-ox, EY-oy; ell(p.d, x, y, 23.6, 22.1, INK, k); ell(p.d, x, y, 21, 19.5, GREY, k); stroke(p.d, [(x-17, y+4), (x, y+10), (x+17, y+4)], 2.6, INK, k)
    return p.done()

def head_back(im, k):
    b = Image.new('RGBA', im.size); ell(ImageDraw.Draw(b), 211, 470, 74, 38, GREY, k); im.alpha_composite(soft(b, 3*k)); d = ImageDraw.Draw(im)
    for x in (182, 197, 211, 225, 240): taper(d, [(x, 441), (211+(x-211)*1.15, 472), (211+(x-211)*1.05, 505)], 6, DARK, k)
    for y in (524, 542): taper(d, [(172, y-5), (211, y+3), (250, y-5)], 6, DARK, k)

def sheet(front):
    p = Pad(1024, 2048); body(p.d, S, front); (head_front if front else head_back)(p.im, S); return p.done()

def ear(front):
    p = Pad(256, 288); k = Q
    o = curve([(18, 286), (28, 180), (62, 80), (106, 16), (126, 20), (170, 74), (212, 168), (240, 286)])
    shape = lambda pts, col: ImageDraw.Draw(p.im).polygon([(x*k, y*k) for x, y in pts], fill=col)
    sc = lambda f, dy: [(126+(x-126)*f, 286-(286-y)*f+dy) for x, y in o]
    shape(o, INK); shape(sc(.87, 4), GREY)
    if front: shape(sc(.62, 6), '#d9aa9c'); shape(sc(.40, 8), '#dccbb0')
    else:
        for y, w in ((112, 26), (158, 34), (204, 42)): taper(ImageDraw.Draw(p.im), [(122-w, y+9), (122, y), (122+w, y+9)], 11, DARK, k)
    return p.done()

def tail():
    p = Pad(512, 640); d = p.d; k = Q; P = []
    for i in range(201):
        t = i/200; P.append((60+330*math.sin(t*1.75)**1.15, 590-520*t+70*math.sin(t*math.pi), 27+9*math.sin(t*math.pi*.9)))
    for x, y, r in P: ell(d, x, y, r+9, r+9, INK, k)
    for i, (x, y, r) in enumerate(P): t = i/200; ell(d, x, y, r, r, DARK if ((t*9) % 1 < .42 and t > .08) or t > .86 else GREY, k)
    return p.done()

def whiskers():
    p = Pad(768, 256)
    for s in (-1, 1):
        for dy, l, b in ((-30, 235, -34), (0, 262, 8), (30, 232, 48)):
            pts = [(384+s*(88+l*t), 116+dy*.55+b*t*t+dy*.3*t) for t in [i/12 for i in range(13)]]
            stroke(p.d, pts, 8, '#2a2420', Q); stroke(p.d, pts, 4.4, '#ffffff', Q)
    return p.done()

RED, DEEP, LIGHT = '#c8262e', '#8f1720', '#e2545a'
def bowtie():
    """red bow tie on a slim collar, 384x208 px"""
    p = Pad(384, 208); d = p.d; k = Q; c = (192, 104)
    d.rounded_rectangle([70*k, 50*k, 314*k, 92*k], 18*k, fill=INK); d.rounded_rectangle([79*k, 59*k, 305*k, 83*k], 11*k, fill=DEEP)
    for s in (-1, 1):
        o = curve([(c[0]+s*10, 86), (c[0]+s*70, 44), (c[0]+s*142, 22), (c[0]+s*166, 40), (c[0]+s*158, 104), (c[0]+s*166, 168), (c[0]+s*142, 186), (c[0]+s*70, 162), (c[0]+s*10, 122)], 120)
        q = [(x*k, y*k) for x, y in o]; d.polygon(q, fill=RED); d.line(q+[q[0]], fill=INK, width=11*k, joint='curve')
        for x, y in o: ell(d, x, y, 5.5, 5.5, INK, k)
        taper(d, [(c[0]+s*34, 92), (c[0]+s*74, 76), (c[0]+s*112, 70)], 11, DEEP, k); taper(d, [(c[0]+s*34, 118), (c[0]+s*74, 134), (c[0]+s*112, 142)], 11, DEEP, k)
        taper(d, [(c[0]+s*84, 54), (c[0]+s*116, 43), (c[0]+s*142, 42)], 9, LIGHT, k)
    d.rounded_rectangle([160*k, 68*k, 224*k, 140*k], 22*k, fill=INK); d.rounded_rectangle([170*k, 78*k, 214*k, 130*k], 14*k, fill=RED)
    taper(d, [(180, 88), (190, 85), (202, 87)], 8, LIGHT, k)
    return p.done()
def collar():
    p = Pad(256, 64); p.d.rounded_rectangle([4*Q, 10*Q, 252*Q, 54*Q], 20*Q, fill=INK); p.d.rounded_rectangle([13*Q, 19*Q, 243*Q, 45*Q], 12*Q, fill=DEEP); return p.done()

X = lambda px: round((px-211)/54.4, 3); Y = lambda py: round(4.55-(py-432)/69, 3)   # sheet px -> model units on the head
# z: larger is nearer the viewer. Front sheet: head up to .05, scarf area .07. Back sheet: body 0, head .12.
HEAD, HIP, CHEST = 'C_neckA01Def_JNT', 'C_spineA01Def_JNT', 'C_spineA05Def_JNT'
def parts(f):
    e = 'ear_front.png' if f else 'ear_back.png'
    out = [dict(image=e, bone=HEAD, x=-.86, y=4.76, w=1.15, h=1.3, z=-.08 if f else .05, rot=12), dict(image=e, bone=HEAD, x=.92, y=4.76, w=1.15, h=1.3, z=-.08 if f else .05, rot=-12, flip=True)]
    if f: out += [dict(image='whiskers.png', bone=HEAD, x=X(FX), y=Y(533), w=3.5, h=1.17, z=.08), dict(image='blink.png', bone=HEAD, x=X(FX), y=Y(EY), w=160/54.4, h=64/69, z=.07, blink=True),
                  dict(image='bowtie.png', bone=CHEST, x=0, y=2.42, w=1.2, h=.65, z=.12)]
    else: out += [dict(image='collar.png', bone=CHEST, x=0, y=2.5, w=.72, h=.18, z=.08),   # the tail is on the back view only (R's request)
                  dict(image='tail.png', bone=HIP, x=.67, y=2.32, w=1.75, h=2.19, z=.25, pivotX=-.67, pivotY=-.92, wag=7, wagSpeed=2.2)]
    return out
tint = lambda x, y, w, h, c, r: dict(rect=[x, y, w, h], color=c, ref=r)
common = dict(scale=2, erase=[[84, 110, 240, 162], [0, 0, 110, 612], [322, 0, 190, 612], [196, 590, 30, 42], [148, 632, 102, 80]],
    fill=[dict(rect=r, color=c) for r, c in (([130, 428, 164, 148], TAN), ([184, 706, 54, 84], TAN), ([140, 796, 144, 80], TAN), ([140, 876, 136, 132], GREY))])
arms = [tint(268, 640, 62, 136, GREY, 219), tint(86, 640, 62, 136, GREY, 219)]
rec = dict(front=dict(common, overlay='front_overlay.png', tint=arms, parts=parts(True)),
           back=dict(common, erase=common['erase'][:-1]+[[134, 684, 52, 16], [180, 640, 90, 62]], overlay='back_overlay.png', tint=arms, parts=parts(False)))
json.dump(rec, open(os.path.join(OUT, 'recipe.json'), 'w'), indent=1)
A = dict(front_overlay=sheet(True), back_overlay=sheet(False), ear_front=ear(True), ear_back=ear(False), tail=tail(), whiskers=whiskers(), blink=blink(), bowtie=bowtie(), collar=collar())
for n, im in A.items(): im.save(os.path.join(OUT, n+'.png'))
def head():
    """Portrait for the menus, drawn from scratch: ears, head, face, whiskers and bow tie."""
    U = 900/6.4; at = lambda x, y: ((x+3.2)*U, (5.9-y)*U); im = Image.new('RGBA', (900, 900))
    def put(name, x, y, w, h, rot=0, flip=False):
        a = A[name].resize((int(w*U), int(h*U)), Image.LANCZOS); a = a.transpose(Image.FLIP_LEFT_RIGHT) if flip else a
        a = a.rotate(rot, expand=True, resample=Image.BICUBIC); px, py = at(x, y); im.alpha_composite(a, (int(px-a.width/2), int(py-a.height/2)))
    for q in parts(True)[:2]: put('ear_front', q['x'], q['y'], q['w'], q['h'], q['rot'], q.get('flip'))
    big = 4; bx = [c*big for c in (*at(-1.33, 4.42), *at(1.33, 2.6))]; r = 118*big
    ink = Image.new('L', (900*big, 900*big)); ImageDraw.Draw(ink).rounded_rectangle([bx[0]-8*big, bx[1]-8*big, bx[2]+8*big, bx[3]+8*big], r+8*big, fill=255)
    skin = Image.new('L', ink.size); ImageDraw.Draw(skin).rounded_rectangle(bx, r, fill=255); ink, skin = (m.resize((900, 900), Image.LANCZOS) for m in (ink, skin))
    im.paste(Image.new('RGBA', im.size, INK), (0, 0), ink); face = Image.new('RGBA', im.size, TAN)
    f = A['front_overlay'].crop((130*2, 430*2, 292*2, 575*2)).resize((int(162/54.4*U), int(145/69*U)), Image.LANCZOS); x, y = at(X(130), Y(430)); face.alpha_composite(f, (int(x), int(y))); im.paste(face, (0, 0), skin)
    put('whiskers', X(FX), Y(533), 3.5, 1.17); put('bowtie', 0, 2.42, 1.2, .65)
    h = im.crop((180, 60, 720, 60+int(540*158/138))); hh = Image.new('RGBA', h.size); cut = int((5.9-2.08)*U)-60; hh.paste(h.crop((0, 0, h.width, cut)), (0, 50)); return hh.resize((276, 316), Image.LANCZOS)
por = head(); por.save(os.path.join(OUT, 'portrait.png'))
sil = Image.new('RGBA', por.size, (0, 0, 0, 255)); sil.putalpha(por.getchannel('A')); sil.save(os.path.join(OUT, 'silhouette.png'))

# Optional check without starting the game. Needs files you export from your own copy of the game into ref/ (see AGENTS.md); never commit those.
REF = os.path.join(ROOT, 'ref'); need = [os.path.join(REF, n) for n in ('AxoFront.json', 'AxolotlFront_atlas_v01.png', 'AxoBack.json', 'AxolotlBack_atlas_v01.png')]
if all(map(os.path.exists, need)):
    import recipe, preview
    flip = lambda im: im.transpose(Image.FLIP_LEFT_RIGHT); bg = Image.new('RGBA', (1800, 900), '#7fb7bd')
    for i, side in enumerate(('front', 'back')):
        ex = [dict(p, img=flip(A[p['image'][:-4]]) if p.get('flip') else A[p['image'][:-4]]) for p in rec[side]['parts'] if not p.get('blink')]
        bg.alpha_composite(preview.render(need[i*2], recipe.apply(Image.open(need[i*2+1]), rec[side], A[side+'_overlay']), ex, size=900, box=(-3.2, 3.2, -.5, 5.9)), (900*i, 0))
    os.makedirs(os.path.join(ROOT, 'previews'), exist_ok=True); bg.convert('RGB').save(os.path.join(ROOT, 'previews', 'keiko_character.png'))