# AGENTS.md: everything an agent needs to install or make Ship of Fools mods

You are probably reading this because a person told you "read this and mod my game". This file is written for you, the agent. It covers three jobs:

1. **Install** the Keiko and Tabby Cat mod: sections 1 to 3.
2. **Make a new pack** (character, ship, ammo, trinket, pet): sections 4 to 7. No C# needed.
3. **Extend the loader** when a pack can't do what the person wants: sections 8 to 10.

If the person has not said which, ask them that one question. If they want something of their own, also ask what the character or ship should be and for photos or a description. Show them pictures early and often.

## 0. Ground rules

- **Never publish or commit files taken out of the game**: textures, meshes, sounds, decompiled code, or type listings. Extract them locally to look at if you need to. They belong in `ref/` or `dev/`, which git ignores. A pack ships only original art. The loader changes the player's own copy of the game's art in memory, at run time.
- **Never change the game's own files.** Everything here lives in the `BepInEx` folder. The built-in characters and ships stay as they are.
- **Protect the save.** Back it up before the first modded start (section 2, step 2). Use `tools\saveguard.ps1` around your own test runs.
- **Do not restart or drive the game while the person is playing.** Several scripts here close the game. Check that `ShipOfFools.exe` is not running, or ask.
- Ask before you download or install anything on the person's PC. Name the file, the source and the size.
- Say what you tested and what you did not.

## 1. Facts about the game

| | |
|---|---|
| Game | Ship of Fools, Steam app `1286580`, tested on v1.5.4, Windows |
| Engine | Unity 2020.3.16f1, **IL2CPP** (there is no `Assembly-CSharp.dll` to edit) |
| Mod loader | BepInEx **6** for Unity **IL2CPP**, win-x64, tested with `6.0.0-be.794`. BepInEx 5 and the Mono build do not work |
| Game code | `BepInEx\interop\Core.dll`, generated on the first start with BepInEx |
| Libraries in use | Netcode for GameObjects, Zenject, Addressables, Unity Localization, Wwise |
| Save | `%USERPROFILE%\AppData\LocalLow\Fika Productions\ShipOfFools\1286580\<steam id>\save.bin` |
| Log | `<game>\BepInEx\LogOutput.log`. Read it after every start |

Not tested: online co-op, Linux or Steam Deck, other game versions, and a full run from start to finish. Ids are made from pack names, so co-op partners with identical packs should agree on them, but nobody has tried it.

## 2. Install the mod

Work in PowerShell. `<game>` is the folder that holds `ShipOfFools.exe`. The scripts find it through Steam. If they can't, set `$env:SHIP_OF_FOOLS_DIR`.

1. **Check** that the game has been started at least once without mods, and is closed now.
2. **Back up the save**: copy the whole `ShipOfFools\1286580` folder from the table above to a safe place. Tell the person where.
3. **Install BepInEx 6.** Get the file named `BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.<build>+<commit>.zip` from <https://builds.bepinex.dev/projects/bepinex_be> (about 40 MB). Build 794 is the tested one. Unzip it into `<game>`, so that `winhttp.dll`, `doorstop_config.ini`, `dotnet\` and `BepInEx\` sit next to `ShipOfFools.exe`.
4. **Start the game once and wait for the main menu.** The first start takes some minutes, needs the internet, and may look frozen: BepInEx is generating `BepInEx\interop`. Then close the game. Check that `<game>\BepInEx\interop\Core.dll` exists.
5. **Put the mod in**, one of two ways:
   - *Ready-made*: download [`download/FoolPacks-Keiko-0.1.0.zip`](https://github.com/ryanomatic/ship-of-fools-foolpacks/raw/main/download/FoolPacks-Keiko-0.1.0.zip) (about 8 MB) and unzip it into `<game>\BepInEx\plugins`. You should end up with `plugins\FoolPacks\FoolPacks.dll` and `plugins\FoolPacks\packs\Keiko\pack.json`.
   - *From source*: needs a .NET SDK, version 8 or newer (only the compiler is used). Then run:
     ```powershell
     powershell -ExecutionPolicy Bypass -File .\build.ps1
     powershell -ExecutionPolicy Bypass -File .\install.ps1
     ```
6. **Start the game and check the log** for these lines:
   ```
   Pack: Keiko 0.1.0 by R (1 character(s), 1 ship(s))
   Added character Keiko at slot ...
   Added ship The Tabby Cat as number 719987
   ```
   The character line appears when a player slot is made and the ship line when the harbour loads, not at the main menu.
7. **Tell the person how to find it**: Keiko is the last character in character selection (press previous once from the first one). The Tabby Cat is the last ship in the ship menu at the harbour.

**Remove it**: finish or abandon any run on the Tabby Cat first, then run `uninstall.ps1`. The lasting part of the save is kept free of mod data, but a *run in progress* on a modded ship needs the mod to load. To switch off all mods, rename `<game>\winhttp.dll`.

### If something goes wrong

| What you see | Likely cause |
|---|---|
| No `LogOutput.log` at all | BepInEx is in the wrong folder, or it is the wrong build (Mono, x86, BepInEx 5) |
| `build.ps1` says BepInEx has not prepared the game | Step 4 was skipped or the game was closed too early |
| `Skipping <pack>: ...` in the log | `pack.json` is not valid. The message says where |
| `Character X failed` or `Ship X failed` | Wrong `basedOn` name, missing picture, or overlay of the wrong size. The message says which |
| Compile errors after a game update | Names in the game changed. Delete `BepInEx\interop`, start once, run `tools\sigs.ps1`, and compare |
| Steam overwrote something | Only game files are checked by Steam; `BepInEx` stays. Repeat step 3 if `winhttp.dll` is gone |

## 3. What is in this repository

```
AGENTS.md            this guide
build.ps1            compiles src\<name> to bin\<name>.dll against the player's own game
install.ps1          copies the loader and the packs into the game
uninstall.ps1        takes them out again
download\            the ready-made mod as a zip, loader and Keiko pack together
src\FoolPacks\       the loader (the framework)
  Plugin.cs            start-up, reads pack.json, all pack.json classes
  Characters.cs        new characters, pinned parts, localized texts
  Art.cs               picture loading and sheet repainting
  Gear.cs              starting trinkets and the thing in the character's hands
  Ships.cs             new ships, and every patch that keeps menus and saves working
  Ammo.cs              new ammo, its box, magazine, shot and hit effect
  Companion.cs         a pet that roams a ship and pounces on enemies
src\DevBridge\       test plugin: lets you drive and inspect the running game. Never ship it
packs\Keiko\         the example pack: character, ship, ammo, trinket, pet
examples\MinimalPack a pack with no art at all. Start from this one
art\*.py             scripts that draw most of Keiko's art. Good models for drawing your own
tools\               test, inspection and asset-viewing scripts
```

## 4. Make your own pack

A pack is a folder in `packs\` with a `pack.json`. Several packs can be installed together.

1. Copy `examples\MinimalPack` to `packs\<YourPack>`, change `name`, `author` and every `id`.
2. Run `build.ps1`, then `install.ps1 -Pack <YourPack>`, start the game, read the log.
3. Once that works, add pictures one at a time and look at each in the game.

Rules for the file: property names ignore upper and lower case, comments and trailing commas are allowed, and picture paths are relative to the pack folder with `/`. **Ids are permanent.** Numbers are made from the pack name and the id, so renaming either breaks runs in progress.

Leave a picture out and the built-in one stays, except where the tables below say **required**.

### 4.1 `characters`

| Field | Meaning |
|---|---|
| `id`, `name`, `description` | **required** |
| `basedOn` | Built-in character to copy: body, animations, sounds. Default `Axolotl` |
| `recipe` | JSON file that repaints the body, section 5. Its pictures are relative to *its own* folder |
| `portrait`, `silhouette`, `dialoguePortrait` | Pictures for the menus. The game's are 138x158; Keiko's are 276x316 |
| `startingTrinket` | `id` of a trinket in the same pack |
| `weapon` | Replaces the paddle, section 4.5 |

New characters are unlocked from the start. The other names in the game: `Angler, Betta, BirdBoy, Cat` (a catfish)`, Diver, Eel, Fish, Frog, Goldfish, Koi, Piranha, Poulp, Shark, Shell, Shrimp, Snail, Twin`. Only `Axolotl` has been tested. Each has its own sheet layout and possibly its own bones, so a recipe made for one does not fit another.

### 4.2 `ships`

| Field | Meaning |
|---|---|
| `id`, `name`, `description` | **required** |
| `basedOn` | `Default`, `Stormstrider`, `Cargo`, `Siren` or `War`. Default `Cargo`. **The base ship decides the storage**: `Cargo` has 6 spots |
| `startingAmmo` | `id` of an ammo in the same pack. Replaces the ammo box the base ship starts with |
| `picture` | Ship menu picture, side view, about 1000 px wide, transparent |
| `hull` | A repaint of the ship's sheet, same format as section 5. Paths are relative to the pack folder |
| `parts` | Flat pictures fixed to the ship, section 6 |
| `hide` | Names of built-in pieces to switch off. On `Cargo`, `finA` and `finB` are the propellers |
| `foamFrom` | Removes the foam line left of this x. Use it when you erase the stern |
| `plateColor` | `#rrggbb` tint for storage and cannon plates that are drawn from another ship's sheet. On `Cargo` the plates stayed grey stone in our tests |

Only `Cargo` has been tested as a base. Winning with a pack ship gives no badge and no ship level rewards, so it can't corrupt the built-in ships' progress.

### 4.3 `ammo`

| Field | Meaning |
|---|---|
| `id`, `name`, `description` | **required** |
| `basedOn` | Built-in ammo item to copy. Default `Scrap`. Others: `CanOfBeans, Bomb, Dynamite, IceCube, Molotov, OilBarrel, Seashell, GoldNugget, CrystalBall, PaperPlane, FishEye, Sponge` and more |
| `basedOnShot` | Built-in shot to copy when it has another name, for example `Bean` for `CanOfBeans` |
| `image` | The shot in flight and the item picture, about 256 px |
| `icon` | Inventory picture. Default: `image` |
| `box`, `magazine` | The box on deck (about 512 px) and what a player carries (about 256 px) |
| `damage` | `Minimal, VeryLow, Lower, Low, Medium, High, Higher, VeryHigh, Extreme, Seagodly` |
| `explosion`, `explosionSize` | `Regular, Fire, Ice, Oil, IgnitedOil, Steam, Resonance, Feather, Electric, FishingNet, Sponge`; `Medium` or `Big`. No `explosion` keeps the base shot's behaviour |
| `burst`, `burstGrid`, `burstFps`, `burstSize` | Flip-book played where it hits: a square sheet of `burstGrid` x `burstGrid` frames (default 4), read left to right, then down. Default 25 fps, size 9 |
| `windowColor`, `capacity` | Magazine window colour, and shots per magazine |

New ammo comes only with its ship. It never drops as loot.

### 4.4 `trinkets`

`id`, `name`, `description`, `image`, `stat`, `add` (default 1), `multiply` (default 1). A trinket changes one player stat. Useful ones:

`paddleProjectile` (a blast with each swing), `paddleDamageBonus`, `paddleDamageMultiplier`, `paddleSizeMultiplier`, `paddleIgniteChance`, `criticalHitChance`, `cannonFireRateMultiplier`, `magDamageMultiplier`, `projectileDamageMultiplier`, `projectileSizeMultiplier`, `projectileBounceChance`, `projectileFreezeChance`, `additionalMagCapacity`, `additionalHomingLevel`, `harpoonDamageBonus`, `cashOnHitAmount`.

The full list is in the `PlayerStats` class (`tools\sigs.ps1`). Only `paddleProjectile` has been tested in play. A trinket reaches the game only as some character's `startingTrinket`, and the base character's own starting trinket must be a stat trinket. Axolotl's is.

### 4.5 `weapon` (inside a character)

`image` is a tall picture with the end that hits at the top. `swing` is up to four blurred pictures for the fast spin (512x256 works). `width`, `y0`, `y1` are in model units; the built-in paddle runs from 0 to 5.5. Defaults: 2, 0, 5.6. The swing, reach and damage stay the paddle's. `art\paw.py` draws Keiko's.

### 4.6 `companions`

A pet that strolls the deck of `ship` and pounces on enemies that board. Nothing can hurt it.

`id`, `name`, `ship`, `sheet`, `anims` are **required**. Optional: `width` (ship units, 3.2 is a small cat), `speed`, `runSpeed`, `leapRange`, `damage` (1.5 is gentle), `rest` (seconds between walks).

`anims` is a JSON file:

```json
{ "frameWidth": 320, "frameHeight": 240, "columns": 6, "ground": 206, "fps": 20,
  "idle":   { "first": 0,  "count": 8,  "hold": [3,3,3,3,3,3,3,3] },
  "walk":   { "first": 8,  "count": 8,  "hold": [2,2,2,2,2,2,2,2] },
  "pounce": { "first": 16, "count": 14, "hold": [2,2,2,2,2,2,1,3,2,3,1,3,2,2] },
  "leapFrame": 6, "hitFrame": 9 }
```

Frames face right and are mirrored for left. `ground` is the pixel row the feet stand on. `hold` is how long each frame stays, in ticks of `fps`. Between `leapFrame` and `hitFrame` (counted inside the pounce) the pet flies to its target, and on `hitFrame` it does damage. **`pounce` must be the last clip in the sheet**, because the number of rows is worked out from it. `art\roamer.py` draws Keiko's from key poses and also makes an animated preview.

## 5. Repainting a body or hull (the recipe)

The loader takes the player's own copy of the game's sheet and applies these steps in this order:

1. enlarge it `scale` times (default 2)
2. `erase`: rectangles become fully clear
3. `tint`: change colour, keep the shading. `ref` is the brightness that maps to the full colour (219 suits Axolotl)
4. `fill`: flat colour inside the ink outline
5. `overlay`: your original art, clipped to the inside of the existing shapes
6. `paste`: rectangles where the overlay is taken exactly as it is, transparency included

```json
{ "front": {
    "scale": 2, "outline": 2.2, "overlay": "front_overlay.png",
    "erase": [[84,110,240,162]],
    "tint":  [{ "rect": [268,640,62,136], "color": "#94897b", "ref": 219 }],
    "fill":  [{ "rect": [130,428,164,148], "color": "#b89d7c" }],
    "parts": [{ "image": "ear_front.png", "bone": "C_neckA01Def_JNT", "x": -0.86, "y": 4.76, "w": 1.15, "h": 1.3, "z": -0.08, "rot": 12 }]
  },
  "back": { } }
```

- Characters have a `front` and a `back`. For a ship's `hull`, write the contents of one of them directly.
- Rectangles are `[x, y, width, height]` from the **top left, in pixels of the original sheet**, before scaling.
- The overlay must be exactly sheet size times `scale`. Axolotl: 512x1024, so 1024x2048. Cargo hull: use `scale` 1, so 2048x4096.
- `outline` is the width of the ink line that stays untouched. 0 paints right to the edge.
- Erase both colour and transparency (the loader does): the game's shader still draws clear pixels that keep a colour.

**Axolotl's sheet**, front and back alike: head x 139 to 283, y 439 to 564; gills and head decoration around `[84,110,240,162]`; body around `[184,706,54,84]`; arms `[86,640,62,136]` and `[268,640,62,136]`; hands near (104,757) and (312,757); upper legs `[140,796,144,80]`; lower legs and feet `[140,876,136,132]`. `packs\Keiko\character\recipe.json` is a complete working example.

**Cargo's sheet**: `[0,3160,600,560]` and `[560,3690,540,400]` are the engines, `[1300,3345,380,470]` is the triangle fin.

### Character parts

Ears, tail, whiskers, a bow tie: flat pictures pinned to a bone, listed in `parts`.

- `x`, `y`: middle of the picture in model units, as seen on screen. The top of Axolotl's head is about y 4.5.
- `w`, `h`: size. `rot`: degrees. `flip`: mirror it.
- `z`: **larger is nearer the viewer** (the opposite of ships). Front view: the head reaches 0.05, so -0.08 is behind it and 0.08 is on top. Back view: the body is at 0 and the head at 0.12.
- `wag`, `wagSpeed`, `pivotX`, `pivotY`: swing in degrees, speed, and the swing point measured from the middle.
- `blink: true`: shown for a moment every few seconds. Use it for closed eyes.
- Bones on Axolotl: `C_neckA01Def_JNT` (head), `C_spineA05Def_JNT` (chest), `C_spineA01Def_JNT` (hips).
- The front view is also the menu picture. A tail that sticks out below the body looks wrong from the front, so give it to the back view only.

## 6. Ship parts

`parts` on a ship places upright pictures on it: `image, x, y, z, w, h`, and optionally `rot, flip, wag, wagSpeed, pivotX, pivotY`. Units are ship units, measured on `Cargo`:

- `x` along the ship: stern rail -11.5, back storage -10.2, cannons -3.3 and 4.5, front storage 11.1 and 15.9, wheel 19.4, bow about 21.
- `y` up: 0 is the water line, the deck is at 4.5, the raised ends at 5.6. Everything below 0 is hidden by the water.
- `z` away from the viewer: the visible side is about -7, the far side about 6. **Smaller is in front** (the opposite of characters).
- The camera looks down, so upright pictures look squashed. **Multiply the height by 1.41** to keep their shape.
- Leave at least 4 px of empty border, or edges smear.

## 7. Making art that fits

- Style: thick, slightly uneven black outlines, flat colours, one step of darker shading, muted palette.
- If you can't paint, draw with code. `art\keiko.py`, `paw.py` and `roamer.py` use Pillow, drawing at 3 to 4 times the size and scaling down.
- With photos of a pet, note the pattern first: which parts are white, where stripes run, eye colour, nose colour, collar. Then draw a front view and show it to the person before anything else.
- To see your repaint **without starting the game**, export the base sheet and mesh from the person's own copy into `ref\` (ignored by git), then use `tools\recipe.py` (the same steps as section 5) and `tools\preview.py`:
  ```powershell
  python -m venv venv; .\venv\Scripts\python -m pip install -r tools\requirements.txt
  .\venv\Scripts\python tools\inventory.py "<game>\ShipOfFools_Data" dev\assets.tsv
  .\venv\Scripts\python tools\export.py "<bundle>" ref tex:AxolotlFront_atlas_v01 tex:AxolotlBack_atlas_v01 mesh:AxoFront mesh:AxoBack
  .\venv\Scripts\python art\keiko.py
  ```
  Create `dev` and `ref` first. `inventory.py` lists every named asset with the first 8 letters of its bundle; bundles are in `ShipOfFools_Data\StreamingAssets\aa\StandaloneWindows64`. `sheet.py` makes a contact sheet of textures and `meshinfo.py` prints which part of the sheet belongs to which bone.
- To check what the loader painted, put an empty `debug.txt` in the folder its paths are relative to (inside the installed pack). The finished sheet is written there as `debug_<name>.png`. It contains game art, so don't share it.

## 8. Testing in the real game

`tools\test.ps1` builds everything, guards the save, installs, **restarts the game**, opens character selection, picks the last character and takes a picture. `tools\start.ps1 -Ship <number>` then starts a run and switches to a ship; the number is in the log line `Added ship ... as number`. `tools\continue.ps1 -Save <copy of a save.bin>` restarts the game and continues a saved run. When you are done, always run:

```powershell
.\tools\saveguard.ps1 end
```

It closes the game and puts the person's save back. Then delete `<game>\BepInEx\plugins\DevBridge.dll`.

`tools\cmd.ps1` talks to the running game through DevBridge. Give it one quoted string per command:

| Command | Does |
|---|---|
| `list <Type>` | every loaded object of a type |
| `dump <Type>[#n or #name] [path]` | all its properties |
| `get <Type> a.b[2].c` | one value |
| `set <Type> property value` | change a value |
| `call <Type> Method args` | call a method |
| `tree <Type> depth [path]`, `parts <Type> path` | child objects, renderers with their materials |
| `mesh <Type> renderer`, `mat <Type> path` | vertices and bones, shader values |
| `shot name.png` | picture, saved in `BepInEx\devbridge` |
| `scenes`, `speed 0.2` | loaded scenes, slow motion (set it back to 1) |
| `board`, `helm`, `choose 0` | put players on the ship, use the wheel, pick a map tile |
| `swing`, `fireat <ammo number> <speed>`, `spline` | swing the paddle, shoot at the nearest enemy, list foam points |

Check at least: the character from the front and the back, idle and running; the ship menu entry; the ammo hitting an enemy; **saving on the new ship, closing the game completely, and continuing the run**. That last one found the worst bugs.

## 9. How the loader works

- **Characters**: a prefix on `PlayerState.Awake` adds entries to `characters`. Each is a copy of a built-in `PlayableCharacter` and its prefab with new network and character ids.
- **Ships**: a prefix on `BoatManager.Awake` adds a second reference to the base ship under a new `BoatType` number. `Ships.Tick` runs every second and dresses the ship once the game has made it.
- **Ammo**: a new `ProjectileType` number. `ProjectilePool.InitializeProjectile` is answered by the loader for those numbers. The box and magazine are copied prefabs. The base ship's starting box is traded for the new one after `BoatManager.Initialized`.
- **Numbers**: `1000 + hash % 1000000`, from `Plugin.Hash`. Never use C#'s `GetHashCode`, which differs per start.
- **Texts**: `Texts.Make` adds entries to the game's own string tables, and `Texts.Ensure` puts them back when a table is loaded again. The same text is used in every language.

To add a feature: run `tools\sigs.ps1`, search `dev\sigs.txt` for the class, look at live objects with DevBridge, then copy a built-in thing and change the copy. That approach worked every time. Building from nothing mostly did not.

## 10. Traps we already fell into

**IL2CPP and BepInEx**
- Many Unity methods were stripped from the game and throw when called, such as most `ParticleSystem` setters, `Spline.RemovePointAt`. That is why hit effects are flip-books on our own component, and foam points are removed through `m_ControlPoints`.
- `list.Add` garbles structs that hold a reference. `Ships.Append` writes the slot by pointer instead.
- Your own `MonoBehaviour` classes need `ClassInjector.RegisterTypeInIl2Cpp<T>()` before use and a constructor taking `IntPtr`.
- C# fields you set on an injected component are not copied by `Instantiate`. Keep settings in a static dictionary by object name, as `PartSync` and `FlipBook` do.
- Mark every texture, mesh, material and copied asset with `HideFlags.DontUnloadUnusedAsset`, or it vanishes at the next scene load.
- Keep copied prefabs under an inactive, `DontDestroyOnLoad` parent **without** hide flags. With them, Unity threw the copies away.

**Characters**
- The front body uses two materials, body and outline. Both need the new sheet.
- Skinned bodies are flat, and parts are sorted by z only.

**Ships and saves.** The game has fixed lists of its five ships in many places, and an unknown number throws. All of these are patched in `Ships.cs` and `Ammo.cs`. Keep them if you rewrite anything:
- `BonusManager.GetArtifactStateForBoatType`: without the patch **every save fails**.
- `BonusManager.Construct`: without it, loading a saved run hangs on a black screen.
- `BoatManager.GetCompleteRunProgressionForBoatType` and `UnlockBoatRewards`: no badge or rewards for pack ships.
- `Enum.GetValues(BoatType)`: must include the new numbers.
- The brightness level dictionaries in `GameState`: a missing entry stops the ship menu half way. Add entries only **after** `GameState.initialized` is true. Earlier than that, starting a game sometimes sticks on a black screen.
- A saved run is read *before* `BoatManager.Awake`, so decide "is this ship ours?" from the pack list, not from what has been added to the game so far.
- Ships that are not in use stay loaded and active in the same spot. Compare with `BoatManager.Boat` before showing anything on a ship.
- `PersistenceManager.SaveGame`: pack numbers are removed from the lasting lists, so the save still works without the mod.

**Everything else**
- A pet standing on the deck had its feet cut off by the boards. It is drawn slightly towards the camera.
- Objects the network creates need `NetworkManager.PrefabHandler.AddHandler`, see `Net.Register`.
- Read the log for exceptions even when the screen looks fine.

## 11. Before you share a pack

- [ ] Only original art in the pack folder. No `debug_*.png`, nothing from `ref\` or `dev\`.
- [ ] No personal details: names, e-mail addresses, Steam ids, `C:\Users\...` paths, photo locations.
- [ ] `DevBridge.dll` is not included.
- [ ] Works after a full restart, including continuing a saved run.
- [ ] The person has seen it and agrees to sharing it.

Share the `packs\<YourPack>` folder as a zip. People unzip it into `<game>\BepInEx\plugins\FoolPacks\packs`.
