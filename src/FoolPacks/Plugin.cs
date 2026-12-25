// FoolPacks: a content-pack loader for Ship of Fools. Packs live in <plugin folder>\packs\<PackName>\pack.json
using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text.Json;
using BepInEx; using BepInEx.Logging; using BepInEx.Unity.IL2CPP; using HarmonyLib;
using Il2CppInterop.Runtime.Injection; using UnityEngine;

namespace FoolPacks;

[BepInPlugin(Id, "FoolPacks", "0.1.0")]
public class Plugin : BasePlugin {
    public const string Id = "foolpacks.loader";
    public static ManualLogSource L; public static readonly List<Pack> Packs = new(); static GameObject holder;
    /// An inactive parent keeps prefab copies asleep: Unity does not wake children of an inactive object.
    /// Made on first use, with no hide flags: Unity threw the copies away on the next scene load when the parent had them.
    public static GameObject Holder { get { if (holder == null) { holder = new GameObject("FoolPacks prefabs"); holder.SetActive(false); UnityEngine.Object.DontDestroyOnLoad(holder); } return holder; } }
    static readonly JsonSerializerOptions Opt = new() { PropertyNameCaseInsensitive = true, IncludeFields = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    public override void Load() {
        L = Log;
        ClassInjector.RegisterTypeInIl2Cpp<PartSync>(); ClassInjector.RegisterTypeInIl2Cpp<Runner>(); ClassInjector.RegisterTypeInIl2Cpp<Sway>(); ClassInjector.RegisterTypeInIl2Cpp<FlipBook>(); ClassInjector.RegisterTypeInIl2Cpp<Companion>();
        var dir = Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location), "packs");
        Directory.CreateDirectory(dir);
        foreach (var d in Directory.GetDirectories(dir).OrderBy(x => x, StringComparer.OrdinalIgnoreCase)) {
            var f = Path.Combine(d, "pack.json"); if (!File.Exists(f)) continue;
            try { var p = Read<Pack>(f); p.Dir = d; Packs.Add(p); L.LogInfo($"Pack: {p.Name} {p.Version} by {p.Author} ({p.Characters.Count} character(s), {p.Ships.Count} ship(s))"); }
            catch (Exception e) { L.LogError($"Skipping {Path.GetFileName(d)}: {e.Message}"); }
        }
        AddComponent<Runner>();
        new Harmony(Id).PatchAll(typeof(Plugin).Assembly);
    }
    public static T Read<T>(string f) => JsonSerializer.Deserialize<T>(File.ReadAllText(f), Opt);
    /// Stable across computers, so co-op partners with the same pack agree on the id.
    public static uint Hash(string s) { uint h = 2166136261; foreach (var c in s) { h ^= c; h *= 16777619; } return h; }
}

public class Pack { public string Name = "?", Author = "?", Version = "1.0", Dir; public List<CharacterDef> Characters = new(); public List<ShipDef> Ships = new(); public List<AmmoDef> Ammo = new(); public List<TrinketDef> Trinkets = new(); public List<CompanionDef> Companions = new(); }
/// BasedOn: a built-in ammo item such as Scrap, CanOfBeans or Bomb. BasedOnShot: the built-in shot to copy, when its name differs (Bean for CanOfBeans).
/// Explosion: Regular, Fire, Ice, Oil, Steam, Electric... ExplosionSize: Medium or Big. Damage: Minimal, Lower, Low, Medium, High...
public class AmmoDef { public string Id, Name, Description, BasedOn = "Scrap", BasedOnShot, Image, Box, Magazine, Icon, Damage, Explosion, ExplosionSize = "Medium", WindowColor; public int Capacity;
    /// Burst: a square flip-book sheet played once where the shot hits (BurstGrid x BurstGrid frames, left to right then down).
    public string Burst; public int BurstGrid = 4; public float BurstFps = 25, BurstSize = 9; }
/// BasedOn: Default, Stormstrider, Cargo, Siren or War.
public class ShipDef { public string Id, Name, Description, BasedOn = "Cargo", Picture, StartingAmmo; public float? FoamFrom;
    /// Names of built-in pieces to switch off, a repaint of the ship's sheet, and flat pictures placed in ship units
    /// (x along the ship, y up, z away from the viewer; x/y/z is the middle of the picture).
    public string[] Hide = Array.Empty<string>(); public Sheet Hull; public string PlateColor; public Part[] Parts = Array.Empty<Part>(); }
public class CharacterDef {
    public string Id, Name, Description, BasedOn = "Axolotl", Recipe, Portrait, Silhouette, DialoguePortrait, StartingTrinket; public WeaponDef Weapon;
}
public class Recipe { public Sheet Front, Back; }
public class Sheet {
    /// Width of the ink outline that repaints leave alone, in sheet pixels. 0 paints right up to the edge.
    public float Outline = 2.2f;
    public int Scale = 2; public string Overlay; public int[][] Erase = Array.Empty<int[]>(), Paste = Array.Empty<int[]>();
    public Paint[] Tint = Array.Empty<Paint>(), Fill = Array.Empty<Paint>(); public Part[] Parts = Array.Empty<Part>();
}
public class Paint { public int[] Rect; public string Color; public float Ref = 219; }
/// A flat picture pinned to a bone. x/y/w/h/z are in the model's own units; larger z is nearer the viewer.
public class Part { public string Image, Bone; public float X, Y, W, H, Z, Rot, Wag, WagSpeed = 2, PivotX, PivotY; public bool Flip, Blink; }

public class Runner : MonoBehaviour {
    public Runner(IntPtr p) : base(p) { }
    float next;
    void Update() { if (Time.unscaledTime < next) return; next = Time.unscaledTime + 1f; Texts.Ensure(); Ships.Tick(); }
}
