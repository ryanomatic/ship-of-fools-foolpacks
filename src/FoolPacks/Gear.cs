using System; using System.Collections.Generic; using System.IO; using System.Linq; using UnityEngine; using PrefabEntities; using Unity.Netcode;

namespace FoolPacks;

/// A trinket that changes one player stat, such as paddleProjectile (a blast with every swing), paddleDamageBonus or paddleSizeMultiplier.
public class TrinketDef { public string Id, Name, Description, Image, Stat; public float Add = 1, Multiply = 1; }

static class Gear {
    static readonly Dictionary<string, (Trinket made, string like, string id)> Made = new();

    /// Copies the trinket the base character starts with, and gives the copy its own name, picture and effect.
    public static Trinket Starting(Pack p, TrinketDef d, Trinket like) {
        var id = "foolpacks:trinket:" + p.Name + "/" + d.Id; if (Made.TryGetValue(id, out var m) && m.made != null) return m.made;
        var g = UnityEngine.Object.Instantiate(like.gameObject, Plugin.Holder.transform, false); g.name = d.Id; g.GetComponent<NetworkObject>().GlobalObjectIdHash = Plugin.Hash(id);
        var e = g.GetComponent<PrefabEntityID>(); var was = e == null ? null : e.id; if (e != null) e.id = id;
        var stat = g.GetComponentsInChildren<PlayerStatModifierTrinketAbility>(true); if (stat.Length == 0) throw new Exception(like.name + " has no stat to change");
        for (int i = 0; i < stat.Length; i++) { stat[i].playerStatName = d.Stat; stat[i].additiveBonus = i == 0 ? d.Add : 0; stat[i].multiplierBonus = i == 0 ? d.Multiply : 1; }
        var item = g.GetComponent<Item>(); var old = item.itemDescription; var t = Art.Keep(UnityEngine.Object.Instantiate(old)); t.name = d.Id;
        t.itemName = Texts.Make(old.itemName, id + "/name", d.Name); t.description = Texts.Make(old.description, id + "/description", d.Description); var file = d.Image == null ? null : Path.Combine(p.Dir, d.Image);
        t.sprite = Art.Sprite_(file, old.sprite); if (old.inventoryCargoSprite != null) t.inventoryCargoSprite = Art.Sprite_(file, old.inventoryCargoSprite); item.itemDescription = t;
        foreach (var r in g.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name == "Body") r.sprite = Art.Sprite_(file, r.sprite);
        var made = g.GetComponent<Trinket>(); Made[id] = (made, was, id); Plugin.L.LogInfo($"Made trinket {d.Name} from {like.name}"); return made;
    }

    /// So a saved run finds the trinket again, and co-op partners can receive it.
    public static void Ensure(Pool pool) {
        foreach (var m in Made.Values) { if (m.made == null) continue; Net.Register(m.made.gameObject); var items = pool?.prefabEntities; if (items == null || m.like == null || items.ContainsKey(m.id) || !items.ContainsKey(m.like)) continue;
            var e = Art.Keep(UnityEngine.Object.Instantiate(items[m.like])); e.name = m.made.name; e.prefab = m.made.GetComponent<PrefabEntityID>(); e.pool = pool; var i = e.TryCast<ItemEntity>(); if (i != null) i.excludeFromDraw = true; items.Add(m.id, e); }
    }

    /// Puts another picture in the character's hands: same swing, same bones, a flat strip with the pack's art on it (top of the picture = the end that hits).
    public static void Weapon(PlayerController pc, Pack p, WeaponDef d) {
        foreach (var r in pc.GetComponentsInChildren<Renderer>(true)) {
            if (r.name == "C_paddle_GEP") {
                var k = r.Cast<SkinnedMeshRenderer>(); var old = k.sharedMesh; var bones = k.bones; float[] at = { d.Y0, 1.5f, 2.95f, 4.16f, d.Y1 }; int[] on = { 2, 2, 3, 4, 4 }; int n = at.Length;
                var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var bw = new BoneWeight[n * 2]; var tri = new List<int>();
                for (int i = 0; i < n; i++) for (int s = 0; s < 2; s++) { int q = i * 2 + s; v[q] = new Vector3((s - .5f) * d.Width, at[i], 0); uv[q] = new Vector2(s, (at[i] - d.Y0) / (d.Y1 - d.Y0)); bw[q] = new BoneWeight { m_BoneIndex0 = on[i], m_Weight0 = 1 }; }
                for (int i = 0; i < n - 1; i++) { int a = i * 2; tri.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3, a, a + 1, a + 2, a + 1, a + 3, a + 2 }); }
                var m = Art.Keep(new Mesh { name = "fp_weapon" }); m.vertices = v; m.uv = uv; m.triangles = tri.ToArray(); m.boneWeights = bw; m.bindposes = old.bindposes; m.RecalculateBounds(); k.sharedMesh = m; Paint(r, Path.Combine(p.Dir, d.Image));
            }
            int f = "ABCD".IndexOf(r.name.StartsWith("C_smear") && r.name.Length > 7 ? r.name[7] : '-'); if (f >= 0 && f < d.Swing.Length) Paint(r, Path.Combine(p.Dir, d.Swing[f]));
        }
    }
    static void Paint(Renderer r, string file) { var m = Art.Keep(new Material(r.sharedMaterial)); m.mainTexture = Art.Load(file); r.sharedMaterial = m; }
}
/// Image: tall picture of the arm or tool. Swing: up to four blurred pictures for the fast spin. Width, Y0 and Y1 are in the model's units (the paddle runs from 0 to 5.5).
public class WeaponDef { public string Image; public string[] Swing = Array.Empty<string>(); public float Width = 2, Y0 = 0, Y1 = 5.6f; }