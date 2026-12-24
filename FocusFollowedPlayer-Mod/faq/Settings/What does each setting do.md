What does each setting do?

Press **F6** to change them in the game. The names below are the ones in the config file.

**Arrow**

| Setting | Default | What it does |
|---|---|---|
| UseGlowColor | true | ON: the arrow uses the glow color. OFF: it uses Arrow > Color. The glow Intensity setting is applied to the arrow in both cases. |
| Color | FF8000FF | Arrow color when UseGlowColor is false. In the config file: RGBA hex. In the F1 menu: a colour box, a hex box (#RRGGBB) and Red / Green / Blue sliders, synced both ways. |
| MinDistance | 100 | Arrow only shows beyond this distance (m). 25 - 200. |
| Size | 1 | Arrow size. 1 = full (default) size, 0.5 = half size. |
| ArrowSeeThrough | false | ON: only a thin border of the arrow is drawn, the inside is see-through. Color and intensity are unchanged. |
| HeightAboveGround | 3 | Hover height above ground (m) (0 to 30). |
| FollowVertical | true | Tilt the arrow up/down toward the target (e.g. target high in the air or far below). |
| DistanceFromPlayer | 5 | How far from you, toward the target (m) (0 to 50). |

**DebugLog**

| Setting | Default | What it does |
|---|---|---|
| Enable | false | Writes detailed lines about everything the mod does to the BepInEx log (for bug reports). Leave off while playing normally. |

**General**

| Setting | Default | What it does |
|---|---|---|
| Enable Mod | true | Turns the whole mod on/off for you: no health bar hiding, no glow, no arrow, you cannot follow anybody and nobody can follow you (follow requests are answered with 'does not allow being followed'). |
| ShowHealthOfAllPlayers | false | OFF (default): while you follow somebody, the health bars of all OTHER players are hidden. ON: the health bars of all players are shown as usual. |
| FollowedPlayer | empty | Name of the followed player. Empty = nobody followed, nothing hidden. Set it with the Players tab of the KY hub. |
| ToggleKey | F8 | Turn the mod on/off for you (same as EnableMod). |
| TogglePad | LT + LB + X | Gamepad combo: hold LT + LB and press X to turn the mod on/off for you (same as ToggleKey). on a gamepad: hold the first buttons and press the last one (game button names joined with '+', default LT + LB + X). None = no gamepad combo. Controller support has not been tested with a real controller. |
| ForcePublicPosition | true | Ask the followed player (must have this mod) to turn their map position sharing ON. |
| AllowFollowAndShare | true | ON: other players can follow you and turn ON your map position sharing. OFF: nobody can follow you, your map position is never forced. |
| Enable Glow | true | Glowing outline around the followed player. |
| Enable Arrow | true | Arrow pointing to the followed player when far away. |
| Enable Notifications | true | Show a text on the right side of the screen when the followed player takes a portal (needs this mod on their side). |

**Glow**

| Setting | Default | What it does |
|---|---|---|
| Color | 00FFFFFF | Outline color (any). In the config file: RGBA hex, e.g. 00FFFFFF. In the F1 menu: a colour box, a hex box (#RRGGBB) and Red / Green / Blue sliders, synced both ways. |
| Intensity | 0.5 | Brightness multiplier of the glow and arrow (0.1 - 1, default 0.5). |
| WidthPixels | 2 | Outline thickness in screen pixels (0.5 to 12). |
| ThroughWalls | true | Visible through terrain and objects. |
| AllowGlowAtAnyDistance | false | ON: the followed player glows at any distance (ignores MaxDistance and the sync setting). The arrow still uses its own distance. The glow can only be drawn while the player is loaded in your game. |
| MaxDistance | 100 | The glow is only shown up to this distance (m). Further away the arrow takes over. 25 - 200. |
| SyncWithArrow | true | ON: the glow stops exactly where the arrow starts (one shared distance). OFF: glow and arrow each use their own distance. |

**Notifications**

| Setting | Default | What it does |
|---|---|---|
| DistanceFromRightEdge | 30 | Distance of the notification text from the right screen edge, in pixels (0 to 800). |
| HeightOnScreen | 30 | Vertical position of the notification text, in % of the screen height from the top (0 to 100). |
| TextSize | 20 | Notification text size (12 to 40). |
| ShowSeconds | 10 | How long a notification stays on screen (seconds) (3 to 30). |

**Server**

| Setting | Default | What it does |
|---|---|---|
| Active for everyone | true | Server admin setting: turns the whole mod off/on for every player on the server. Only admins can change it; it is only saved on the server. [Synced with Server]. |
