using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Reflection; using HarmonyLib; using Unity.Netcode; using UnityEngine;
using Il2CppInterop.Runtime.InteropTypes.Arrays; using PrefabEntities;

namespace FoolPacks;

/// New ammo. Each one is a copy of a built-in ammo box, its magazine, its shot and its item entry, all under ids of their own.
static class Ammo {
    class Made { public Pack P; public AmmoDef D; public ProjectileType Type; public GameObject Box, Mag; public ItemEntity Entity; public ProjectileProperties Shot; public string Key; }
    static readonly Dictionary<string, Made> All = new();

    public static Station BoxFor(Pack p, string id) => All.TryGetValue(p.Name + "/" + id, out var m) && m.Box != null ? m.Box.GetComponent<Station>() : null;

    /// Safe to call often: builds what is missing, and tells each new item pool and network manager about it.
    public static void Ensure(Pool pool) {
        if (pool == null || !Plugin.Packs.Any(p => p.Ammo.Count > 0)) return; var items = pool.prefabEntities; if (items == null || items.Count == 0) return;
        foreach (var p in Plugin.Packs) foreach (var d in p.Ammo) {
            var key = p.Name + "/" + d.Id;
            try {
                if (!All.TryGetValue(key, out var m)) All[key] = m = new Made { P = p, D = d, Key = "foolpacks:ammo:" + key, Type = (ProjectileType)(1000 + (int)(Plugin.Hash("foolpacks:ammo:" + key) % 1000000)) };
                if (m.Failed()) continue;
                if (m.Box == null || m.Mag == null || m.Entity == null) Build(m);
                if (!items.ContainsKey(m.Key)) { m.Entity.pool = pool; items.Add(m.Key, m.Entity); Plugin.L.LogInfo($"Added ammo {d.Name} as number {(int)m.Type}"); }
                Net.Register(m.Box); Net.Register(m.Mag);
            } catch (Exception e) { Bad.Add(key); Plugin.L.LogError($"Ammo {d.Id} failed: {e}"); }
        }
    }
    static readonly HashSet<string> Bad = new(); static bool Failed(this Made m) => Bad.Contains(m.P.Name + "/" + m.D.Id);

    static void Build(Made m) {
        ItemEntity src = null; foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<ItemEntity>())) if (o.name == m.D.BasedOn) src = o.Cast<ItemEntity>();
        if (src == null) throw new Exception("no built-in ammo called " + m.D.BasedOn);
        var from = src.prefab.GetComponent<MagGenerator>(); if (from == null) throw new Exception(m.D.BasedOn + " is not an ammo box");
        string Img(string f) => f == null ? null : Path.Combine(m.P.Dir, f);

        m.Mag = Copy(from.magazine.gameObject, m.D.Id + "Mag", m.Key + "/mag"); var mag = m.Mag.GetComponent<Magazine>(); mag.projectileType = m.Type;
        if (m.D.Capacity > 0) mag.capacity = m.D.Capacity; if (m.D.WindowColor != null && ColorUtility.TryParseHtmlString(m.D.WindowColor, out var c)) mag.ammoWindowColor = c;
        Reskin(m.Mag, "Body", m.D.Magazine == null ? null : Img(m.D.Magazine));

        m.Box = Copy(src.prefab.gameObject, m.D.Id + "MagGenerator", m.Key); var gen = m.Box.GetComponent<MagGenerator>(); gen.magazine = mag;
        Reskin(m.Box, "Body", m.D.Box == null ? null : Img(m.D.Box));
        var shown = gen.showingProjectileSpriteRenderer; if (shown != null) shown.sprite = Art.Sprite_(Img(m.D.Image), shown.sprite);

        var item = m.Box.GetComponent<Item>(); var was = item.itemDescription; var t = Art.Keep(UnityEngine.Object.Instantiate(was)); t.name = m.D.Id;
        t.itemName = Texts.Make(was.itemName, m.Key + "/name", m.D.Name); t.description = Texts.Make(was.description, m.Key + "/description", m.D.Description);
        t.sprite = Art.Sprite_(Img(m.D.Image), was.sprite); if (was.inventoryCargoSprite != null) t.inventoryCargoSprite = Art.Sprite_(Img(m.D.Icon ?? m.D.Image), was.inventoryCargoSprite); item.itemDescription = t;

        m.Entity = Art.Keep(UnityEngine.Object.Instantiate(src)); m.Entity.name = m.D.Id; m.Entity.prefab = m.Box.GetComponent<PrefabEntityID>(); m.Entity.excludeFromDraw = true;   // comes with its ship, never as loot
    }
    static GameObject Copy(GameObject from, string name, string id) {
        var g = UnityEngine.Object.Instantiate(from, Plugin.Holder.transform, false); g.name = name; g.GetComponent<NetworkObject>().GlobalObjectIdHash = Plugin.Hash(id);
        var e = g.GetComponent<PrefabEntityID>(); if (e != null) e.id = id; return g;
    }
    static void Reskin(GameObject g, string part, string file) { if (file == null) return; foreach (var r in g.GetComponentsInChildren<SpriteRenderer>(true)) if (r.name == part) r.sprite = Art.Sprite_(file, r.sprite); }

    static ProjectileProperties Shot(Made m, ProjectilePool pool) {
        if (m.Shot != null) return m.Shot; var n = m.D.BasedOnShot ?? m.D.BasedOn; n = char.ToLowerInvariant(n[0]) + n.Substring(1) + "ProjectileProperties";
        var from = typeof(ProjectilePool).GetProperty(n)?.GetValue(pool) as ProjectileProperties; if (from == null) throw new Exception("no built-in shot " + n);
        var s = Art.Keep(UnityEngine.Object.Instantiate(from)); s.name = m.D.Id; s.sprite = Art.Sprite_(m.D.Image == null ? null : Path.Combine(m.P.Dir, m.D.Image), from.sprite); s.randomAlternateSprite = new Il2CppReferenceArray<Sprite>(0);
        if (m.D.Damage != null) s.damage = Enum.Parse<DamageValue>(m.D.Damage, true);
        if (m.D.Explosion != null) { s.extendRange = true; s.extendedRangeExplosionType = Enum.Parse<ExplosionType>(m.D.Explosion, true); s.extendedRangeSize = Enum.Parse<ExplosionSize>(m.D.ExplosionSize, true); }
        if (m.D.Burst != null) try { s.destructionEffectNormal = s.destructionEffectBoat = Burst(m, from.destructionEffectNormal); } catch (Exception e) { Plugin.L.LogWarning("Burst picture skipped: " + e.Message); }
        return m.Shot = s;
    }


    /// The lasting part of the save (levels per ship, kinds of shot fired) stays free of pack numbers, so the game can still count and read it without the mod.
    [HarmonyPatch(typeof(PersistenceManager), nameof(PersistenceManager.SaveGame))]
    static class CleanSave {
        static void Prefix(GameData __0) {
            if (__0 == null) return;
            try {
                foreach (var m in All.Values) __0.ProjectileTypesShot?.Remove(m.Type);
                foreach (var k in Ships.ByType.Keys) { __0.HighestHardModeTierCompletedByBoatType?.Remove((BoatType)k); __0.HighestHardModeTierRewardReceivedByBoatType?.Remove((BoatType)k); }
            } catch (Exception e) { Plugin.L.LogError("Save clean-up: " + e); }
        }
    }
    /// The hit effect: a copy of the game's own that also plays the pack's flip-book.
    static ParticleSystem Burst(Made m, ParticleSystem like) {
        var g = UnityEngine.Object.Instantiate(like.gameObject, Plugin.Holder.transform, false); g.name = m.D.Id + "Burst";
        var t = Art.Load(Path.Combine(m.P.Dir, m.D.Burst)); int n = m.D.BurstGrid; float w = t.width / (float)n, h = t.height / (float)n; var frames = new Sprite[n * n];
        for (int i = 0; i < frames.Length; i++) frames[i] = Art.Keep(Sprite.Create(t, new Rect(i % n * w, t.height - (i / n + 1) * h, w, h), new Vector2(.5f, .5f), h / m.D.BurstSize));
        FlipBook.Books[g.name] = (frames, m.D.BurstFps); g.AddComponent<FlipBook>(); return g.GetComponent<ParticleSystem>();
    }
    /// The game looks shots up in a fixed table, so ours are answered here, the same way it does its own.
    [HarmonyPatch(typeof(ProjectilePool), nameof(ProjectilePool.InitializeProjectile))]
    static class Fire {
        static bool Prefix(ProjectilePool __instance, ProjectileType __0, ProjectileConfigurator __1, bool __2, bool __3) {
            if ((int)__0 < 1000) return true;
            foreach (var m in All.Values) if (m.Type == __0) {
                __1.Initialize(Shot(m, __instance), __3);
                if (__2) __instance.InitializeProjectileServerRpc(__0, new NetworkBehaviourReference(__1), default);
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Pool), nameof(Pool.GetByPrefabEntityID), typeof(string))]
    static class Lookup { static void Prefix(Pool __instance) => Ensure(__instance); }

    /// Gives a pack's ship its own ammo box. The ship arrives with the box it was copied with, so that one is traded in once it is in place.
    /// Returns false while the ship is still being set up; call again later.
    public static bool Fit(GameObject ship, Pack p, ShipDef d) {
        if (d.StartingAmmo == null) return true; var box = BoxFor(p, d.StartingAmmo); if (box == null) return false; bool done = true;
        foreach (var s in ship.GetComponentsInChildren<SpawnAndAttachStation>(true)) {
            var want = s.stationPrefab; if (want == null || want.Pointer == box.Pointer || want.GetComponent<MagGenerator>() == null) continue;
            if (!s.IsSpawned) { done = false; continue; }
            var name = want.name; if (!s.IsServer) { s.stationPrefab = box; continue; }
            if (!s.hasSpawnedStation) { s.stationPrefab = box; continue; }   // not out yet, or a saved run has put its own cargo there
            var old = s.SpawnedStation; if (old == null || !old.IsAttached) { done = false; continue; }
            var spot = s.pedestal; s.stationPrefab = box; old.DetachAndDestroy(true); s.hasSpawnedStation = false; s.TrySpawnAndAttach();
            Plugin.L.LogInfo($"{d.Name}: {name} traded for {d.StartingAmmo}, now on the spot: {(spot.AttachedStation == null ? "nothing" : spot.AttachedStation.name)}");
        }
        return done;
    }
}
/// Lets co-op partners receive objects made from a pack's prefabs, the way the game registers its own.
static class Net {
    public static void Register(GameObject prefab) {
        var nm = NetworkManager.Singleton; if (nm == null || nm.PrefabHandler == null || prefab == null) return; var no = prefab.GetComponent<NetworkObject>();
        if (nm.PrefabHandler.m_PrefabAssetToPrefabHandler.ContainsKey(no.GlobalObjectIdHash)) return;
        var f = nm.GetComponent<NetworkPrefabsHandler>()?.prefabFactory; if (f == null) return;
        nm.PrefabHandler.AddHandler(no.GlobalObjectIdHash, new NetworkPrefabsHandler.InjectableNetworkPrefabInstanceHandler(no, f).Cast<INetworkPrefabInstanceHandler>());
        Plugin.L.LogInfo("Registered " + prefab.name + " for co-op");
    }
}
/// On an effect: starts its flip-book wherever the effect appears. The book itself turns its pages and then goes away.
public class FlipBook : MonoBehaviour {
    public FlipBook(IntPtr p) : base(p) { }
    internal static readonly Dictionary<string, (Sprite[] frames, float fps)> Books = new(); SpriteRenderer r; Sprite[] frames; float fps, start;
    void OnEnable() {
        if (name.StartsWith("page:") || !Books.TryGetValue(name.Replace("(Clone)", ""), out var b)) return;
        var g = new GameObject("page:" + name); g.layer = gameObject.layer; g.transform.position = transform.position; var cam = Camera.main; if (cam != null) g.transform.rotation = cam.transform.rotation;
        var f = g.AddComponent<FlipBook>(); f.frames = b.frames; f.fps = b.fps; f.start = Time.time; f.r = g.AddComponent<SpriteRenderer>(); f.r.sortingOrder = 100; f.r.sprite = b.frames[0];
    }
    void Update() { if (frames == null) return; int i = (int)((Time.time - start) * fps); if (i >= frames.Length) { frames = null; Destroy(gameObject); } else r.sprite = frames[i]; }
}