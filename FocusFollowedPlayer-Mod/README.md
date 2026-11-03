# FocusFollowedPlayer

Follow one player: hide other players' health bars, focus glow and arrow on the followed player, portal notifications

## Features
- (fill in)

## How to use
- Requires **KydlCore** (installed automatically by the mod manager).
- Build pieces of this mod are in the hammer's **KY-Items** category.

## Configuration
`BepInEx/config/com.kydldev.FocusFollowedPlayer.cfg` (or the in-game config manager):

| Section | Setting | Default | What it does |
|---------|---------|---------|--------------|
| General | EnableAll | true | Switches the whole mod on / off while playing |
| DebugLog | Enable | false | Detailed lines in the BepInEx log for bug reports |
| (one section per functionality) | Enable | true | Switches that one functionality on / off (only when the mod has several; delete this row otherwise) |

Edits to the file are picked up while the game runs.

## Multiplayer
Every player needs the mod (same minor version).

## Bug reports
Turn on `[DebugLog] Enable`, reproduce the problem, and attach `BepInEx/LogOutput.log`.
