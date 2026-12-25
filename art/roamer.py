"""Draws the ship's cat: Keiko on four paws, side on, facing right. Poses are keyframes that get blended.
Writes a frame sheet + animation list for the mod, and an animated preview. Canvas 320x240 per frame, ground at y=206."""
import json, math, os
from PIL import Image, ImageDraw, ImageFilter
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))); OUT = ROOT+r'\packs\Keiko\companion'; os.makedirs(OUT, exist_ok=True); os.makedirs(ROOT+r'\previews', exist_ok=True)
TAN, GREY, DARK, WHITE, PINK, EYE, INK, RED, DEEP = '#b89d7c', '#94897b', '#3d3631', '#f6f0e6', '#e08d84', '#93b4bd', '#0d0a09', '#c8262e', '#8f1720'
W, H, K, G = 320, 240, 3, 206
FAR = {TAN: '#9c8468', GREY: '#7d7368', WHITE: '#d5cec2', DARK: '#332d29'}      # legs on the far side are a little darker

def bez(p, n=36):
    out = []
    for i in range(n+1):
        t = i/n; q = [tuple(a) for a in p]
        while len(q) > 1: q = [(a[0]+(b[0]-a[0])*t, a[1]+(b[1]-a[1])*t) for a, b in zip(q, q[1:])]
        out.append(q[0])
    return out
def tube(d, pts, r0, r1, col, grow=0, a=0, b=1):
    n = len(pts)-1
    for i, (x, y) in enumerate(pts):
        t = i/n
        if a <= t <= b: r = r0+(r1-r0)*t+grow; d.ellipse([(x-r)*K, (y-r)*K, (x+r)*K, (y+r)*K], fill=col)
def band(d, pts, r0, r1, col, t, w):
    """a ring round a tube: a short thick bar across it"""
    n = len(pts)-1; i = min(n-1, max(1, int(t*n))); (x, y), a, b = pts[i], pts[max(0, i-3)], pts[min(n, i+3)]; L = math.dist(a, b) or 1; ux, uy = (b[0]-a[0])/L, (b[1]-a[1])/L; r = r0+(r1-r0)*t
    d.polygon([((x+ux*p*w/2-uy*q*r)*K, (y+uy*p*w/2+ux*q*r)*K) for p, q in ((-1, -1), (1, -1), (1, 1), (-1, 1))], fill=col)
def dense(pts, step=1.0):
    out = [pts[0]]
    for a, b in zip(pts, pts[1:]):
        m = max(1, int(math.dist(a, b)/step)); out += [(a[0]+(b[0]-a[0])*i/m, a[1]+(b[1]-a[1])*i/m) for i in range(1, m+1)]
    return out
def knee(a, b, l1, l2, bend):
    dx, dy = b[0]-a[0], b[1]-a[1]; D = min(math.hypot(dx, dy), l1+l2-.01) or .01; u = (dx/D, dy/D); x = (l1*l1-l2*l2+D*D)/(2*D); h = math.sqrt(max(0, l1*l1-x*x))
    return (a[0]+u[0]*x-u[1]*h*bend, a[1]+u[1]*x+u[0]*h*bend)

def leg(d, top, foot, back, far):
    c = (lambda x: FAR[x]) if far else (lambda x: x); k = knee(top, foot, 27, 27, -1 if back else 1)
    pts = dense(bez([top, k, (k[0]*.5+foot[0]*.5, k[1]*.5+foot[1]*.5), foot], 24)); r0 = 13 if back else 10
    tube(d, pts, r0, 6.5, INK, 2.6); d.ellipse([(foot[0]-8.6)*K, (foot[1]-8.6)*K, (foot[0]+13.6)*K, (foot[1]+7.6)*K], fill=INK)
    tube(d, pts, r0, 6.5, c(GREY))
    for t in (.40, .54, .68): band(d, pts, r0, 6.5, c(DARK), t, 3.4)
    tube(d, pts, r0, 6.5, c(WHITE), 0, .86, 1); d.ellipse([(foot[0]-6)*K, (foot[1]-6)*K, (foot[0]+11)*K, (foot[1]+5)*K], fill=c(WHITE))

def head(im, cx, cy, rot, eye, mouth):
    L = Image.new('RGBA', (170*K, 170*K)); d = ImageDraw.Draw(L); o = 85
    e = lambda x, y, rx, ry, c, dd=None: (dd or d).ellipse([(o+x-rx)*K, (o+y-ry)*K, (o+x+rx)*K, (o+y+ry)*K], fill=c)
    p = lambda pts, c, dd=None: (dd or d).polygon([((o+x)*K, (o+y)*K) for x, y in pts], fill=c)
    ln = lambda pts, w, c, dd=None: [(dd or d).ellipse([(o+x-w/2)*K, (o+y-w/2)*K, (o+x+w/2)*K, (o+y+w/2)*K], fill=c) for x, y in dense(bez(pts, 20), .4)]
    for s, dx in ((-1, 0), (1, 3)):
        a = [(s*35+dx, -14), (s*33+dx, -58), (s*5+dx, -30)]; q = [((x-(s*24+dx))*1.16+(s*24+dx), (y+32)*1.14-32) for x, y in a]
        p(q, INK); p(a, GREY); p([((x-(s*25+dx))*.58+(s*25+dx), (y+30)*.6-30) for x, y in a], '#d9aa9c')
    e(0, 0, 42.6, 34.6, INK); m = Image.new('L', L.size); ImageDraw.Draw(m).ellipse([(o-40)*K, (o-32)*K, (o+40)*K, (o+32)*K], fill=255)
    f = Image.new('RGBA', L.size, TAN); q = ImageDraw.Draw(f); e(4, -24, 48, 21, GREY, q); fx = 8
    for x in (-19, 19): e(fx+x, -3, 15, 13.5, '#e6dac6', q)
    e(fx, 18, 19, 12, WHITE, q); e(fx-2, 31, 30, 7, WHITE, q); p([(fx-3, -14), (fx+3, -14), (fx+5, 8), (fx-5, 8)], '#c1946a', q); f = f.filter(ImageFilter.GaussianBlur(1.3*K)); q = ImageDraw.Draw(f)
    for x, y, b in ((-13, -30, -9), (-5, -32, -4), (4, -32, 4), (12, -30, 9)): ln([(fx-3+x, y), (fx-3+x*1.12, y+7), (fx-3+x*.85, y+14)], 3.2, DARK, q)
    for s in (-1, 1):
        for i in range(3): ln([(fx+s*(46-i*3)-(8 if s < 0 else -4), 5+i*7), (fx+s*(34-i*2), 9+i*6)], 3, DARK, q)
    for x in (-19, 19):
        e(fx+x, -3, 13.2, 12.2, INK, q); g = Image.new('L', L.size); e(fx+x, -3, 11.6, 10.6, 255, ImageDraw.Draw(g)); y = Image.new('RGBA', L.size, '#6b8f9b'); z = ImageDraw.Draw(y); e(fx+x, 0, 9, 8.6, EYE, z)
        r = 4.6+eye*2.2; e(fx+x+2.5, -1.5, r, 6.4+eye*1.4, INK, z); e(fx+x+.6, -5, 1.9, 2.1, '#ffffff', z)
        if eye < .95: t = -14.5+(1-eye)*8.2; z.rectangle([(o+fx+x-14)*K, (o-18)*K, (o+fx+x+14)*K, (o+t+1.6)*K], fill=INK); z.rectangle([(o+fx+x-14)*K, (o-18)*K, (o+fx+x+14)*K, (o+t)*K], fill=GREY)
        f.paste(y, (0, 0), g)
    p([(fx-5, 9), (fx+5, 9), (fx, 14.5)], PINK, q)
    if mouth > .05: e(fx, 21+mouth*3, 6+mouth*2, 2+mouth*6, INK, q); e(fx, 24+mouth*5, 4, 1+mouth*2.6, PINK, q); [p([(fx+s*5-1.6, 19), (fx+s*5+1.6, 19), (fx+s*5, 24)], '#ffffff', q) for s in (-1, 1)]
    else: [ln([(fx, 17), (fx+s*4, 21.5), (fx+s*9, 18)], 1.5, INK, q) for s in (-1, 1)]; ln([(fx, 14), (fx, 17.5)], 1.3, INK, q)
    L.paste(f, (0, 0), m); d = ImageDraw.Draw(L)
    for s in (-1, 1):
        for dy, b in ((15, -5), (18, 2), (21, 8)):
            pts = [(fx+s*15, dy), (fx+s*36, dy+b*.4), (fx+s*54, dy+b*1.4)]; ln(pts, 2.4, '#2a2420'); ln(pts, 1.2, '#ffffff')
    L = L.rotate(rot, resample=Image.BICUBIC, center=(o*K, o*K)); im.alpha_composite(L, (int((cx-o)*K), int((cy-o)*K)))

def bow(im, x, y, rot):
    L = Image.new('RGBA', (90*K, 90*K)); d = ImageDraw.Draw(L); c = 45; q = lambda pts, col: d.polygon([((c+a)*K, (c+b)*K) for a, b in pts], fill=col)
    for g, col in ((2.6, INK), (0, RED)):
        for s in (-1, 1): q([(s*1, -4-g), (s*(17+g), -11-g), (s*(20+g), 0), (s*(17+g), 11+g), (s*1, 4+g)], col)
    for s in (-1, 1): d.line([((c+s*6)*K, c*K), ((c+s*14)*K, (c-3)*K)], fill=DEEP, width=int(2*K))
    d.rounded_rectangle([(c-6.6)*K, (c-7.6)*K, (c+6.6)*K, (c+7.6)*K], 4*K, fill=INK); d.rounded_rectangle([(c-4.2)*K, (c-5.2)*K, (c+4.2)*K, (c+5.2)*K], 3*K, fill=RED)
    im.alpha_composite(L.rotate(rot, resample=Image.BICUBIC), (int((x-c)*K), int((y-c)*K)))

def draw(P):
    im = Image.new('RGBA', (W*K, H*K)); d = ImageDraw.Draw(im); hip, sh = P['hip'], P['sh']; mid = ((hip[0]+sh[0])/2, (hip[1]+sh[1])/2-P['arch'])
    leg(d, (sh[0]-2, sh[1]+8), P['ff'], False, True); leg(d, (hip[0]+4, hip[1]+4), P['bf'], True, True)
    t = [(hip[0]-12, hip[1]-8)]+[(hip[0]-12+a, hip[1]-8+b) for a, b in P['tail']]; T = dense(bez(t, 40)); tube(d, T, 8, 6.5, INK, 2.6); tube(d, T, 8, 6.5, GREY)
    for i in range(6): band(d, T, 8, 6.5, DARK, .15+i*.125, 5)
    tube(d, T, 8, 6.5, DARK, 0, .88, 1)
    B = dense(bez([hip, (mid[0], mid[1]*2-(hip[1]+sh[1])/2), sh], 40)); tube(d, B, 25, 22, INK, 2.6)
    m = Image.new('L', im.size); tube(ImageDraw.Draw(m), B, 25, 22, 255); f = Image.new('RGBA', im.size, TAN); q = ImageDraw.Draw(f)
    tube(q, [(x, y-14) for x, y in B], 17, 16, GREY); tube(q, [(x+4, y+21) for x, y in B], 9, 12, WHITE); f = f.filter(ImageFilter.GaussianBlur(2.6*K)); q = ImageDraw.Draw(f); n = len(B)
    for i in range(7):
        x, y = B[int(n*(.06+i*.13))]; tube(q, dense(bez([(x+3, y-27), (x-4, y-12), (x-1, y+3)], 16)), 3.4, 1, DARK)
    im.paste(f, (0, 0), m); d = ImageDraw.Draw(im)
    leg(d, (hip[0]-3, hip[1]+5), P['bn'], True, False); leg(d, (sh[0]+2, sh[1]+9), P['fn'], False, False)
    hx, hy = sh[0]+P['head'][0], sh[1]+P['head'][1]; bow(im, sh[0]+P['head'][0]*.62, hy+35, P['rot']*.6-6); head(im, hx, hy, P['rot'], P['eye'], P['mouth'])
    return im.resize((W, H), Image.LANCZOS)

STAND = dict(hip=(112, 152), sh=(176, 150), arch=2, bf=(116, G-3), bn=(100, G), ff=(182, G-3), fn=(168, G), tail=[(-34, -4), (-44, -46), (-20, -66)], head=(30, -34), rot=0, eye=.35, mouth=0)
SIT = dict(STAND, hip=(122, 172), sh=(166, 142), arch=6, bf=(140, G-3), bn=(130, G), ff=(180, G-3), fn=(170, G), tail=[(-40, 34), (-62, 26), (-70, 4)], head=(24, -38))
CROUCH = dict(hip=(104, 160), sh=(172, 174), arch=-3, bf=(104, G-3), bn=(90, G), ff=(204, G-3), fn=(192, G), tail=[(-36, -6), (-56, -30), (-30, -48)], head=(36, -16), rot=-3, eye=1, mouth=0)
LEAP = dict(hip=(108, 142), sh=(178, 116), arch=5, bf=(66, 186), bn=(52, 176), ff=(236, 112), fn=(230, 128), tail=[(-34, 18), (-66, 14), (-88, -8)], head=(32, -26), rot=14, eye=1, mouth=1)
STRIKE = dict(hip=(108, 122), sh=(180, 140), arch=9, bf=(74, 150), bn=(64, 138), ff=(238, 178), fn=(228, 188), tail=[(-30, -22), (-52, -48), (-84, -44)], head=(34, -20), rot=-14, eye=1, mouth=1)
LAND = dict(hip=(112, 148), sh=(182, 168), arch=6, bf=(104, G-6), bn=(92, G-4), ff=(224, G-3), fn=(212, G), tail=[(-20, -30), (-42, -56), (-14, -82)], head=(32, -20), rot=-8, eye=.9, mouth=.4)

def mix(a, b, t):
    if isinstance(a, dict): return {k: mix(a[k], b[k], t) for k in a}
    if isinstance(a, (tuple, list)): return [mix(x, y, t) for x, y in zip(a, b)]
    return a+(b-a)*t
ease = lambda t: t*t*(3-2*t)
def shift(p, dy): return {k: ((v[0], v[1]+dy) if k in ('hip', 'sh', 'bf', 'bn', 'ff', 'fn') else v) for k, v in p.items()}
def walk(n=8):
    out = []
    for i in range(n):
        a = 2*math.pi*i/n; p = dict(STAND); b = 2.2*math.cos(2*a)
        for k, ph, x in (('bn', 0, 104), ('fn', math.pi*.5, 172), ('bf', math.pi, 112), ('ff', math.pi*1.5, 182)):
            p[k] = (x+17*math.cos(a+ph), (G if k[1] == 'n' else G-3)-max(0, -math.sin(a+ph))*11)
        p['hip'] = (112, 152+b); p['sh'] = (176, 150-b); p['tail'] = [(-34, -4), (-46+5*math.sin(a), -44), (-22+13*math.sin(a), -68)]; p['rot'] = 2*math.sin(2*a); out.append(p)
    return out
def idle(n=8):
    out = []
    for i in range(n):
        a = 2*math.pi*i/n; p = dict(SIT); s = 1.2*math.sin(a); p['sh'] = (166, 142+s); p['tail'] = [(-40, 34), (-62, 26), (-70+4*math.cos(a), 4+9*math.sin(a))]; p['eye'] = 0 if i == 6 else .35; out.append(p)
    return out
def wiggle(i):   # the bottom shake before the jump
    p = dict(CROUCH); s = 4*(-1)**i; p['hip'] = (104+s, 158); p['tail'] = [(-36, -6), (-56-s*2, -30), (-30-s*4, -48)]; return p
def pounce():
    f = [mix(STAND, CROUCH, .5), CROUCH, wiggle(0), wiggle(1), wiggle(0), wiggle(1), mix(CROUCH, LEAP, .45), LEAP, mix(LEAP, STRIKE, .4), STRIKE, mix(STRIKE, LAND, .6), LAND, mix(LAND, STAND, .5), STAND]
    return f, [2, 2, 2, 2, 2, 2, 1, 3, 2, 3, 1, 3, 2, 2]

if __name__ == '__main__':
    pf, hold = pounce(); anims = dict(idle=(idle(), [3]*8), walk=(walk(), [2]*8), pounce=(pf, hold)); frames, info = [], {}
    for n, (ps, h) in anims.items(): info[n] = dict(first=len(frames), hold=h, count=len(ps)); frames += [draw(p) for p in ps]
    cols = 6; rows = -(-len(frames)//cols); s = Image.new('RGBA', (cols*W, rows*H))
    for i, f in enumerate(frames): s.paste(f, (i % cols*W, i//cols*H))
    s.save(OUT+r'\sheet.png'); info.update(frameWidth=W, frameHeight=H, columns=cols, ground=G, fps=20, leapFrame=6, hitFrame=9); json.dump(info, open(OUT+r'\anims.json', 'w'), indent=1)
    bg = Image.new('RGBA', s.size, '#7fb7bd'); bg.alpha_composite(s); bg.convert('RGB').save(ROOT+r'\previews\roamer_sheet.png')
    # preview: walk in, spot a target, wiggle, pounce, sit
    VW, VH = 760, 300; out = []; a = info
    def put(i, x, y, crab): out.append((i, x, y, crab))
    for i in range(44): put(a['walk']['first']+(i//2) % 8, -200+i*5.2, 0, 0)
    jump, x0 = 0, 29
    for j, h in enumerate(hold):
        for q in range(h):
            if 6 <= j <= 10: jump += 1
            t = min(1, jump/10); put(a['pounce']['first']+j, x0+230*t, -78*4*t*(1-t), 0 if j < 9 else 1+(j-9)*1.0+q*.3)
    for i in range(48): put(a['idle']['first']+(i//3) % 8, x0+230, 0, 9)
    def crab(d, x, y, c, hit):
        if hit >= 9: return
        dx = hit*34; dy = -hit*42+hit*hit*2.6; r = '#d9643a'; X, Y = x+dx, y+dy
        for s in (-1, 1):
            for k in range(3): d.line([X+s*14, Y+4, X+s*(26+k*3), Y+16-k*7+math.sin(c+k)*2], fill=INK, width=4)
            d.ellipse([X+s*31-9, Y-24-9, X+s*31+9, Y-24+9], fill=INK); d.ellipse([X+s*31-6, Y-30, X+s*31+6, Y-18], fill=r)
        d.ellipse([X-25, Y-15, X+25, Y+17], fill=INK); d.ellipse([X-22, Y-12, X+22, Y+14], fill=r)
        for s in (-1, 1): d.ellipse([X+s*8-6, Y-20, X+s*8+6, Y-8], fill=INK); d.ellipse([X+s*8-4, Y-18, X+s*8+4, Y-10], fill='white'); d.ellipse([X+s*8-2, Y-15, X+s*8+2, Y-11], fill=INK)
    gif = []
    for c, (i, x, y, hit) in enumerate(out):
        b = Image.new('RGBA', (VW, VH), '#7fb7bd'); d = ImageDraw.Draw(b); d.rectangle([0, 236, VW, VH], fill='#8a5f3c')
        for k in range(-1, 12): d.line([k*90+30, 236, k*90-10, VH], fill='#6b472b', width=3)
        d.line([0, 236, VW, 236], fill=INK, width=4); sh = max(.4, 1+y/200); d.ellipse([x+150-70*sh, 246, x+150+70*sh, 262], fill='#6b472b'); crab(d, 500, 238, c*.6, hit)
        b.alpha_composite(frames[i], (int(x) if x >= 0 else 0, int(48+y) if y > -48 else 0), (0 if x >= 0 else int(-x), 0 if y > -48 else int(-48-y)))
        if 1 <= hit <= 2.6:
            for k in range(8): t = k*math.pi/4; d.line([490+math.cos(t)*30, 215+math.sin(t)*30, 490+math.cos(t)*52, 215+math.sin(t)*52], fill='#fff6d8', width=6)
        gif.append(b.convert('RGB'))
    gif[0].save(ROOT+r'\previews\keiko_pounce.gif', save_all=True, append_images=gif[1:], duration=50, loop=0, optimize=True); print(len(frames), 'frames', len(gif), 'gif frames')
    st = Image.new('RGB', (VW*2, VH*3)); [st.paste(gif[i], (k % 2*VW, k//2*VH)) for k, i in enumerate((30, 50, 58, 64, 67, 72))]; st.save(ROOT+r'\previews\pounce_strip.png')
