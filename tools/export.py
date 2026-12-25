"""Local reference export (never shipped): textures as PNG, skinned meshes as JSON for offline previews.
Usage: export.py <bundle> <outdir> tex:Name mesh:RendererName ..."""
import sys, json, UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
env = UnityPy.load(sys.argv[1]); out = sys.argv[2]; want = sys.argv[3:]
tex = {w[4:] for w in want if w.startswith('tex:')}; mesh = {w[5:] for w in want if w.startswith('mesh:')}
for o in env.objects:
    if o.type.name == 'Texture2D' and o.peek_name() in tex:
        t = o.read(); t.image.save(f'{out}/{t.m_Name}.png'); print(t.m_Name, t.image.size)
    elif o.type.name == 'SkinnedMeshRenderer' and mesh:
        r = o.read()
        try: n = r.m_GameObject.read().m_Name
        except Exception: continue
        if n not in mesh: continue
        mesh.discard(n); h = MeshHandler(r.m_Mesh.read()); h.process()
        def nm(b):
            try: return b.read().m_GameObject.read().m_Name
            except Exception: return '?'
        json.dump(dict(v=[list(map(float, v[:3])) for v in h.m_Vertices], uv=[list(map(float, u[:2])) for u in h.m_UV0],
                       t=[list(map(int, t)) for s in h.get_triangles() for t in s],
                       b=[int(b[0]) for b in h.m_BoneIndices], bones=[nm(b) for b in r.m_Bones]), open(f'{out}/{n}.json', 'w'))
        print('mesh', n)
