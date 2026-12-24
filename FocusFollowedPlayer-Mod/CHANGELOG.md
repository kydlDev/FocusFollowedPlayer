# Changelog

## 2.0.3

### New
- **Play it in your language:** every text, the settings page included, can be translated. Copy `config/FocusFollowedPlayer/translation/English.json` to `German.json`, `French.json` and so on and translate the right-hand side of each line.

### Changed
- Needs KydlCore 1.3.0 or newer. It now does the start-up, the F6 page and the settings for every KydlDev mod; nothing changes while you play.
- The glow around the followed player is drawn by KydlCore now. Colour, width, strength and "through walls" work as before.
- The portal message uses the font and the colours of the KY menus and grows with the height of the screen.
- A little less work per frame while the arrow is hidden.
- README: much shorter.

### Testing
- Unit tests: 42 (1 of them check a rule with random values, FsCheck)
- Integration tests: 66
- Coverage of the testable code: 100%. Mutation testing (Stryker): 91.7% of the changes to the code are noticed by the tests, in every file at least 85%
- Benchmarks: 6, all inside their time limits
- TestLab tests: 7 in the suite, run 3 times in a row in the game on this build, all passed
- Visual tests: 1 (the F6 pages)

## 2.0.2

### New
- Gamepad support
  - Hold LT + LB and press X to switch the mod on / off for you (`[General] TogglePad`, changeable, `None` = off).
  - Controller support is offered, but it has not been tested with a real controller yet (only with simulated button presses in the test lab).

### Changed
- The BepInExPack dependency is now 5.4.2360 (the latest on Hexium), the same as KydlCore.
- Needs KydlCore 1.2.0 or newer. The version check when joining a server and the server admin setting "Active for everyone" now go through KydlCore.
- Debug log (`[DebugLog] Enable`): shows the values behind every step (target, distances, materials, messages), and every error names its exception; per-frame lines are throttled, so the log stays readable and the game does not slow down.

### Fixed
- The README now shows the right version (2.0.2) and the right BepInEx requirement.

### Docs
- FAQ files (multiplayer, troubleshooting, how-to, gamepad); the README is shorter and lists the gamepad setting.

### Testing
- Unit tests: 36 passed.
- Integration tests: 49 passed.
- Property-based tests (FsCheck, included in the unit tests above): 3 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 97.6% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 3.
- Static analysis (SonarQube): no Medium or High issues.
- TestLab tests (in game with DrakesTestLab): the full suite of 4 tests per run, run 3 times in a row on the release build, all green (the release requirement).
- Visual tests: 0 (the mod has no icons or 3D views of its own to check).

## 2.0.1

- Changed: the menus of this mod take their text sizes, text colours and font from KydlCore. Needs KydlCore 1.1.1 or newer.
- Changed: all the **Enable** switches are now together in `[General]` and have new names: `Enable Mod` (was `EnableAll`) and `Enable Glow`, `Enable Arrow`, `Enable Notifications` (each was `Enable` in its own section). The values you had set are taken over; the old entries are removed from your config file.
- Changed: `Enable Mod` is now the first setting of `[General]`, in the F1 menu and in the F6 hub (your value is taken over).
- Changed: the server admin switch `[Server] Enable` is now `[Server] Active for everyone` (the value is taken over).
- New: in the F1 menu the `Glow` and `Arrow` colours show a colour box, a hex box (`#RRGGBB`) and Red / Green / Blue sliders that follow each other.

### Testing
- Unit tests: 36 passed. Integration tests: 39 passed.
- Property-based tests (FsCheck, included in the unit tests above): 4 property checks with generated inputs.
- Coverage of the testable code: 100%. Mutation testing (Stryker): 100% of the mutants are caught by the tests.
- Performance benchmarks (BenchmarkDotNet): 3.
- Static analysis (SonarQube): no Medium or High issues.
- In game with DrakesTestLab: the full suite of 3 tests per run, run 3 times in a row on the release build, all green (the release requirement).

## 2.0.0

- Tested in game with the full TestLab suite (3 tests): 3 green runs in a row on 2026-11-05, plus the ecosystem run with all 12 KydlDev mods loaded together.
- Internal port to the KydlDev spec (new folder layout, four features - Follow, Glow, Arrow, Notifications - in the KydlCore FeatureRegistry, TestLab suite). Following, glow, arrow and portal alerts work as before. Checked in game on 2026-11-04 (clean start and quit with all mods loaded, no errors from this mod).
- **Requires KydlCore.** The window look, the input lock and the KY hub come from the KydlCore mod, which has to be installed (the mod manager adds it).
- **Menu moved to the KY hub (F6)**: tabs *Players*, *Options*, *Glow*, *Arrow* and *Alerts* in the KY hub. The mod has no menu key or window of its own any more. Changes are applied and saved at once (live); the old *Revert changes* button is gone. The *Alerts* tab still shows an example notification while it is open.
- **New settings file** `com.kydldev.FocusFollowedPlayer.cfg`: your values from `kydldev.FocusFollowedPlayer.cfg` are taken over on the first start.
- **One switch per part**: `[General] Enabled` is now `[General] EnableAll`; new `[Glow] Enable`, `[Arrow] Enable` and `[Notifications] Enable` (the old `Enabled` / `PortalEnabled` keys keep their value). A part works only while EnableAll and its own switch are on. `[Server] ModEnabled` is now `[Server] Enable`, `[Logging] Verbose` is now `[DebugLog] Enable`, `[Hotkeys] Toggle` is now `[General] ToggleKey`, and `[Privacy] AllowFollowAndShare`, `[Arrow] ForcePublicPosition` moved to `[General]`; `[Range] SyncActivationPoint` is now `[Glow] SyncWithArrow`. The menu key setting is gone (F6 is the KY hub).
- Everybody still needs the mod, now with the exact same version (`EveryoneMustHaveMod`, Patch level; was Minor).

## 1.0.0

Initial release.

- Follow one player from the in-game menu (F6).
- Other players' health bars are hidden while you follow someone.
- Glowing outline on the followed player.
- Direction arrow when the followed player is far away.
- Shared glow/arrow distance option.
- Portal notifications for the followed player.
- Map position sharing request for the followed player.
- Privacy switch and server admin switch.
- Menu with live preview and revert. The window is 70 % of the screen height; the mouse wheel scrolls the menu and does not zoom the game while it is open.
- Map position sharing that a follow request turned on is turned off again when nobody follows any more.
- Config file options and optional verbose logging.
