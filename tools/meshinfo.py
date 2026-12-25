"""Print the parts (connected pieces) of a skinned character mesh: UV box, position box, main bone.
Usage: meshinfo.py <bundle> <renderer-name> ..."""
import sys, UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
env = UnityPy.load(sys.argv[1]); want = set(sys.argv[2:])
for o in env.objects:
    if o.type.name != 'SkinnedMeshRenderer': continue
    r = o.read()
    try: go = r.m_GameObject.read()
    except Exception: continue
    if go.m_Name not in want: continue
    want.discard(go.m_Name); m = r.m_Mesh.read(); h = MeshHandler(m); h.process()
    def nm(b):
        try: return b.read().m_GameObject.read().m_Name
        except Exception as e: return type(e).__name__
    bones = [nm(b) for b in r.m_Bones]
    V, U, B, W = h.m_Vertices, h.m_UV0, h.m_BoneIndices, h.m_BoneWeights
    print('##', go.m_Name, 'mesh', m.m_Name, 'verts', len(V), 'bones', len(bones), 'readable', m.m_IsReadable)
    par = list(range(len(V)))
    def f(x):
        while par[x] != x: par[x] = par[par[x]]; x = par[x]
        return x
    for sub in h.get_triangles():
        for a, b, c in sub: par[f(a)] = f(b); par[f(b)] = f(c)
    g = {}
    for i in range(len(V)): g.setdefault(f(i), []).append(i)
    for ids in sorted(g.values(), key=lambda s: -max(V[i][1] for i in s)):
        us = [U[i] for i in ids]; ps = [V[i] for i in ids]; bw = {}
        for i in ids:
            for b, w in zip(B[i], W[i]) if W else ((B[i][0], 1),): bw[b] = bw.get(b, 0) + w
        top = sorted(bw.items(), key=lambda x: -x[1])[:2]
        bx = lambda q, k: (min(p[k] for p in q), max(p[k] for p in q))
        (u0, u1), (v0, v1), (x0, x1), (y0, y1), (z0, z1) = bx(us, 0), bx(us, 1), bx(ps, 0), bx(ps, 1), bx(ps, 2)
        print(f'{len(ids):4d}v px x{u0*512:.0f}-{u1*512:.0f} y{(1-v1)*1024:.0f}-{(1-v0)*1024:.0f} | pos x{x0:.2f}..{x1:.2f} y{y0:.2f}..{y1:.2f} z{z0:.2f}..{z1:.2f} | ' + ','.join(bones[b] if b < len(bones) else str(b) for b, _ in top))
