"""List every named asset in the game's bundles. Usage: inventory.py <ShipOfFools_Data> <out.tsv>"""
import sys, os, glob, time
from concurrent.futures import ProcessPoolExecutor, as_completed
KEEP = {'Texture2D', 'Sprite', 'TextAsset', 'GameObject', 'MonoBehaviour', 'Material', 'Mesh',
        'AnimationClip', 'AnimatorController', 'SpriteAtlas', 'SkinnedMeshRenderer'}

def scan(path):
    import UnityPy
    t = time.time(); rows = []
    env = UnityPy.load(path)
    for o in env.objects:
        if o.type.name not in KEEP: continue
        try: n = o.peek_name() or ''
        except Exception as e: n = '?' + type(e).__name__
        rows.append((os.path.basename(path)[:8], o.type.name, str(o.path_id), n, str(o.byte_size)))
    return path, rows, time.time() - t

if __name__ == '__main__':
    data, out = sys.argv[1:3]
    files = glob.glob(data + r'\StreamingAssets\aa\StandaloneWindows64\*.bundle') + [data + r'\data.unity3d']
    files.sort(key=os.path.getsize, reverse=True)
    n = 0
    with open(out, 'w', encoding='utf8') as f, ProcessPoolExecutor(4) as ex:
        for fut in as_completed([ex.submit(scan, p) for p in files]):
            try: p, rows, dt = fut.result()
            except Exception as e: print('FAILED', e); continue
            f.writelines('\t'.join(r).replace('\n', ' ') + '\n' for r in rows); n += len(rows)
            if dt > 5: print(os.path.basename(p)[:8], len(rows), f'{dt:.0f}s')
    print('files', len(files), 'rows', n)
