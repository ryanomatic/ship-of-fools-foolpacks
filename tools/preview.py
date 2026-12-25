"""Offline render of a skinned character mesh in its rest pose, with extra quads (ears, tail, whiskers)."""
import json, numpy as np
from PIL import Image

def render(mesh_json, tex, extras, size=900, hide=(), box=(-3.2, 3.2, -0.5, 6.0), ss=2):
    m = json.load(open(mesh_json)); V = np.array(m['v']); UV = np.array(m['uv']); S = size*ss
    x0, x1, y0, y1 = box; k = S/max(x1-x0, y1-y0); C = np.zeros((S, S, 4))
    P = np.stack([(-V[:, 0]-x0)*k, (y1-V[:, 1])*k], 1)
    T = np.asarray(tex.convert('RGBA')).astype(float); th, tw = T.shape[:2]
    items = []
    for t in m['t']:
        if any(m['bones'][m['b'][i]] in hide for i in t): continue
        items.append((max(V[i][2] for i in t), 't', t))
    for e in extras: items.append((e['z'], 'q', e))
    def over(ys, xs, col):
        a = col[..., 3:]/255; dst = C[ys, xs]; C[ys, xs] = np.concatenate([col[..., :3]*a+dst[..., :3]*(1-a), a*255+dst[..., 3:]*(1-a)], -1)
    for z, kind, it in sorted(items, key=lambda q: q[0]):
        if kind == 'q':
            im = it['img']; w, h = it['w']*k, it['h']*k; im = im.resize((max(1, int(w)), max(1, int(h))), Image.LANCZOS)
            if it.get('rot'): im = im.rotate(it['rot'], expand=True, resample=Image.BICUBIC)
            px, py = int((it['x']-x0)*k-im.width/2), int((y1-it['y'])*k-im.height/2)
            L = Image.new('RGBA', (S, S)); L.paste(im, (px, py)); a = np.asarray(L).astype(float); ys, xs = np.nonzero(a[..., 3]); over(ys, xs, a[ys, xs]); continue
        p, uv = P[it], UV[it]
        lo = np.floor(p.min(0)).astype(int); hi = np.ceil(p.max(0)).astype(int)+1
        lo = np.clip(lo, 0, S-1); hi = np.clip(hi, 1, S)
        gx, gy = np.meshgrid(np.arange(lo[0], hi[0]), np.arange(lo[1], hi[1]))
        d = (p[1, 1]-p[2, 1])*(p[0, 0]-p[2, 0])+(p[2, 0]-p[1, 0])*(p[0, 1]-p[2, 1])
        if abs(d) < 1e-9 or gx.size == 0: continue
        fx, fy = gx+.5, gy+.5
        a = ((p[1, 1]-p[2, 1])*(fx-p[2, 0])+(p[2, 0]-p[1, 0])*(fy-p[2, 1]))/d
        b = ((p[2, 1]-p[0, 1])*(fx-p[2, 0])+(p[0, 0]-p[2, 0])*(fy-p[2, 1]))/d; c = 1-a-b
        ok = (a >= 0) & (b >= 0) & (c >= 0)
        if not ok.any(): continue
        u = a[ok]*uv[0, 0]+b[ok]*uv[1, 0]+c[ok]*uv[2, 0]; v = a[ok]*uv[0, 1]+b[ok]*uv[1, 1]+c[ok]*uv[2, 1]
        over(gy[ok], gx[ok], T[np.clip(((1-v)*th).astype(int), 0, th-1), np.clip((u*tw).astype(int), 0, tw-1)])
    A = C[..., 3:]/255; C[..., :3] = np.where(A > 0, C[..., :3]/np.maximum(A, 1e-6), 0)
    return Image.fromarray(np.uint8(np.clip(C, 0, 255)), 'RGBA').resize((size, size), Image.LANCZOS)
