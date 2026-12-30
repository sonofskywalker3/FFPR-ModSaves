# Mod Saves for the FINAL FANTASY Pixel Remasters

Mods that add items, maps, monsters or jobs can leave saves your unmodded game cannot load, and
the bestiary and settings are shared across every slot. On the Xbox app version (Microsoft Store
and PC Game Pass) it is worse: saves sync to the cloud, so a modded save can turn up on your Xbox
console.

Mod Saves gives modded play its own set of saves: its own slots, bestiary and settings. The first time you start the game with it,
it copies your own saves into that set, so you can go on from where you are. Your normal saves stay exactly as they were, and the
game simply does not see them while the plugin is installed. Remove the plugin and your normal saves are back; the modded set
stays stored, ready for the next time.

Written for all six games (I-VI), which share one engine; so far tested on FINAL FANTASY (I) and II, in the Xbox app version. III to VI have not been tried.

| Version of the game | How it works | Status |
| --- | --- | --- |
| Xbox app (Microsoft Store, PC Game Pass) | Every cloud-save container gets the save set's name in front (`Slot1` is stored as `ModSlot1`, `System` as `ModSystem`), and the game is shown only that set's containers. The console's unmodded game opens its containers by their own names, so it never sees the modded ones. | Tested on FINAL FANTASY and FINAL FANTASY II 1.2.1.0: the load screen shows the modded list, and modded saves are stored apart. Checked once on an Xbox console, with 0.1.0 and FINAL FANTASY: it showed only the normal save |
| Steam | The save folder gets the save set's name as a subfolder. | **Untested, the copy of your saves too.** The game might even close at the start with a message from Mod Saves. Back up your saves first. A report is very welcome (see below) |

## Installing

1. Install [BepInEx 6.0.0-pre.2](https://github.com/BepInEx/BepInEx/releases/tag/v6.0.0-pre.2)
   (`BepInEx-Unity.IL2CPP-win-x64`) into the game's folder, the same build Magicite uses, and start
   the game once.
   - Steam: `steamapps\common\FINAL FANTASY PR` (and so on for each game).
   - Xbox app: `C:\XboxGames\FINAL FANTASY\Content` (and so on), or wherever the Xbox app installed it.
2. Copy `ModSaves.dll` into the game's `BepInEx\plugins` folder.
3. Start the game while you are online. The load screen shows copies of your own saves: that is your new, separate save set. Once
   you can move your party, the game tells you what was copied.

To go back to your normal saves, delete `ModSaves.dll` (or set `SaveSet` to nothing, below). Careful: with other mods still
installed, modded play then saves into your own saves again.

## The copy of your own saves

- It copies every file, the quick save, the autosave, your settings, your bestiary and your achievement progress. So far it
  has only run with test saves, and never with achievement progress. I haven't seen it write `Done` or `No` into a real
  settings file afterwards either.
- Your own saves are only read. A save that is already in the modded list is never replaced.
- By itself it copies only into a list without saves. If you played with 0.1.0, your list stays as it is, and the game tells you.
- Whatever was not copied, the game tells you.
- On the Xbox app, start online the first time, and on one PC at a time. Mod Saves waits when Windows is offline, but it
  cannot tell when only the Xbox service is down. A real start without internet has not been tried yet.

## When something is wrong

If Mod Saves cannot keep your saves apart, it closes the game before anything is saved. A message says what happened, what to do,
and how to play without it. This can happen after an update of the game, or when the settings file cannot be read. With any other
mistake in the settings your modded saves are still kept apart, nothing is copied, and the game shows the line to correct.

**What it cannot do:** warn you when it never starts. If BepInEx starts your other mods but not Mod Saves (Windows blocked the
file, or it is damaged), none of its code runs, and modded play saves into your own saves. The same goes for another mod that
removes every mod's patches (I know of none that does), and for a game update that makes the game save in a whole new way. After an update, look at the load screen: if you see your own list and not the modded one, do not save.

## Settings

`BepInEx\config\sonofskywalker3.ffpr.modsaves.cfg`, written on the first start:

| Setting | Default | What it does |
| --- | --- | --- |
| `SaveSet` | `Mod` | The save set's name. Use a different name for each mod setup to keep several sets apart, for example `Rando` for a randomizer and `Mod` for everything else. Letters and digits only, and not the start of one of the game's own names (`S`, `Slot`, `Sys` are refused; the plugin then uses `Mod` and tells you). Empty turns Mod Saves off on purpose: modded play uses your normal saves, and the title screen reminds you at each start. |
| `CopyOwnSaves` | `Auto` | `Auto`: copy your own saves once, if the modded list has no saves yet. `Yes`: copy them at the next start into the places that are still empty. `No`: do not copy. The plugin writes `Done` when everything is copied. |

For one start only, the command-line option `-modsaves-saveset <name>` overrides `SaveSet` without changing the file (used by test runs).

## Steam players: please report

I only have the Xbox app version, so the Steam side has not been tried. To check it: install the
plugin, start the game, and look at the load screen. If it shows copies of your own saves, save once, quit, and look in
your save folder (`Documents\My Games\FINAL FANTASY PR\Steam\<number>\` for FF1) for a new `Mod`
folder holding the copies and the new save. Then let me know in an issue, with which game, whether it worked, and
`BepInEx\LogOutput.log` if it did not.

## Building

Needs the .NET SDK and an Xbox app copy of any of the games with BepInEx run once in it (the build
references its generated `BepInEx\interop` assemblies, including the Xbox runtime's):

```
dotnet build src/ModSaves -c Release -p:GameDir="C:\XboxGames\FINAL FANTASY\Content"
dotnet test tests/ModSaves.Tests
```

## Credits

- The Steam method, adding a folder to the path `SaveSlotManager.GetSavePath` returns, follows
  Silvris's [FFPR-SaveIsolation](https://github.com/Silvris/FFPR-SaveIsolation) showcase. That
  repository has no licence, so this is a separate implementation rather than a fork; I'd gladly
  have built on it directly.
- [BepInEx](https://github.com/BepInEx/BepInEx), [Il2CppInterop](https://github.com/BepInEx/Il2CppInterop)
  and [Harmony](https://github.com/pardeike/Harmony), which every Pixel Remaster plugin stands on.

## AI disclosure

I design and test this, and the code is written with Claude Code (Anthropic) under my direction and checked with automated
runs and my own playtesting. I believe something created with AI is better than nothing, but please support creators doing the
real work of lovingly creating mods by hand, which is something I don't have the time or skill to do.

Mod Saves contains no artwork and no game content.

## Licence

MIT, see [LICENSE](LICENSE). Not affiliated with or endorsed by Square Enix.
