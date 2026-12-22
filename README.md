# Repair All Equipped

A client mod for SPT (Single Player Tarkov) that adds a **REPAIR ALL** button to
the character screen. One click repairs everything you have equipped, so you
don't have to visit the trader repair screen one item at a time.

## Versions

SPT 5.0 changed how client mods work, so there is a separate version of the mod
for each SPT version. Download the one that matches your SPT install.

| Your SPT version | Mod version | Branch                                                                       |
| ---------------- | ----------- | ---------------------------------------------------------------------------- |
| 5.0.x            | 2.x         | [`main`](https://github.com/swiggymiggy64/RepairAllEquipped/tree/main)       |
| 4.1.x            | 1.x         | [`spt-4.1`](https://github.com/swiggymiggy64/RepairAllEquipped/tree/spt-4.1) |

New features and fixes may come to both, under different version numbers: the
release notes say which 1.x release matches which 2.x release.

The 4.1 version is kept for players who haven't moved to SPT 5.0 yet.

## Features

- **One button for all your gear.** Repairs every damaged item in your equipment
  slots: weapons, armour, helmets and plate carriers. Plate carriers are
  repaired through their plates.
- **Pick your trader.** A drop-down next to the button picks who does the
  repairs. Until you pick one, the first trader in the list is used. If your
  trader can't repair an item, the cheapest trader that can is used for it
  instead.
- **Repair with kits.** Tick the **KITS** box next to the button to use the
  repair kits in your stash first. The trader repairs anything kits can't. Hover
  over the box to see how many points your kits have left, or over REPAIR ALL
  to see what it will do with your current settings. See
  [Repair kits](#repair-kits) below.
- **Same prices as the game.** Repairs go through the game's own repair system,
  so costs and results match the trader repair screen.
- **Confirmation or one-click.** By default you see a list of what will be
  repaired, by which trader or kit and at what price, before you pay. Turn this off for
  instant one-click repairs.
- **Put it where it fits.** Hold **Left Alt** on the character screen and drag
  the handle that appears to move the controls. Lay them out in one row, two
  rows or a column, and hide the trader list or the KITS label to save room.
  Handy with mods that change the character screen, such as Live Gear Preview.
- **Safety checks.** The mod stops if you don't have enough roubles in your
  stash. It also tells you when nothing needs repairing or an item couldn't be
  repaired.

Only items in your equipment slots are repaired. Items inside your backpack, rig
or stash are not.

## Repair kits

With the **KITS** box ticked:

- Kits come from your stash, including containers inside it, the same as on the
  game's repair screen. Locked kits are never used, so lock any kit you want to
  keep.
- Each item is repaired with **one kit**: the emptiest kit that has enough points
  to repair it fully. Half-used kits get used up first, which saves stash space.
- Kit repairs need the same hideout upgrades as on the game's repair screen.
  Items your kits can't repair yet go to the trader.
- The confirmation lists kit repairs (in points) and trader repairs (in roubles)
  separately, plus the points left in each kit used.

When no single kit has enough points for an item, the **When no kit has enough
points** setting decides what happens. Every repair takes a little off an item's
max durability, however much it repairs, so two repairs on one item wear it
twice.

| Choice                            | What happens                                                                 |
| --------------------------------- | ---------------------------------------------------------------------------- |
| Trader repairs the whole item     | The default. One repair, and your kits are kept for other items.             |
| Kit repairs part, trader finishes | The fullest kit repairs as much as it can, then the trader repairs the rest. |
| Kit repairs part, leave the rest  | The fullest kit repairs as much as it can. No roubles are spent.             |

Either way, the confirmation (or a popup, with one-click repairs) tells you
before anything is repaired.

An item never uses more than one kit in a single repair. SPT's server only
counts the first kit's points in that case but still drains all of them.

## Requirements

- SPT 5.0.x. For SPT 4.1.x, use the [4.1 version](#versions).

## Installation

1. Download the latest 2.x release zip, for example
   `RepairAllEquipped-2.0.0.zip`.
2. Extract it into your SPT folder (the one with `EscapeFromTarkov.exe`). This
   puts `RepairAllEquipped.dll` in `BepInEx\plugins\RepairAllEquipped\`.
3. Start the game. The button appears on the character screen, just above the
   weight/health bar.

## Settings

Press **F12** in game to open the BepInEx configuration menu, then find **Repair
All Equipped**.

### 1. Repair

| Setting                                           | Default  | What it does                                                                                                                    |
| ------------------------------------------------- | -------- | ------------------------------------------------------------------------------------------------------------------------------- |
| Trader                                            | (blank)  | Who repairs your gear. Blank means the first trader in the list. Easiest to change with the drop-down next to the button.      |
| Confirm before repairing (off for one-click repair) | On     | **On:** shows what will be repaired, by which trader or kit, and the cost in roubles and kit points, and waits for you to confirm. **Off:** repairs straight away. |
| Use repair kits                                   | Off      | Repair with the kits in your stash first. Easiest to change with the **KITS** box next to the button.                          |
| When no kit has enough points                     | Trader repairs the whole item | What to do when no single kit can repair an item fully. See [Repair kits](#repair-kits).                     |

### 2. Layout

If the controls don't fit your screen, or another mod puts something in the
same place, use these settings to move or rearrange them.

**To move the controls,** hold **Left Alt** on the character screen. A handle
appears at the left of the controls: drag it to where you want them. The new
position is saved to the two position settings below. To put them back, reset
those two settings in F12.

| Setting             | Default   | What it does                                                                                                      |
| ------------------- | --------- | ----------------------------------------------------------------------------------------------------------------- |
| Arrangement         | One row   | **One row:** side by side. **Two rows:** REPAIR ALL and KITS on top, the trader list underneath. **Column:** stacked, all as wide as the widest one. |
| Show trader list    | On        | Off hides the trader drop-down. Pick the trader with the **Trader** setting in 1. Repair instead.               |
| Show KITS label     | On        | Off shows only the tick box, which takes less room. Hover over it to see what it does.                           |
| Move key            | Left Alt  | Hold it to show the handle for moving the controls.                                                               |
| Horizontal position | 20        | Distance from the left edge of the weight/health bar. Negative values move the controls left. From −1000 to 1000. |
| Vertical position   | 15        | Height above the weight/health bar. Negative values move the controls down. From −1000 to 1000.                   |
| Repair button width | 150       | Width of the REPAIR ALL button.                                                                                   |
| Kits box width      | 100       | Width of the KITS box when its label is shown.                                                                    |
| Trader list width   | 200       | Width of the trader drop-down.                                                                                    |
| Button height       | 40        | Height of the button, the KITS box and the drop-down.                                                             |
| Text size           | 20        | Font size of the button and list text. It shrinks further if the text doesn't fit.                                |

Updating from 1.1.0 or earlier: the old **Left offset** and **Gap above stats
bar** settings are now **Horizontal position** and **Vertical position**. Any
values you set are carried over.

## Troubleshooting

If a repair fails or the button doesn't appear, look in `BepInEx\LogOutput.log`
for lines mentioning Repair All.

## Building from source

You need the .NET 10 SDK and an SPT 5.0 install. The project references DLLs
from that install, including the game assemblies BepInEx generates in
`BepInEx\interop` the first time the game starts. Start the game once before
building, then tell the build where SPT is:

```
dotnet build -c Release "-p:SptDir=C:\path\to\SPT"
```

A Release build copies `RepairAllEquipped.dll` into
`BepInEx\plugins\RepairAllEquipped\` in that SPT install. To build the 4.1
version, check out the `spt-4.1` branch and follow its README.
