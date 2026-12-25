using System; using System.Collections.Generic; using System.IO; using Il2CppInterop.Runtime.InteropTypes.Arrays; using UnityEngine;

namespace FoolPacks;

/// Texture recipes: recolour the player's own copy of a game sheet, then lay the pack's original art on top.
public static class Art {
    public static T Keep<T>(T o) where T : UnityEngine.Object { o.hideFlags |= HideFlags.DontUnloadUnusedAsset; return o; }

    public static Texture2D Load(string file) {
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!ImageConversion.LoadImage(t, new Il2CppStructArray<byte>(File.ReadAllBytes(file)), false)) throw new Exception("not an image: " + file);
        t.wrapMode = TextureWrapMode.Clamp; t.name = Path.GetFileNameWithoutExtension(file); return Keep(t);
    }
    public static Sprite Sprite_(string file, Sprite like) {
        if (file == null) return like;   // no picture given: keep the built-in one
        var t = Load(file); float ppu = like == null ? 100 : like.pixelsPerUnit * t.height / like.rect.height;
        var pv = like == null ? new Vector2(.5f, .5f) : new Vector2(like.pivot.x / like.rect.width, like.pivot.y / like.rect.height);
        var s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pv, ppu); s.name = t.name; return Keep(s);
    }
    static byte[] Pixels(Texture2D t) { var c = t.GetPixels32(); var b = new byte[c.Length * 4]; for (int i = 0; i < c.Length; i++) { var p = c[i]; b[i * 4] = p.r; b[i * 4 + 1] = p.g; b[i * 4 + 2] = p.b; b[i * 4 + 3] = p.a; } return b; }

    public static Texture2D Apply(Texture src, Sheet r, string dir) {
        int s = r.Scale, W = src.width * s, H = src.height * s, n = W * H;
        var rt = RenderTexture.GetTemporary(W, H, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = RenderTexture.active;
        Graphics.Blit(src, rt); RenderTexture.active = rt;
        var o = new Texture2D(W, H, TextureFormat.RGBA32, false); o.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = old; RenderTexture.ReleaseTemporary(rt);
        var p = Pixels(o);
        // rects are given from the top-left; Unity rows run bottom-up
        void Each(int[] q, Action<int> f) { for (int y = Math.Max(0, q[1] * s); y < Math.Min(H, (q[1] + q[3]) * s); y++) for (int x = Math.Max(0, q[0] * s); x < Math.Min(W, (q[0] + q[2]) * s); x++) f((H - 1 - y) * W + x); }
        foreach (var e in r.Erase) Each(e, i => p[i * 4] = p[i * 4 + 1] = p[i * 4 + 2] = p[i * 4 + 3] = 0);   // the shader still draws clear pixels that keep a colour
        var inside = Inside(p, W, H, (int)Math.Round(r.Outline * s));
        foreach (var t in r.Tint) { var c = Hex(t.Color); Each(t.Rect, i => { int k = i * 4; float m = Math.Min(1.12f, Math.Max(p[k], Math.Max(p[k + 1], p[k + 2])) / t.Ref); for (int j = 0; j < 3; j++) p[k + j] = (byte)Math.Min(255, c[j] * m); }); }
        foreach (var t in r.Fill) { var c = Hex(t.Color); Each(t.Rect, i => { for (int j = 0; j < 3; j++) p[i * 4 + j] = (byte)(c[j] * inside[i]); }); }
        if (!string.IsNullOrEmpty(r.Overlay)) {
            var ot = Load(Path.Combine(dir, r.Overlay)); if (ot.width != W || ot.height != H) throw new Exception($"{r.Overlay} is {ot.width}x{ot.height}, expected {W}x{H}");
            var q = Pixels(ot); UnityEngine.Object.Destroy(ot);
            for (int i = 0; i < n; i++) { float a = q[i * 4 + 3] / 255f * inside[i]; if (a > 0) for (int j = 0; j < 3; j++) p[i * 4 + j] = (byte)(p[i * 4 + j] * (1 - a) + q[i * 4 + j] * a); }
            foreach (var e in r.Paste) Each(e, i => { for (int j = 0; j < 4; j++) p[i * 4 + j] = q[i * 4 + j]; });
        }
        if (Environment.GetEnvironmentVariable("FOOLPACKS_DEBUG") != null || File.Exists(Path.Combine(dir, "debug.txt"))) { o.LoadRawTextureData(new Il2CppStructArray<byte>(p)); o.Apply(false, false); File.WriteAllBytes(Path.Combine(dir, "debug_" + src.name + ".png"), ImageConversion.EncodeToPNG(o)); Plugin.L.LogInfo($"{src.name} {src.width}x{src.height} {r.Erase.Length} erased"); }
        o.LoadRawTextureData(new Il2CppStructArray<byte>(p)); o.Apply(false, true); o.wrapMode = TextureWrapMode.Clamp; o.name = "FoolPacks sheet"; return Keep(o);
    }
    static float[] Hex(string h) => new[] { (float)Convert.ToInt32(h.Substring(1, 2), 16), Convert.ToInt32(h.Substring(3, 2), 16), Convert.ToInt32(h.Substring(5, 2), 16) };
    /// Alpha shrunk by the outline width (separable minimum), slightly softened.
    static float[] Inside(byte[] p, int W, int H, int k) {
        if (k == 0) { var e = new float[W * H]; for (int i = 0; i < e.Length; i++) e[i] = p[i * 4 + 3] / 255f; return e; }
        var a = new byte[W * H]; var b = new byte[W * H]; var c = new byte[W * H];
        for (int i = 0; i < a.Length; i++) a[i] = p[i * 4 + 3];
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { byte m = 255; for (int d = -k; d <= k && m > 0; d++) { int q = x + d; if (q >= 0 && q < W) m = Math.Min(m, a[y * W + q]); } b[y * W + x] = m; }
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { byte m = 255; for (int d = -k; d <= k && m > 0; d++) { int q = y + d; if (q >= 0 && q < H) m = Math.Min(m, b[q * W + x]); } c[y * W + x] = m; }
        var o = new float[W * H];
        for (int y = 1; y < H - 1; y++) for (int x = 1; x < W - 1; x++) { int t = 0; for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) t += c[(y + dy) * W + x + dx]; o[y * W + x] = t / 2295f; }
        return o;
    }

    /// Flat upright picture in ship units, facing the viewer; larger z is further away.
    public static GameObject Board(Part a, Material like, int layer, Transform root, string dir) {
        var g = new GameObject("fp_" + Path.GetFileNameWithoutExtension(a.Image)); g.layer = layer; var v = new Vector3[4];
        for (int i = 0; i < 4; i++) v[i] = new Vector3((i % 2 - .5f) * a.W - a.PivotX, (i / 2 - .5f) * a.H - a.PivotY, 0);
        float l = a.Flip ? 1 : 0, q = a.Flip ? 0 : 1; var m = new Mesh { name = g.name }; m.vertices = v; m.uv = new[] { new Vector2(l, 0), new Vector2(q, 0), new Vector2(l, 1), new Vector2(q, 1) };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; m.triangles = new[] { 0, 2, 1, 1, 2, 3 }; m.RecalculateBounds(); Keep(m);
        g.AddComponent<MeshFilter>().sharedMesh = m; var mat = Keep(new Material(like)); mat.mainTexture = Load(Path.Combine(dir, a.Image)); g.AddComponent<MeshRenderer>().sharedMaterial = mat;
        g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(a.X + a.PivotX, a.Y + a.PivotY, a.Z); g.transform.localRotation = Quaternion.Euler(0, 0, a.Rot);
        return g;
    }

    /// Flat picture as its own small mesh, drawn with a copy of the character's material so lighting and hit flashes match.
    public static GameObject Quad(Part a, Renderer like, Transform root, string dir) {
        var g = new GameObject("fp_" + Path.GetFileNameWithoutExtension(a.Image) + (a.Flip ? "_r" : "")); g.layer = like.gameObject.layer;
        float r = a.Rot * Mathf.Deg2Rad, cs = Mathf.Cos(r), sn = Mathf.Sin(r); var v = new Vector3[4];
        for (int i = 0; i < 4; i++) { float x = (i % 2 - .5f) * a.W, y = (i / 2 - .5f) * a.H; v[i] = new Vector3(-(x * cs - y * sn + a.X - (a.X + a.PivotX)), x * sn + y * cs - a.PivotY, 0); }
        float l = a.Flip ? 1 : 0, q = a.Flip ? 0 : 1;
        var m = new Mesh { name = g.name }; m.vertices = v; m.uv = new[] { new Vector2(l, 0), new Vector2(q, 0), new Vector2(l, 1), new Vector2(q, 1) };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; m.triangles = new[] { 0, 1, 2, 2, 1, 3, 0, 2, 1, 2, 3, 1 }; m.RecalculateBounds(); Keep(m);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        var mr = g.AddComponent<MeshRenderer>(); var mat = Keep(new Material(like.sharedMaterial)); mat.mainTexture = Load(Path.Combine(dir, a.Image)); mr.sharedMaterial = mat;
        mr.sortingLayerID = like.sortingLayerID; mr.sortingOrder = like.sortingOrder; mr.shadowCastingMode = like.shadowCastingMode; mr.receiveShadows = like.receiveShadows;
        g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(-(a.X + a.PivotX), a.Y + a.PivotY, a.Z);
        return g;
    }
}
