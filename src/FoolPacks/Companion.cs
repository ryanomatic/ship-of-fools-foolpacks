using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine;

namespace FoolPacks;

public class CompanionDef { public string Id, Name, Ship, Sheet, Anims; public float Width = 6, Speed = 4, RunSpeed = 9, Damage = 10, LeapRange = 6, Rest = 4; }
public class Anims { public class Clip { public int First, Count; public int[] Hold = Array.Empty<int>(); } public Clip Idle, Walk, Pounce; public int FrameWidth, FrameHeight, Columns, Ground, LeapFrame, HitFrame; public float Fps = 20; }

/// A pet that lives on a pack's ship. It has no body the game can hit, so nothing can hurt it. Every player sees their own copy
/// stroll about; only the host's copy does damage, so co-op partners do not hit twice.
public class Companion : MonoBehaviour {
    public Companion(IntPtr p) : base(p) { }
    static readonly Dictionary<int, Companion> Out = new(); static readonly Dictionary<string, (Anims a, Texture2D t)> Art_ = new();
    Boat boat; CompanionDef d; Anims an; Mesh mesh; Vector3[] deck; Vector3 goal, from, to; Anims.Clip clip; int step, frame = -1; float left, rest, look; bool faceLeft, hit; Enemy prey;

    /// here: this is the ship in use. The game keeps the other ships loaded in the same spot, so a pet has to step out while its ship is put away.
    public static void Tick(Boat boat, Pack p, ShipDef s, bool here) {
        foreach (var d in p.Companions) {
            if (d.Ship != s.Id || boat == null || !boat.gameObject.activeInHierarchy) continue; int key = boat.GetInstanceID() ^ d.Id.GetHashCode(); if (Out.TryGetValue(key, out var c) && c != null) { if (c.gameObject.activeSelf != here) c.gameObject.SetActive(here); continue; } if (!here) continue;
            Renderer hull = null; foreach (var r in boat.GetComponentsInChildren<Renderer>(true)) if (r.name == "coque") hull = r; var tiles = boat.boatDeck.GetComponentsInChildren<Tile>(true); if (hull == null || tiles.Length == 0) continue;
            if (!Art_.TryGetValue(p.Name + d.Id, out var a)) Art_[p.Name + d.Id] = a = (Plugin.Read<Anims>(Path.Combine(p.Dir, d.Anims)), Art.Load(Path.Combine(p.Dir, d.Sheet)));
            var g = new GameObject("fp_companion_" + d.Id); g.layer = hull.gameObject.layer; g.transform.SetParent(boat.transform, false); c = g.AddComponent<Companion>(); Out[key] = c;
            c.boat = boat; c.d = d; c.an = a.a; c.deck = tiles.Select(t => boat.transform.InverseTransformPoint(t.transform.position)).ToArray();
            float w = d.Width, h = w * a.a.FrameHeight / a.a.FrameWidth * 1.41f, foot = h * (1 - a.a.Ground / (float)a.a.FrameHeight);
            var m = Art.Keep(new Mesh { name = g.name }); m.vertices = new[] { new Vector3(-w / 2, -foot, 0), new Vector3(w / 2, -foot, 0), new Vector3(-w / 2, h - foot, 0), new Vector3(w / 2, h - foot, 0) };
            m.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }; m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back }; m.triangles = new[] { 0, 2, 1, 1, 2, 3 }; m.RecalculateBounds(); c.mesh = m;
            g.AddComponent<MeshFilter>().sharedMesh = m; var mat = Art.Keep(new Material(hull.sharedMaterial)); mat.mainTexture = a.t; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var cam = Camera.main; if (cam != null) { var near = boat.transform.InverseTransformDirection(-cam.transform.forward) * 1.2f; m.vertices = m.vertices.Select(q => q + near).ToArray(); m.RecalculateBounds(); }
            c.At = c.deck[UnityEngine.Random.Range(0, c.deck.Length)]; c.Play(a.a.Idle); c.rest = 2; Plugin.L.LogInfo($"{d.Name} is aboard, {c.deck.Length} deck tiles, y {c.deck.Min(q => q.y):F1} to {c.deck.Max(q => q.y):F1}");
        }
    }

    Vector3 At { get => transform.localPosition; set => transform.localPosition = value; }
    float Floor(Vector3 p) { float best = 1e9f, y = p.y; foreach (var t in deck) { float q = (t.x - p.x) * (t.x - p.x) + (t.z - p.z) * (t.z - p.z); if (q < best) { best = q; y = t.y; } } return y; }
    static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));
    void Play(Anims.Clip c) { if (clip == c) return; clip = c; step = 0; left = Hold(0); }
    float Hold(int i) => (i < clip.Hold.Length ? clip.Hold[i] : 2) / an.Fps;
    Vector3 Spot(Enemy e) => boat.transform.InverseTransformPoint(e.transform.position);
    bool Aboard(Enemy e) {
        if (e == null || !e.gameObject.activeInHierarchy) return false; var p = Spot(e); float y = Floor(p); if (p.y < y - 1.5f || p.y > y + 5) return false; foreach (var t in deck) if (Flat(t, p) < 2.2f) return Alive(e); return false;
    }
    static bool Alive(Enemy e) { var h = e.GetComponentInChildren<HealthPoints>(); return h == null || !h.Dead; }

    void Update() {
        if (boat == null || an == null) return; float dt = Time.deltaTime; if (dt <= 0) return;
        if ((look -= dt) < 0) { look = .3f; if (clip != an.Pounce) { prey = null; float near = 1e9f; foreach (var e in UnityEngine.Object.FindObjectsOfType<Enemy>()) if (Aboard(e)) { float q = Flat(Spot(e), At); if (q < near) { near = q; prey = e; } } } }
        if (clip == an.Pounce) Leap(); else if (prey != null) Hunt(dt); else Wander(dt);
        if ((left -= dt) <= 0) { step++; if (step >= clip.Count) { if (clip == an.Pounce) { rest = .4f; prey = null; Play(an.Idle); } else step = 0; } left = Hold(step); }
        Show(clip.First + step);
    }
    void Wander(float dt) {
        if (rest > 0) { Play(an.Idle); if ((rest -= dt) <= 0) goal = deck[UnityEngine.Random.Range(0, deck.Length)]; return; }
        Play(an.Walk); if (Move(goal, d.Speed * dt)) rest = d.Rest * UnityEngine.Random.Range(.6f, 1.6f);
    }
    void Hunt(float dt) {
        var p = Spot(prey); Face(p.x - At.x); if (Flat(p, At) > d.LeapRange) { Play(an.Walk); Move(p, d.RunSpeed * dt); return; }
        Play(an.Pounce); from = At; float side = At.x < p.x ? -1 : 1; to = new Vector3(p.x + side * .8f, 0, p.z - .15f); to.y = Floor(to); hit = false;   // lands just in front, so he is seen on top of it
    }
    void Leap() {
        if (prey != null && !hit) { var p = Spot(prey); float side = from.x < p.x ? -1 : 1; to = new Vector3(p.x + side * .8f, 0, p.z - .15f); to.y = Floor(to); }
        float total = 0, gone = 0; for (int i = an.LeapFrame; i <= an.HitFrame; i++) { total += Hold(i); if (i < step) gone += Hold(i); else if (i == step) gone += Hold(i) - left; }
        if (step < an.LeapFrame) { if (prey != null) Face(Spot(prey).x - At.x); return; } float k = step > an.HitFrame ? 1 : Mathf.Clamp01(gone / total);
        At = Vector3.Lerp(from, to, k);
        if (hit || step < an.HitFrame) return; hit = true; if (prey == null || !boat.IsServer) return; var dm = prey.GetComponentInChildren<Damageable>(); if (dm == null) return;
        dm.TakeDamage(new Damage(d.Damage), true); Plugin.L.LogInfo($"{d.Name} pounced on {prey.name}");
    }
    bool Move(Vector3 to, float dist) {
        var p = At; float len = Flat(p, to); Face(to.x - p.x); if (len > 1e-3f) { float k = Mathf.Min(1, dist / len); p.x += (to.x - p.x) * k; p.z += (to.z - p.z) * k; } p.y = Mathf.MoveTowards(p.y, Floor(p), dist * 1.2f); At = p; return len <= dist + .05f;
    }
    void Face(float dx) { if (Mathf.Abs(dx) > .1f && faceLeft != dx < 0) { faceLeft = dx < 0; frame = -1; } }
    void Show(int f) {
        if (f == frame) return; frame = f; int rows = Art_Rows(); float u = 1f / an.Columns, v = 1f / rows, x0 = f % an.Columns * u, x1 = x0 + u, y1 = 1 - f / an.Columns * v, y0 = y1 - v; if (faceLeft) (x0, x1) = (x1, x0);
        mesh.uv = new[] { new Vector2(x0, y0), new Vector2(x1, y0), new Vector2(x0, y1), new Vector2(x1, y1) };
    }
    int Art_Rows() => (an.Pounce.First + an.Pounce.Count + an.Columns - 1) / an.Columns;
}