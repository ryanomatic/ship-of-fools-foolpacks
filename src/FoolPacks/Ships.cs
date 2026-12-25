using System; using System.Collections.Generic; using System.IO; using System.Linq; using HarmonyLib; using UnityEngine; using UnityEngine.AddressableAssets;
using Il2CppInterop.Runtime; using Il2CppInterop.Runtime.InteropTypes.Arrays;

namespace FoolPacks;

/// New ships. The game loads each ship by reference and keeps it under a ship number, so a pack's ship is a second copy of a
/// built-in one under a number of its own, dressed once it exists. Nothing built in is changed or replaced.
static class Ships {
    public static readonly Dictionary<int, (Pack pack, ShipDef def)> ByType = new();
    static readonly HashSet<int> Dressed = new(), Stocked = new();

    /// The number comes from the pack and ship id, so co-op partners with the same pack agree on it.
    public static BoatType TypeOf(Pack p, ShipDef d) => (BoatType)(1000 + (int)(Plugin.Hash("foolpacks:ship:" + p.Name + "/" + d.Id) % 1000000));
    static IEnumerable<(Pack p, ShipDef d)> All() => Plugin.Packs.SelectMany(p => p.Ships.Select(d => (p, d)));

    [HarmonyPatch(typeof(BoatManager), nameof(BoatManager.Awake))]
    static class AddReferences {
        static void Prefix(BoatManager __instance) {
            var list = __instance.boatReferences;
            foreach (var (p, d) in All()) try {
                var type = TypeOf(p, d); BoatTypeAssetReference from = null; bool there = false;
                for (int i = 0; i < list.Count; i++) { var r = list[i]; if (r.boatType.ToString() == d.BasedOn) from = r; there |= r.boatType == type; }
                if (there) continue; if (from == null) throw new Exception("no built-in ship called " + d.BasedOn);
                Append(list, type, new AssetReference(from.reference.AssetGUID));   // its own reference object: one reference can only be loaded once
                ByType[(int)type] = (p, d); Plugin.L.LogInfo($"Added ship {d.Name} as number {(int)type}");
            } catch (Exception e) { Plugin.L.LogError($"Ship {d.Id} failed: {e}"); }
        }
    }

    /// list.Add garbles structs that hold a reference, so grow the list and write the slot itself: {int number; object reference}.
    static unsafe void Append(Il2CppSystem.Collections.Generic.List<BoatTypeAssetReference> list, BoatType type, AssetReference r) {
        list.Add(list[0]); int i = list.Count - 1; var arr = list._items.Pointer; byte* slot = (byte*)arr + 4 * IntPtr.Size + i * 2 * IntPtr.Size;
        *(int*)slot = (int)type; IL2CPP.il2cpp_gc_wbarrier_set_field(arr, (IntPtr)(slot + IntPtr.Size), r.Pointer);
        var back = list[i]; if (back.boatType != type || back.reference == null || back.reference.Pointer != r.Pointer) throw new Exception("could not write the ship list");
    }

    /// The game walks every value of its ship list type in several places; ours count as ships too.
    [HarmonyPatch(typeof(Il2CppSystem.Enum), nameof(Il2CppSystem.Enum.GetValues))]
    static class AddValues {
        static void Postfix(Il2CppSystem.Type __0, ref Il2CppSystem.Array __result) {
            if (ByType.Count == 0 || __0 == null || __0.FullName != "BoatType") return;
            var now = new List<BoatType>(); foreach (BoatType b in Enum.GetValues(typeof(BoatType))) now.Add(b); foreach (var k in ByType.Keys) now.Add((BoatType)k);
            __result = new Il2CppStructArray<BoatType>(now.ToArray()).Cast<Il2CppSystem.Array>();
        }
    }

    [HarmonyPatch(typeof(BoatSelectionMenu), nameof(BoatSelectionMenu.Initialize))]
    static class AddToMenu {
        static void Postfix(BoatSelectionMenu __instance) {
            var have = __instance.boatTypes; if (have == null) return; var now = new List<BoatType>(); for (int i = 0; i < have.Length; i++) now.Add(have[i]);
            int n = now.Count; foreach (var k in ByType.Keys) if (!now.Contains((BoatType)k)) now.Add((BoatType)k);
            if (now.Count != n) __instance.boatTypes = new Il2CppStructArray<BoatType>(now.ToArray());
            Plugin.L.LogInfo("Ship menu: " + string.Join(", ", now));
        }
    }

    /// The ship menu looks up each ship's brightness level and stops half way when there is none, so ours start at 0 like the rest.
    static void Brightness() {
        var gs = UnityEngine.Object.FindObjectOfType<GameState>(); if (gs == null || !gs.IsServer || !gs.IsSpawned || !gs.initialized.Value) return;   // any earlier, and the game trips over our entries while it fills these lists
        foreach (var k in ByType.Keys) {
            var n = gs.networkedHighestHardModeTierCompletedByBoatType; if (n != null && n.Count > 0 && !n.ContainsKey(k)) n.Add(k, 0);
            var a = gs.highestHardModeTierCompletedByBoatType; if (a != null && !a.ContainsKey((BoatType)k)) a.Add((BoatType)k, 0);
            var b = gs.highestHardModeTierRewardReceivedByBoatType; if (b != null && !b.ContainsKey((BoatType)k)) b.Add((BoatType)k, 0);
        }
    }

    /// Asks the packs themselves: a saved run is read before the ships are added to the game.
    static bool Ours(BoatType t, out BoatType like) { like = t; if ((int)t < 1000) return false; foreach (var (p, d) in All()) if (TypeOf(p, d) == t) return Enum.TryParse(d.BasedOn, out like); return false; }

    /// The game has a fixed answer per built-in ship here and gives up on any other, which would stop every save. A pack ship answers like the ship it is based on.
    [HarmonyPatch(typeof(BonusManager), nameof(BonusManager.GetArtifactStateForBoatType))]
    static class ArtifactState { static void Prefix(ref BoatType __0) { if (Ours(__0, out var like)) __0 = like; } }

    /// The same question comes up when a saved run is loaded: show the base ship just for that step.
    [HarmonyPatch(typeof(BonusManager), nameof(BonusManager.Construct))]
    static class ArtifactLoad {
        static void Prefix(GameData __0, ref int __state) { __state = 0; if (__0 != null && Ours(__0.CurrentBoatType, out var like)) { __state = (int)__0.CurrentBoatType; __0._CurrentBoatType_k__BackingField = like; } }
        static void Postfix(GameData __0, int __state) { if (__state != 0) __0._CurrentBoatType_k__BackingField = (BoatType)__state; }
    }

    /// Winning with a pack ship must not count as winning with a built-in one, and there are no level rewards for it.
    [HarmonyPatch(typeof(BoatManager), nameof(BoatManager.GetCompleteRunProgressionForBoatType))]
    static class NoShipBadge { static bool Prefix(BoatType __0, ref BoatProgression __result) { if (!Ours(__0, out _)) return true; __result = BoatProgression.None; return false; } }
    [HarmonyPatch(typeof(BoatManager), nameof(BoatManager.UnlockBoatRewards))]
    static class NoRewards { static bool Prefix(BoatType __0) => !Ours(__0, out _); }

    /// Called often; dresses a ship as soon as the game has made it.
    public static void Tick() {
        if (ByType.Count == 0) return;
        var bm = UnityEngine.Object.FindObjectOfType<BoatManager>(); if (bm == null) return; var map = bm.BoatByBoatType; if (map == null) return; Ammo.Ensure(bm.pool); Gear.Ensure(bm.pool); Brightness();
        foreach (var kv in ByType) {
            if (!map.TryGetValue((BoatType)kv.Key, out var boat) || boat == null) continue;
            if (bm.Initialized && !Stocked.Contains(boat.GetInstanceID())) try { if (Ammo.Fit(boat.gameObject, kv.Value.pack, kv.Value.def)) { Stocked.Add(boat.GetInstanceID()); boat.SetUniqueItemsDescriptions(); } } catch (Exception e) { Stocked.Add(boat.GetInstanceID()); Plugin.L.LogError($"Stocking {kv.Value.def.Name}: {e}"); }
            if (bm.Initialized) try { Companion.Tick(boat, kv.Value.pack, kv.Value.def, bm.Boat != null && bm.Boat.Pointer == boat.Pointer); } catch (Exception e) { Plugin.L.LogError("Companion: " + e); }
            if (Dressed.Add(boat.GetInstanceID())) try { Dress(boat, kv.Value.pack, kv.Value.def); } catch (Exception e) { Plugin.L.LogError($"Dressing {kv.Value.def.Name}: {e}"); }
        }
    }

    static void Look(Boat boat, Pack p, ShipDef d) {
        // the foam line still runs around pieces the pack took off: drop its points left of FoamFrom
        if (d.FoamFrom is float edge) foreach (var k in boat.GetComponentsInChildren<UnityEngine.U2D.SpriteShapeController>(true)) { if (k.name != "Foam") continue; var s = k.spline; for (int i = s.GetPointCount() - 1; i >= 0 && s.GetPointCount() > 4; i--) if (boat.transform.InverseTransformPoint(k.transform.TransformPoint(s.GetPosition(i))).x < edge) s.m_ControlPoints.RemoveAt(i); k.RefreshSpriteShape(); }
        Renderer hull = null; Texture sheet = null; var all = boat.GetComponentsInChildren<Renderer>(true);
        foreach (var r in all) { if (r.name == "coque") { hull = r; sheet = r.sharedMaterial.mainTexture; } if (d.Hide.Contains(r.name)) r.gameObject.SetActive(false); }
        if (hull == null) { Plugin.L.LogWarning("no hull found on " + d.Name); return; }
        if (d.Hull != null) {
            var painted = Art.Apply(sheet, d.Hull, p.Dir);
            foreach (var r in all) if (r.sharedMaterial != null && r.sharedMaterial.HasProperty("_MainTex") && r.sharedMaterial.mainTexture == sheet) r.material.mainTexture = painted;
        }
        if (d.PlateColor != null) {   // storage and cannon plates are drawn from another ship's sheet
            Texture2D plates = null; foreach (var r in all) { if (!r.name.Contains("PedestalModel") || r.sharedMaterial == null) continue; var t = r.sharedMaterial.mainTexture; if (t == null || t == sheet) continue;
                if (plates == null) plates = Art.Apply(t, new Sheet { Scale = 1, Outline = 0, Tint = new[] { new Paint { Rect = new[] { 0, 0, t.width, t.height }, Color = d.PlateColor, Ref = 175 } } }, p.Dir); r.material.mainTexture = plates; }
        }
        // hang add-ons beside the hull so they bob with the ship; positions are given in ship units
        foreach (var a in d.Parts) { var g = Art.Board(a, hull.sharedMaterial, hull.gameObject.layer, boat.transform, p.Dir); g.transform.SetParent(hull.transform.parent, true); if (a.Wag != 0) { Sway.Settings[g.name] = (a.Wag, a.WagSpeed); g.AddComponent<Sway>(); } }
    }

    static void Dress(Boat boat, Pack p, ShipDef d) {
        var key = "foolpacks/" + p.Name + "/ship/" + d.Id; var old = boat.boatDescription;
        var bd = UnityEngine.Object.Instantiate(old); bd.name = d.Id; bd.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        bd.boatName = Texts.Make(old.boatName, key + "/name", d.Name); bd.missionDescription = Texts.Make(old.missionDescription, key + "/description", d.Description);
        bd.unlockAchievement = BoatProgression.None; if (d.Picture != null) bd.image = Art.Sprite_(Path.Combine(p.Dir, d.Picture), old.image);
        boat.boatDescription = bd; Look(boat, p, d);
        Plugin.L.LogInfo($"Dressed ship {d.Name}: {boat.MaximumUnlockedCargoPedestals} of {boat.MaximumTotalCargoPedestals} storage spaces open");
    }
}

/// A gentle swing round the pivot, for tails and the like.
public class Sway : MonoBehaviour {
    public Sway(IntPtr p) : base(p) { }
    internal static readonly Dictionary<string, (float wag, float speed)> Settings = new(); Quaternion rest; (float wag, float speed) s;
    void Start() { rest = transform.localRotation; Settings.TryGetValue(name, out s); }
    void Update() { transform.localRotation = rest * Quaternion.Euler(0, 0, s.wag * Mathf.Sin(Time.time * s.speed)); }
}
