"""Contact sheet of textures. Usage: sheet.py <bundle> <name-regex> <out.png> [cell]"""
import sys, re, UnityPy
from PIL import Image, ImageDraw
b, rx, out = sys.argv[1:4]; cell = int(sys.argv[4]) if len(sys.argv) > 4 else 300
rx = re.compile(rx); ims = []
for o in UnityPy.load(b).objects:
    if o.type.name != 'Texture2D' or not rx.search(o.peek_name() or ''): continue
    t = o.read(); im = t.image.convert('RGBA'); ims.append((t.m_Name, im.size, im))
    print(o.path_id, t.m_Name, im.size, t.m_TextureFormat, 'readable', t.m_IsReadable, 'mips', t.m_MipCount)
ims.sort(key=lambda x: x[0]); cols = min(6, len(ims)); rows = -(-len(ims)//cols)
S = Image.new('RGB', (cols*cell, rows*(cell+16)), (90, 110, 130)); d = ImageDraw.Draw(S)
for i, (n, sz, im) in enumerate(ims):
    im.thumbnail((cell-4, cell-4)); x, y = i % cols*cell, i//cols*(cell+16)
    S.paste(im, (x+2, y+14), im); d.text((x+2, y+1), f'{n} {sz[0]}x{sz[1]}'[:48], fill='white')
S.save(out)
