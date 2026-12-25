// Developer-only plugin, never put it in a release: runs commands from BepInEx\devbridge\cmd.txt and writes results to out.txt there.
// Anything on this computer that can write that file can control the game, so remove DevBridge.dll when you finish testing.
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using System.Text;
using BepInEx; using BepInEx.Unity.IL2CPP; using Il2CppInterop.Runtime; using Il2CppInterop.Runtime.InteropTypes; using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.Attributes; using UnityEngine; using UnityEngine.SceneManagement;

[BepInPlugin("dev.bridge", "DevBridge", "1.0.0")]
public class DevPlugin : BasePlugin {
    public override void Load() { Directory.CreateDirectory(Path.Combine(Paths.BepInExRootPath, "devbridge")); AddComponent<DevBridgeBehaviour>(); }
}

public class DevBridgeBehaviour : MonoBehaviour {
    public DevBridgeBehaviour(IntPtr p) : base(p) { }
    static readonly string Dir = Path.Combine(Paths.BepInExRootPath, "devbridge") + Path.DirectorySeparatorChar;
    float next; static readonly StringBuilder o = new();
    const BindingFlags BF = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;

    void Update() {
        Application.runInBackground = true;
        if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.2f;
        var f = Dir + "cmd.txt"; if (!File.Exists(f)) return;
        string[] lines; try { lines = File.ReadAllLines(f); File.Delete(f); } catch { return; }
        o.Clear();
        foreach (var l in lines) { if (l.Trim() == "") continue; o.AppendLine("> " + l); try { Run(l.Trim().Split(' ')); } catch (Exception e) { o.AppendLine("ERR " + (e.InnerException ?? e)); } }
        File.WriteAllText(Dir + "out.tmp", o.ToString()); File.Move(Dir + "out.tmp", Dir + "out.txt", true);
    }

    static Type FindType(string n) => AppDomain.CurrentDomain.GetAssemblies().Where(a => !a.IsDynamic)
        .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
        .Where(t => t.Name == n || t.FullName == n).OrderBy(t => t.Assembly.GetName().Name == "Core" ? 0 : 1).First();

    static List<object> All(string type) {
        var t = FindType(type); var r = new List<object>();
        foreach (var u in Resources.FindObjectsOfTypeAll(Il2CppType.From(t))) r.Add(Activator.CreateInstance(t, u.Pointer));
        return r;
    }
    static string Nm(object x) { if (x is UnityEngine.Object u) return u == null ? "null" : u.name + (x is Component c && c.gameObject.scene.name != null ? " [scene]" : "") + "#" + u.GetInstanceID(); return x?.ToString() ?? "null"; }
    static string V(object v) {
        if (v == null) return "null";
        if (v is UnityEngine.Object) return v.GetType().Name + ":" + Nm(v);
        var t = v.GetType(); var cnt = t.GetProperty("Count") ?? t.GetProperty("Length");
        if (cnt != null && t.IsGenericType) { var s = t.Name + "(" + cnt.GetValue(v) + ")"; var get = t.GetMethod("get_Item", new[] { typeof(int) }); if (get != null) { int n = Convert.ToInt32(cnt.GetValue(v)); s += " {" + string.Join("; ", Enumerable.Range(0, Math.Min(n, 40)).Select(i => { try { return V(get.Invoke(v, new object[] { i })); } catch { return "?"; } })) + "}"; } return s; }
        return v.ToString();
    }
    static object Path_(object x, string path) {   // a.b[2].c
        foreach (var part in path.Split('.')) {
            var n = part; int ix = -1; int b = part.IndexOf('['); if (b >= 0) { ix = int.Parse(part[(b + 1)..^1]); n = part[..b]; }
            x = x.GetType().GetProperty(n, BF).GetValue(x); if (ix >= 0) x = x.GetType().GetMethod("get_Item", new[] { typeof(int) }).Invoke(x, new object[] { ix });
        }
        return x;
    }
    static void Dump(object x) {
        o.AppendLine("## " + x.GetType().Name + " " + Nm(x));
        foreach (var p in x.GetType().GetProperties(BF | BindingFlags.DeclaredOnly).Concat(x.GetType().BaseType.Namespace == null ? x.GetType().BaseType.GetProperties(BF | BindingFlags.DeclaredOnly) : Array.Empty<PropertyInfo>())) {
            if (p.Name.Contains("BackingField") || p.GetIndexParameters().Length > 0) continue;
            string s; try { s = V(p.GetValue(x)); } catch (Exception e) { s = "!" + (e.InnerException ?? e).GetType().Name; } o.AppendLine("  " + p.Name + " = " + s);
        }
    }
    static void Tree(Transform t, int d, int max) {
        o.AppendLine(new string(' ', d * 2) + t.name + (t.gameObject.activeSelf ? "" : " (off)") + " p" + t.localPosition.ToString("F2") + " s" + t.localScale.ToString("F2") + " : " + string.Join(",", t.GetComponents<Component>().Select(c => c == null ? "?" : c.GetIl2CppType().Name).Where(n => n != "Transform")));
        if (d < max) for (int i = 0; i < t.childCount; i++) Tree(t.GetChild(i), d + 1, max);
    }
    static object Arg(string s, Type t) => t.IsEnum ? Enum.Parse(t, s) : t == typeof(bool) ? bool.Parse(s) : Convert.ChangeType(s, t, System.Globalization.CultureInfo.InvariantCulture);
    static object Pick(string sel) { var a = sel.Split('#'); var l = All(a[0]); if (a.Length == 1) return l.OrderBy(x => x is Component c && c.gameObject.scene.name != null ? 0 : 1).First(); return int.TryParse(a[1], out var i) && i >= 0 && i < l.Count ? l[i] : l.First(x => Nm(x).StartsWith(a[1])); }

    [HideFromIl2Cpp] void Run(string[] a) {
        switch (a[0]) {
            case "shot": ScreenCapture.CaptureScreenshot(Dir + a[1]); break;
            case "scenes": for (int i = 0; i < SceneManager.sceneCount; i++) o.AppendLine(SceneManager.GetSceneAt(i).name); o.AppendLine("build count " + SceneManager.sceneCountInBuildSettings); break;
            case "load": SceneManager.LoadScene(a[1]); break;
            case "list": foreach (var x in All(a[1])) o.AppendLine(Nm(x)); break;
            case "dump": Dump(a.Length > 2 ? Path_(Pick(a[1]), a[2]) : Pick(a[1])); break;
            case "get": foreach (var p in a.Skip(2)) o.AppendLine(p + " = " + V(Path_(Pick(a[1]), p))); break;
            case "tree": { var x = Pick(a[1]); if (a.Length > 3) x = Path_(x, a[3]); Tree(x is GameObject g ? g.transform : ((Component)x).transform, 0, int.Parse(a[2])); break; }
            case "call": { var x = Pick(a[1]); var m = x.GetType().GetMethods(BF).First(q => q.Name == a[2] && q.GetParameters().Length == a.Length - 3); o.AppendLine("= " + V(m.Invoke(x, m.GetParameters().Select((p, i) => Arg(a[3 + i], p.ParameterType)).ToArray()))); break; }
            case "set": { var x = Pick(a[1]); var p = x.GetType().GetProperty(a[2], BF); p.SetValue(x, Arg(a[3], p.PropertyType)); break; }
            case "mat": { var r = ((Component)Path_(Pick(a[1]), a[2])).GetComponent<Renderer>(); var m = r.sharedMaterial; var s = m.shader; o.AppendLine(s.name + " queue " + m.renderQueue + " kw " + string.Join(",", m.shaderKeywords));
                for (int i = 0; i < s.GetPropertyCount(); i++) { var n = s.GetPropertyName(i); var t = s.GetPropertyType(i); o.AppendLine("  " + n + " " + t + " = " + (t == UnityEngine.Rendering.ShaderPropertyType.Texture ? Nm(m.GetTexture(n)) : t == UnityEngine.Rendering.ShaderPropertyType.Color || t == UnityEngine.Rendering.ShaderPropertyType.Vector ? m.GetVector(n).ToString() : m.GetFloat(n).ToString())); }
                var k = r.TryCast<SkinnedMeshRenderer>(); if (k != null) { var h = k.sharedMesh; o.AppendLine("mesh readable " + h.isReadable + " verts " + h.vertexCount + " colors " + h.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color) + " uv2 " + h.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord1));
                    o.AppendLine("renderer " + k.transform.localToWorldMatrix.ToString()); for (int i = 0; i < k.bones.Length; i++) if (k.bones[i].name.Contains("neckA01") || k.bones[i].name.Contains("spineA01")) o.AppendLine(k.bones[i].name + " l2w*bind\n" + (k.bones[i].localToWorldMatrix * h.bindposes[i]).ToString()); }
                break; }
            case "tex": { var t = (Texture)Path_(Pick(a[1]), a[2]); var rt = RenderTexture.GetTemporary(t.width, t.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(t, rt); var old = RenderTexture.active; RenderTexture.active = rt; var n = new Texture2D(t.width, t.height, TextureFormat.RGBA32, false); n.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); n.Apply(); RenderTexture.active = old; System.IO.File.WriteAllBytes(Dir + a[3], ImageConversion.EncodeToPNG(n)); o.AppendLine(t.name + " " + t.width + "x" + t.height); break; }
            case "mesh": { var tr = ((Component)Pick(a[1])).GetComponentsInChildren<Renderer>(true).First(q => q.name == a[2]); var k = tr.TryCast<SkinnedMeshRenderer>(); var h = k != null ? k.sharedMesh : tr.GetComponent<MeshFilter>().sharedMesh; o.AppendLine("readable " + h.isReadable + " verts " + h.vertexCount + " bounds c" + h.bounds.center.ToString("F3") + " s" + h.bounds.size.ToString("F3") + " enabled " + tr.enabled + " active " + tr.gameObject.activeSelf);
                if (k != null) for (int i = 0; i < k.bones.Length; i++) o.AppendLine("bone " + i + " " + k.bones[i].name + " origin in mesh " + h.bindposes[i].inverse.MultiplyPoint(Vector3.zero).ToString("F3"));
                if (h.isReadable) for (int i = 0; i < h.vertexCount && i < 60; i++) o.AppendLine(i + " v" + h.vertices[i].ToString("F2") + " uv" + h.uv[i].ToString("F3") + (k != null ? " b" + h.boneWeights[i].boneIndex0 + ":" + h.boneWeights[i].weight0.ToString("F2") : "")); break; }
            case "fire": { var pp = Resources.FindObjectsOfTypeAll(Il2CppType.Of<ProjectilePool>()).Select(q => q.Cast<ProjectilePool>()).First(q => q.gameObject.scene.name != null); var bm = UnityEngine.Object.FindObjectOfType<BoatManager>(); var at = bm.Boat.centerPoint.position; var to = new Vector3(float.Parse(a[2]), float.Parse(a[3]), float.Parse(a[4]));
                var pr = pp.PickProjectile((ProjectileType)int.Parse(a[1])); pp.InitializeProjectile((ProjectileType)int.Parse(a[1]), pr, true, false); pp.Emit(pr, at + new Vector3(0, 3, 0), to, true, true, false); o.AppendLine("fired " + pr.name); break; }
            case "speed": Time.timeScale = float.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture); break;
            case "fireat": { var bm = UnityEngine.Object.FindObjectOfType<BoatManager>(); var from = bm.Boat.centerPoint.position + new Vector3(0, 3, 0); Enemy best = null; float near = 1e9f;
                foreach (var e in UnityEngine.Object.FindObjectsOfType<Enemy>()) { var v = e.transform.position - from; float q = v.magnitude; if (Mathf.Abs(v.z) > 5 && q < near && q < 40) { near = q; best = e; } } if (best == null) { o.AppendLine("no enemy near"); break; }
                var pp = Resources.FindObjectsOfTypeAll(Il2CppType.Of<ProjectilePool>()).Select(q => q.Cast<ProjectilePool>()).First(q => q.gameObject.scene.name != null); var ty = (ProjectileType)int.Parse(a[1]); var pr = pp.PickProjectile(ty); pp.InitializeProjectile(ty, pr, true, false); var dir = (best.transform.position + Vector3.up - from).normalized;
                pp.Emit(pr, from + dir * 6, dir * float.Parse(a[2]), true, true, false); o.AppendLine("fired at " + best.name + " " + near); break; }
            case "spline": { var bt = UnityEngine.Object.FindObjectOfType<BoatManager>().Boat.transform; foreach (var k in bt.GetComponentsInChildren<UnityEngine.U2D.SpriteShapeController>(true)) { o.AppendLine(k.name + " active " + k.gameObject.activeInHierarchy); var s = k.spline; for (int i = 0; i < s.GetPointCount(); i++) o.AppendLine("  " + i + " " + bt.InverseTransformPoint(k.transform.TransformPoint(s.GetPosition(i))).ToString("F1") + " local " + s.GetPosition(i).ToString("F1")); } break; }
            case "helm": { var bm = UnityEngine.Object.FindObjectOfType<BoatManager>(); bm.Boat.boatHelm.Activate(bm.players[0]); break; }
            case "choose": { var mm = UnityEngine.Object.FindObjectOfType<MapManager>(); mm.ChangeSelection(mm.CurrentChoices[int.Parse(a[1])]); mm.ConfirmSelection(null); break; }
            case "swing": { var bm = UnityEngine.Object.FindObjectOfType<BoatManager>(); bm.players[0].GetComponent<PaddleAttackAction>().Attack(true); break; }
            case "board": { var bm = UnityEngine.Object.FindObjectOfType<BoatManager>(); var at = bm.Boat.centerPoint.position; foreach (var q in UnityEngine.Object.FindObjectsOfType<PlayerController>()) { if (!q.name.EndsWith("(Clone)")) continue; var p = bm.PlayerSpawnPointOnBoat[0].transform.position; var rb = q.GetComponent<Rigidbody>(); rb.position = p; q.transform.position = p; o.AppendLine(q.name + " -> " + p); } o.AppendLine("centre " + at); break; }
            case "parts": { var x = Path_(Pick(a[1]), a[2]); var root = x is GameObject g2 ? g2.transform : ((Component)x).transform; foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { var m = r.sharedMaterial; var tx = m != null && m.HasProperty("_MainTex") ? m.mainTexture : null; var path = ""; for (var t = r.transform; t != null && t != root; t = t.parent) path = "/" + t.name + path;
                o.AppendLine((r.enabled && r.gameObject.activeInHierarchy ? "+ " : "- ") + path + " | " + r.GetIl2CppType().Name + " | " + (m == null ? "" : m.name + " | " + m.shader.name) + " | " + (tx == null ? "" : tx.name + " " + tx.width + "x" + tx.height) + " | c" + r.bounds.center.ToString("F1") + " s" + r.bounds.size.ToString("F1")); } break; }
            default: o.AppendLine("unknown command"); break;
        }
    }
}
