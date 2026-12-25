"""Reference implementation of the pack texture recipe (the C# plugin mirrors this).
All rects are in base-sheet pixels. Output is the base sheet at `scale`x.
  erase : [[x,y,w,h],...]
  tint  : [{rect, color, ref}]  keep shading and outlines, change the colour
  fill  : [{rect, color}]       flat colour inside the shape, black outline kept
  paste : [[x,y,w,h],...]       take overlay pixels as they are, including transparency
  overlay PNG (sheet*scale)     original art, clipped to the inside of the shapes
"""
import numpy as np
from PIL import Image, ImageFilter
OUTLINE = 2.2

def hexc(s): return np.array([int(s[i:i+2], 16) for i in (1, 3, 5)], float)

def apply(base, rec, overlay):
    s = rec.get('scale', 2); W, H = base.size
    a = np.asarray(base.convert('RGBA').resize((W*s, H*s), Image.BICUBIC)).astype(float)
    rgb, al = a[..., :3].copy(), a[..., 3].copy()
    sl = lambda r: (slice(r[1]*s, (r[1]+r[3])*s), slice(r[0]*s, (r[0]+r[2])*s))
    for r in rec.get('erase', []): al[sl(r)] = 0; rgb[sl(r)] = 0   # the game shader still draws clear pixels that keep a colour
    k = int(round(OUTLINE*s))*2+1
    er = np.asarray(Image.fromarray(np.uint8(np.clip(al, 0, 255))).filter(ImageFilter.MinFilter(k)).filter(ImageFilter.BoxBlur(1))).astype(float)/255
    for t in rec.get('tint', []):
        q = sl(t['rect']); m = np.clip(rgb[q].max(-1)/t['ref'], 0, 1.12)[..., None]; rgb[q] = np.clip(hexc(t['color'])*m, 0, 255)
    for t in rec.get('fill', []):
        q = sl(t['rect']); rgb[q] = hexc(t['color'])*er[q][..., None]
    if overlay is not None:
        o = np.asarray(overlay.convert('RGBA')).astype(float); k = (o[..., 3]/255*er)[..., None]
        rgb = rgb*(1-k)+o[..., :3]*k
        for r in rec.get('paste', []): q = sl(r); rgb[q] = o[q][..., :3]; al[q] = o[q][..., 3]
    return Image.fromarray(np.uint8(np.clip(np.dstack([rgb, al]), 0, 255)), 'RGBA')
