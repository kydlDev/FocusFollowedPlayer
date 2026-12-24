# FocusFollowedPlayer

Follow one player: the health bars of everybody else are hidden, the followed player glows, an arrow shows the way when they are far off, and you get a message when they take a portal.

## How to use
Press **F6**, pick FocusFollowedPlayer and press **Follow** next to a player on the **Players** tab. **F8** switches the mod on and off (gamepad: LT + LB + X, not tested with a real controller yet).

## Features
- **Focus:** only the health bar of the player you follow stays. You can show all of them again.
- **Glow** in your colour, width and strength, through walls if you like, up to 100 m.
- **Arrow** beyond that distance, tilting up and down toward the player.
- **Portal messages:** which portal the followed player took. It also shows on the Players tab until you take one with the same name.
- **Map position:** the followed player's position is shared while you follow, and goes back to how it was about 20 seconds after you stop.
- **Your choice:** turn off **AllowFollowAndShare** and nobody can follow you or force your map position.

## Settings
All in F6, or in `BepInEx/config/com.kydldev.FocusFollowedPlayer.cfg`. Changes apply at once.

| Tab | What you find there |
|---|---|
| Options | Enable Mod, ShowHealthOfAllPlayers, the key and button, map position sharing, privacy |
| Glow | Colour, intensity, width, through walls, distance |
| Arrow | Colour, size, distance, height, see-through |
| Alerts | Place, size and time of the portal message, with an example on the screen |

SyncWithArrow keeps one distance for both: the arrow starts where the glow ends. An admin can switch the mod off for everybody with **Active for everyone**.

The FAQ on the mod page explains every setting and answers the how-to and troubleshooting questions.

## Multiplayer
Every player and the server need the mod and KydlCore, in exactly the same version.

---

![KydlDev](https://raw.githubusercontent.com/kydlDev/.github/main/branding/KydlDev-banner-960x240.png)

## Get help and stay in touch
Questions, bug reports, ideas or mod requests? Come say hi in the **KydlDev Discord**: **https://discord.gg/tX2CcTNC4W**
Everyone is welcome, and it is the quickest way to reach me. Source code and issues: https://github.com/kydlDev
