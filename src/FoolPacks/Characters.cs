using System; using System.Collections.Generic; using System.IO; using System.Linq; using HarmonyLib; using Unity.Netcode; using UnityEngine;
using UnityEngine.Localization; using UnityEngine.Localization.Tables;

namespace FoolPacks;

[HarmonyPatch(typeof(PlayerState), nameof(PlayerState.Awake))]
static class AddCharacters {
    static readonly Dictionary<string, PlayableCharacter> Made = new();
    static void Prefix(PlayerState __instance) {
        var list = __instance.characters; if (list == null) return;
        foreach (var p in Plugin.Packs) foreach (var d in p.Characters) {
            try {
                var key = p.Name + "/" + d.Id;
                if (!Made.TryGetValue(key, out var c) || c == null) Made[key] = c = Build(p, d, list, key);
                bool there = false; for (int i = 0; i < list.Count; i++) there |= list[i] != null && list[i].Pointer == c.Pointer;
                if (!there) { list.Add(c); Plugin.L.LogInfo($"Added character {d.Name} at slot {list.Count - 1}"); }
            } catch (Exception e) { Plugin.L.LogError($"Character {d.Id} failed: {e}"); }
        }
    }

    static PlayableCharacter Build(Pack p, CharacterDef d, Il2CppSystem.Collections.Generic.List<PlayableCharacter> list, string key) {
        PlayableCharacter src = null; for (int i = 0; i < list.Count; i++) if (((UnityEngine.Object)list[i]).name == d.BasedOn) src = list[i];
        if (src == null) throw new Exception("no built-in character called " + d.BasedOn);
        var go = UnityEngine.Object.Instantiate(src.prefab.gameObject, Plugin.Holder.transform, false); go.name = d.Id;
        var pc = go.GetComponent<PlayerController>(); go.GetComponent<NetworkObject>().GlobalObjectIdHash = Plugin.Hash("foolpacks:" + key); go.GetComponent<CharacterID>().id = "foolpacks:" + key;
        var r = d.Recipe == null ? new Recipe() : Plugin.Read<Recipe>(Path.Combine(p.Dir, d.Recipe)); var dir = d.Recipe == null ? p.Dir : Path.GetDirectoryName(Path.Combine(p.Dir, d.Recipe));
        Dress(pc.frontRenderer, r.Front, dir); Dress(pc.rearRenderer, r.Back, dir);

        var c = UnityEngine.Object.Instantiate(src); ((UnityEngine.Object)c).name = d.Id; c.hideFlags |= HideFlags.DontUnloadUnusedAsset;
        c.prefab = pc; pc.character = c; c.unlockAchievement = list[0].unlockAchievement; c.dlc = list[0].dlc;   // open from the start, like the first character
        if (d.Weapon != null) Gear.Weapon(pc, p, d.Weapon);
        if (d.StartingTrinket != null) c.heirloomTrinket = Gear.Starting(p, p.Trinkets.First(t => t.Id == d.StartingTrinket), src.heirloomTrinket);
        if (d.Portrait != null) c.characterSelectionAvatar = Art.Sprite_(Path.Combine(p.Dir, d.Portrait), src.characterSelectionAvatar);
        if (d.Silhouette != null) c.characterSelectionSilhouette = Art.Sprite_(Path.Combine(p.Dir, d.Silhouette), src.characterSelectionSilhouette);
        if (d.DialoguePortrait != null) c.dialogueAvatar = Art.Sprite_(Path.Combine(p.Dir, d.DialoguePortrait), src.dialogueAvatar);
        c.Cast<Character>().name = Texts.Make(src.Cast<Character>().name, "foolpacks/" + key + "/name", d.Name);
        c.description = Texts.Make(src.description, "foolpacks/" + key + "/description", d.Description);
        return c;
    }

    static void Dress(Renderer rend, Sheet s, string dir) {
        if (s == null) return;
        var m = new Material(rend.sharedMaterial); m.hideFlags |= HideFlags.DontUnloadUnusedAsset; var sheet = m.mainTexture; m.mainTexture = Art.Apply(sheet, s, dir);
        var mats = rend.sharedMaterials;   // the body is drawn by more than one material; replace every one that uses this sheet
        for (int i = 0; i < mats.Length; i++) if (mats[i] != null && mats[i].HasProperty("_MainTex") && mats[i].mainTexture == sheet) { if (mats[i].Pointer == rend.sharedMaterial.Pointer) mats[i] = m; else { var x = new Material(mats[i]); x.hideFlags |= HideFlags.DontUnloadUnusedAsset; x.mainTexture = m.mainTexture; mats[i] = x; } }
        rend.sharedMaterials = mats;
        var root = rend.transform; var bones = rend.Cast<SkinnedMeshRenderer>().bones; PartSync first = null;
        foreach (var a in s.Parts) {
            var g = Art.Quad(a, rend, root, dir);
            Transform b = null; for (int i = 0; i < bones.Length; i++) if (bones[i] != null && bones[i].name == a.Bone) b = bones[i];
            if (b == null) { Plugin.L.LogWarning("no bone " + a.Bone); b = root; }
            PartSync.Settings[g.name + "@" + rend.name] = (a.Wag, a.WagSpeed, a.Blink); g.name += "@" + rend.name;
            g.transform.SetParent(b, true); first = g.AddComponent<PartSync>();
        }
    }
}

/// Keeps a pinned part in step with its body (front or back view showing) and wags it if asked.
public class PartSync : MonoBehaviour {
    public PartSync(IntPtr p) : base(p) { }
    internal static readonly Dictionary<string, (float wag, float speed, bool blink)> Settings = new();
    Renderer me, body; Quaternion rest; float wag, speed, seed, next; bool ready, blink;
    void Awake() {
        me = GetComponent<Renderer>(); rest = transform.localRotation; seed = UnityEngine.Random.value * 6f;
        var n = name; if (Settings.TryGetValue(n, out var s)) { wag = s.wag; speed = s.speed; blink = s.blink; }
        var want = n.Substring(n.IndexOf('@') + 1);
        for (var t = transform; t != null && body == null; t = t.parent) foreach (var r in t.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (r.name == want) { body = r; break; }
        ready = body != null;
    }
    void LateUpdate() {
        if (!ready) return; bool show = body.enabled && body.gameObject.activeInHierarchy;
        if (blink) { if (Time.time > next + .13f) next = Time.time + UnityEngine.Random.Range(2.5f, 5.5f); show &= Time.time >= next; }
        me.enabled = show; me.sortingLayerID = body.sortingLayerID; me.sortingOrder = body.sortingOrder; gameObject.layer = body.gameObject.layer;
        if (wag != 0) transform.localRotation = rest * Quaternion.Euler(0, 0, wag * Mathf.Sin(Time.time * speed + seed));
    }
}

/// Adds the pack's names and descriptions to the game's own text tables.
static class Texts {
    static readonly List<(TableReference table, string key, string value)> Entries = new(); static readonly HashSet<string> Done = new();
    public static LocalizedString Make(LocalizedString like, string key, string value) {
        Entries.Add((like.TableReference, key, value ?? "")); Ensure();
        var l = new LocalizedString(); l.TableReference = like.TableReference; l.TableEntryReference = key; return l;
    }
    public static void Ensure() {
        if (Entries.Count == 0) return;
        foreach (var o in Resources.FindObjectsOfTypeAll(Il2CppInterop.Runtime.Il2CppType.Of<StringTable>())) {
            var t = o.TryCast<StringTable>(); if (t == null || t.SharedData == null) continue;
            foreach (var e in Entries) {
                var id = t.GetInstanceID() + e.key; if (Done.Contains(id)) continue;
                var tn = e.table.ReferenceType == TableReference.Type.Guid ? null : e.table.TableCollectionName;
                if (tn != null ? t.TableCollectionName != tn : !t.SharedData.TableCollectionNameGuid.Equals(e.table.TableCollectionNameGuid)) continue;
                t.AddEntry(e.key, e.value); Done.Add(id);
            }
        }
    }
}
