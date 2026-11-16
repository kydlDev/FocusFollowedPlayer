# FocusFollowedPlayer - test coverage (spec 12)

Every requirement, and where it is tested. **Automated** = covered by an automated test that ran green; **Manual** = needs a person
(`FocusFollowedPlayer-Manual` suite or the release checklist); **Gap** = not covered yet. Never mark an untested behaviour as covered.
Update this file with every feature and every new test.

| Feature / requirement | Unit | Integration | TestLab | Manual | Status |
|---|---|---|---|---|---|
| Loads with its exact KydlCore, no errors | - | ManifestTests, ArchitectureRulesTests | startup-clean | - | Automated |
| KY hub tabs (F6): Players, Options, Glow, Arrow, Alerts registered, open / close | - | - | hub-page | hub-look (theme, real keys) | Automated + Manual |
| Feature switches live (Enable mod, each Enable), no stale Players tab | KydlCore.Core FeatureRegistry | - | feature-toggle | - | Automated |
| Player config layout (Enable mod, Enable per section, DebugLog) | - | SettingsTests | (configOverrides) | - | Automated |
| Harmony patch targets still exist in the game | - | PatchTargetsTests | - | - | Automated |
| Alerts tab shows an example notification | - | - | - | hub-look | Manual |
| Health bars of others hidden while following | | | | real 2-player test | Gap |
| Glow outline on the followed player (range, colour, walls) | | | | real 2-player test | Gap |
| Arrow to the followed player (range, size, see-through) | | | | real 2-player test | Gap |
| Follow ping / map position sharing / AllowFollowAndShare | | | | real 2-player test | Gap |
| Portal alert + Players tab portal info | | | | real 2-player test | Gap |
| Old settings file import (`kydldev.FocusFollowedPlayer.cfg`) | | | | | Gap |
| Persistence (relog): FollowedPlayer kept | | | | | Gap |
| Multiplayer (virtual player `peerJoin`) | | | | real 2-player smoke test | Gap |
