# FoolPacks: a mod framework for Ship of Fools, with Keiko the cat

![The Tabby Cat at the dock with Keiko aboard](media/tiny_roaming_keiko.png)

This repository holds two things for the game [Ship of Fools](https://store.steampowered.com/app/1286580/):

- **The Keiko mod.** Keiko, a real tabby cat, as a playable character with a red bow tie and a paw swipe instead of a paddle. The Tabby Cat, a ship with a tail, paws and six storage spots. Cat food cans that explode on impact. And a second, tiny Keiko who roams the ship, can't be hurt, and pounces on anything that climbs aboard.
- **FoolPacks, the framework behind it.** Add your own characters, ships, ammo, trinkets and ship pets with pictures and one JSON file, without writing code.

| Paw swipe | Exploding cat food |
|---|---|
| ![Keiko swiping with a paw](media/paw_swipe_in_game.png) | ![A can exploding into a paw print](media/cat_bomb_in_game.png) |

![Animation of the ship cat pouncing](media/keiko_pounce.gif)

## The easy way: point your AI agent at this

You need an AI agent that can work with files and run commands on your PC, such as Claude Code. Give it this message:

> Read AGENTS.md in this repository and follow it to install the Keiko mod in my copy of Ship of Fools: https://github.com/ryanomatic/ship-of-fools-foolpacks

Or, to put your own pet, friend or terrible idea in the game:

> Read AGENTS.md in this repository, then help me make my own Ship of Fools character and ship with it: https://github.com/ryanomatic/ship-of-fools-foolpacks

[AGENTS.md](AGENTS.md) has everything the agent needs: how to install, every setting in a pack, sizes and coordinates for the art, how to test, and the traps we already fell into. It is readable for humans too, and sections 1 and 2 are the manual install steps.

## Installing it yourself

1. Install BepInEx 6 for IL2CPP games (tested with build 794) in the Ship of Fools folder, start the game once, and close it. [AGENTS.md](AGENTS.md), section 2, has the link and the details.
2. [Download the ready-to-install mod](https://github.com/ryanomatic/ship-of-fools-foolpacks/raw/main/download/FoolPacks-Keiko-0.1.0.zip) (about 8 MB) and unzip it into `BepInEx\plugins`, so that you have `BepInEx\plugins\FoolPacks\FoolPacks.dll`.
3. Start the game.

## Good to know

- Made for the Windows Steam version, tested on v1.5.4 with BepInEx 6 (IL2CPP) build 794.
- **Back up your save first.** AGENTS.md says where it is.
- Not tested: online co-op, Linux or Steam Deck, and a full run from start to finish.
- A run in progress on a modded ship needs the mod to continue. Finish it before you uninstall.
- This is a fan project. It is not made or supported by the game's developer or publisher. You need your own copy of the game, and none of its files are in this repository. The screenshots show the game with the mod running.

## License

[MIT](LICENSE) for the code and the original art in this repository. The game and its art, which you can see in the screenshots, belong to their owners.
