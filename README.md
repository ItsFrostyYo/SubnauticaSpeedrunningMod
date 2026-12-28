# Race & BetterRNG

Speedrunning Mod for Subnuatica built for the SNSRModLoader that Includes BetterRNG and Filtered Seeds for Practice and Any% BetterRNG Category, aswell as include Racing to compete versus friends (UCE Legal, Main Leaderboard not Legal)

## [Mod Loader](https://github.com/ItsFrostyYo/SNSRModLoader/releases)
## [Speedrunning Mod Latest Release](https://github.com/ItsFrostyYo/SNSRModLoader/releases)
## Project layout

Build with `./Build.ps1` to produce `dist/SubnauticaSpeedrunningMod.dll` and its update manifest. The solution includes both runtime projects.

- `Plugin/Plugin.cs` holds plugin metadata, version, updater settings, loader and both startup paths. The main project defines `MOD_ENTRY`. The October project defines `MODERN`. September uses the legacy API. The loader embeds both runtimes and loads only the matching one.
- `Shared/Runtime.props` lists sources compiled for both games. `Shared/` contains seed hashing, random streams, timing, overlays and console controls.
- `Set Seed/September2018/` contains the September session and generation hooks for Rulesets 8 and 9.
- `Set Seed/October2025/` separates session and save handling, world generation and October Race v1 rules. Keep the existing stream names and save markers stable.
- `BetterRNG/` contains the shared preset and selection algorithm. Each game project has a `BetterRng.cs` adapter for its native spawn API.
- `October2025/` contains the October menu and timing adapters. The September multiplayer, account and practice features remain confined to that runtime.

## Seed lists

All five lists live in `Set Seed/Seeds/`. September uses 2018Survival.csv, 2018Creative.csv and 2018Hardcore.csv. October uses 2025Survival.csv for both Survival and Hardcore, and 2025Creative.csv for Creative.

## October 2025

The same DLL selects a separate offline runtime on October 2025. Choose **Race > Start a new Singleplayer Race > Survival, Hardcore or Creative**. For BetterRNG, choose **Play > Start a new BetterRNG game**. Survival, Hardcore and Creative use one October preset. Fish school suppression, guaranteed Stalker teeth and two gold within the first six sandstone breaks remain enabled.

- October inherits the September Survival biome boosts, including sandstone at weight 5 in dense Kelp grass and on Kelp cave walls before density scaling. Kelp sand gives each salvage variant weight 0.20. Seaglide and Mobile Vehicle Bay fragments use their native Kelp weights.
- Grassy Plateaus sand gives Laser Cutter crates weight 999. The two Grassy Plateaus wreck loot tables select only Mobile Vehicle Bay and Propulsion Cannon fragments at equal weight 999. The September Hardcore scattered salvage override is disabled.
- Gel Sacks use weight 1 on Mountains grass. Ruby uses weight 1 on the seven Lost River wall types that can spawn it. Both use native weights elsewhere. Moonpool fragments use native weights everywhere.

The pod uses the October race spawn box and the Aurora countdown starts at 46:00. BetterRNG uses fresh random generation and does not draw from a filtered list. Online buttons remain disabled. Practice & Race is an empty options tab. Ordinary Play uses vanilla generation.

October Race v1 uses the October v1 seed streams, with valid lifepod starts inside X -45 to 30 and Z 260 to 310 and a 46-minute Aurora countdown delay. Nickel uses 2.5x its native weight. Kyanite and Gel Sack (JellyPlant) use 1.5x. Limestone weights are 2.00 in SafeShallows_ShellTunnel and 1.20 in SafeShallows_Wall. ShellTunnelHuge and cave walls retain native weights. The native blast follows 25 seconds later. Use the full checker's **October 2025 Race - v1** profile. Replace **Set Seed/Seeds/2025Survival.csv** for Survival and Hardcore or **Set Seed/Seeds/2025Creative.csv** for Creative. Each file contains one seed per line. Rebuild with **Build.ps1** to embed the lists. An empty file disables only its associated modes.

Survival and Hardcore count all loads. Creative excludes only the world streaming wait inside a portal transit. The fixed entrance and exit animations remain timed. Filtered races use a 75% tooth chance on eligible salvage and the same sandstone gold guarantee. Keep the October race rules in sync with the standalone verifier and checker.

## September 2018 account/server rebuild

The mod rebuild stays local on `main`; the server uses `rebuild/cloudflare-accounts`.
Online features automatically use `https://subnautica-race-api.geonautica.workers.dev`.
There are no connection switches or editable server addresses in the mod settings.
Options > Practice & Race contains Steam sign-in, username and sign-out controls.
A Steam launch links the current account; its encrypted session also works when Steam
is later closed. Signing out prevents automatic re-linking until Sign in with Steam
is selected. Steam must be available to link or switch accounts.
Old connection/username configuration keys are removed on startup. Account sessions
remain encrypted in a separate file. The old committed build remains available for
the legacy deployment. See the independent Server repository's `docs/SETUP.md`.
