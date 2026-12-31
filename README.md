<p align="center"><img src="Alxaal/images/icon.png" width="160" alt="Alxaal with a smirk"></p>

<h1 align="center">Alxaal</h1>

<p align="center"><b>Follow Alxaal outside Echoes of Vana'diel.</b></p>

<p align="center"><i>"Have care! There's no telling what she'll conjure next—so stick to my heels if you want to live!"</i></p>

<p align="center">
  <a href="https://github.com/BeirutaNa1na/Alxaal/releases" title="Total downloads"><img src="https://raw.githubusercontent.com/BeirutaNa1na/Alxaal/badges/downloads.svg" alt=""></a>
  <a href="https://github.com/BeirutaNa1na/Alxaal/releases/latest" title="Downloads of the latest version"><img src="https://raw.githubusercontent.com/BeirutaNa1na/Alxaal/badges/downloads-latest.svg" alt=""></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/BeirutaNa1na/Alxaal?label=License&style=for-the-badge" alt="License"></a>
</p>

A Dalamud plugin for FFXIV that marks where you have to stand in the Ultimates, for your strat and role.

<p align="center"><img src="docs/images/mark.png" width="700" alt="In Dancing Mad: a gold reticle on the floor labelled Your place, with a dashed line leading to it"></p>

**Alxaal only draws: it never moves or presses anything for you.**

## Install

1. In game, type `/xlsettings` and open the **Experimental** tab.
2. Under **Custom Plugin Repositories**, paste this link, press **+**, then save:
   ```
   https://raw.githubusercontent.com/BeirutaNa1na/Alxaal/main/repo.json
   ```
3. Type `/xlplugins`, search for **Alxaal** and install it.
4. Type `/alxaal` to open it.

## Using it

1. Type `/alxaal`. In an Ultimate the window opens on that fight.
2. Pick your **position** (MT, OT, H1, H2, M1, M2, R1, R2). Each job remembers its own.
3. Pick your **strats**: NA or EU sets everything the way Party Finder usually runs it there, and the rows below change single mechanics.

<img src="docs/images/window.png" width="380" alt="The Alxaal window: fight, position, strats and a list of mechanics, each with a Preview button">

### Preview a mechanic

Press **Preview** on a mechanic to see it on a small map. You can pick the debuff or direction you want to see, step through it, and look at any of the eight positions.

<img src="docs/images/preview.png" width="420" alt="The preview of Graven Image 1 for H1: everyone on a map of the arena, with your spot marked in green">

### Follow the marks

In the fight, your spot is marked on the floor:

| Color | Meaning |
| --- | --- |
| Gold | Go there |
| Green | You're there |
| Blue | A teammate's spot at the same moment, in case they took yours |
| Red | You look the wrong way, or move when you must stand still |

In Dancing Mad, a melee also gets a countdown: "Stay 3" means you can keep hitting the boss that long, then it says "Go".

### Party roles

Many strats go by a priority list, so Alxaal has to know who has which position. In those fights a small window opens by itself in the instance while the roles aren't set, and again when someone new joins. Check the list, drag players to swap them, and press **Set roles**. Players can also call theirs in the party chat (`M1`, `H2`, `D3`).

<img src="docs/images/roles.png" width="263" alt="The party roles window: eight players from MT to R2, with the buttons Set roles and Sort by job">

In AsuMech you don't have to set anything: its party always has the same roles.

## Fights

| Fight | Preview | Marks in the fight |
| --- | --- | --- |
| Dancing Mad (Ultimate) | Yes | Yes |
| Futures Rewritten (Ultimate) | Yes | Yes |
| The Omega Protocol (Ultimate) | Yes | Yes |
| Dragonsong's Reprise (Ultimate) | Yes | Yes |
| The Epic of Alexander (Ultimate) | Yes | Yes |
| The Weapon's Refrain (Ultimate) | Yes | Yes |
| The Unending Coil of Bahamut (Ultimate) | Yes | Yes |

The marks also work in [AsuMech](https://github.com/Asunnya/AsuMech)'s practice runs, wherever in the fight a run starts.

## Commands

| Command | What it does |
| --- | --- |
| `/alxaal` | Opens the window |
| `/alxaal marks` | Turns the marks in fights on or off |
| `/alxaal roles` | Opens the party roles window |
| `/alxaal h1` | Sets your own role: `mt`, `ot`, `h1`, `h2`, `m1`, `m2`, `r1` or `r2` |

All of them work in game macros.

## Building

`dotnet build Alxaal.sln -c Debug`, then add `bin\Alxaal\Debug\Alxaal.dll` under **Dev Plugin Locations** in `/xlsettings`.

`Alxaal/Strats` and `Alxaal/Timelines` are copied from XIVA by `Tools/sync_from_xiva.py`. Change a spot there and run the script again.
