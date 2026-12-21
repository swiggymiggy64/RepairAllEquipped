# Repair All Equipped

A client mod for SPT (Single Player Tarkov) that adds a **REPAIR ALL** button to
the character screen. One click repairs everything you have equipped, so you
don't have to visit the trader repair screen one item at a time.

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

- SPT 4.1.x

## Installation

1. Download `RepairAllEquipped-1.1.0.zip`.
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

If the button doesn't fit your screen, use these settings to move or resize it.

| Setting             | Default | What it does                                                                       |
| ------------------- | ------- | ---------------------------------------------------------------------------------- |
| Left offset         | 20      | Distance from the left edge of the weight/health bar.                              |
| Gap above stats bar | 15      | Space between the weight/health bar and the controls.                              |
| Repair button width | 150     | Width of the REPAIR ALL button.                                                    |
| Kits box width      | 100     | Width of the KITS box.                                                             |
| Trader list width   | 200     | Width of the trader drop-down.                                                     |
| Button height       | 40      | Height of the button, the KITS box and the drop-down.                              |
| Text size           | 20      | Font size of the button and list text. It shrinks further if the text doesn't fit. |

## Troubleshooting

If a repair fails or the button doesn't appear, look in `BepInEx\LogOutput.log`
for lines mentioning Repair All.

## Building from source

You need the .NET SDK. The project references DLLs from your SPT install, so
tell the build where SPT is:

```
dotnet build -c Release -p:SptDir="C:\path\to\SPT\"
```

The path must end with a backslash. A Release build copies
`RepairAllEquipped.dll` into `BepInEx\plugins\RepairAllEquipped\` in that SPT
install.
