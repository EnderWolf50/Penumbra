# Penumbra Taiwan API 13 maintenance

## Lineage

- Upstream: <https://github.com/xivdev/Penumbra> (remote `upstream`, default branch `testing`). The fork is EnderWolf50/Penumbra (remote `origin`).
- Base: `ccb5b01290c717b0581ce5c782e9c7554ff27357` ("Api version bump and remove redundant framework thread call", 2025-12-05). No tag; the nearest tag is `1.5.1.8`. At this commit `Penumbra/Penumbra.csproj` uses `Dalamud.NET.Sdk/13.1.0` and `net9.0-windows`, and `Penumbra/Penumbra.json` declares `DalamudApiLevel` 13.
- Evidence: the next upstream commit moving `Dalamud.NET.Sdk` is `3e7511cb348d936736621b9152ae54772e58ef21` ("Update SDK.", 2025-12-17), whose first parent is the base. It moves `Penumbra/Penumbra.csproj` and `Penumbra.CrashHandler` from `Dalamud.NET.Sdk/13.1.0` to `14.0.0` and moves every submodule.
- Step backs: none. Every signature the base and its submodules use matches the Taiwan `ffxiv_dx11.exe` exactly once (see Build and package).
- Submodules at the base: `OtterGui` `a63f6735cf4bed4f7502a022a10378607082b770`, `Penumbra.Api` `3d6cee1a11922ccd426f36060fd026bc1a698adf`, `Penumbra.String` `c8611a0c546b6b2ec29214ab319fc2c38fe74793`, `Penumbra.GameData` `d889f9ef918514a46049725052d378b441915b00` (now replaced, see Changes).
- Other remotes compared: `reference`, cycleapple/Penumbra branches `api13-tw-1.5.1` (merge base with upstream `be8987a451f06c80dfd296d5f669cec6bd2816f9`, tag `1.5.1.1`, tip `3b7107b2c53e0bac62b9806f947d3f6c763933e0`), `api13-tw` and `api13-tw-shader-experiment` (the same Taiwan patches on a 1.5.0 base), and cycleapple/Penumbra.GameData branch `api13-tw-1.5.1` (`898fa35ff49dbfaacdf86cfd10fcf9881846c748`).

## Changes

- `.gitmodules`, `Penumbra.GameData`: the submodule points at EnderWolf50/Penumbra.GameData branch `api13`, commit `36e41eed2ddc3b7e3a543d81a8f023f389b81c1a`, which is the base pin `d889f9e` plus two Taiwan-only commits shared with Glamourer. `6eb2c364ab8dca414092c50a47671556136f56c1` accepts single-part Taiwan character and retainer names (up to six letters, digits or middle dots) when the client language is `TraditionalChinese`; upstream's validation requires a forename and surname, so every Taiwan player identifier was invalid and individual collection assignments never matched Taiwan players. `36e41eed2ddc3b7e3a543d81a8f023f389b81c1a` admits Taiwan public worlds (`World.UserType` 151, row 4028 and up) to the world dictionary on the Taiwan client and raises only the Taiwan `Worlds` DataShare version from 9 to 10; upstream's filter drops them, so world validation also rejected Taiwan players.
- `Penumbra/Interop/Hooks/PostProcessing/ShaderReplacementFixer.cs`: on the Taiwan client a material counts as using a modded shader package only when that package's file name is a rooted (local) path. The Taiwan client loads built-in shader packages through handles other than the renderer's default handle, so the pointer comparison alone counts vanilla materials as modded and the fixer swaps renderer references without any mod. Ported from cycleapple/Penumbra `6b4b863`, which replaced that fork's earlier workarounds for a login crash in `ffxiv_dx11.exe` (`0c81ef3` and `f729f73`, both reverted by it). Gated on `ClientLanguage.TraditionalChinese`; other clients keep the upstream check.
- `Penumbra/Services/ValidityChecker.cs`: `https://raw.githubusercontent.com/EnderWolf50/DalamudPlugins/main/repo.json` counts as a valid source repository. A Release build installed from any other unofficial repository shows only a warning in place of the main window, and the official repository no longer serves API 13. Mirrors cycleapple/Penumbra `dd6d8ee`, which trusts its own Taiwan registry.
- `Penumbra/Penumbra.csproj`, `Penumbra/packages.lock.json`: `Use_DalamudPackager` is true for the plugin project, so the build writes `Penumbra/bin/Release/Penumbra/latest.zip` for the registry pipeline. Upstream disables it and zips `Penumbra/bin/Release` in its release workflow; the zip holds the same files. The lock file gains `DalamudPackager` 13.1.0, and its `penumbra.gamedata` entry now names the `Penumbra.Api` 5.13.0 the pinned submodule declares.
- Traditional Chinese (Taiwan) interface: `Penumbra/Loc.cs` (from the home repo's `scripts/zh_tw/template/Loc.cs`) loads the embedded catalog `Penumbra/Localization/zh-TW.json` (`EmbeddedResource` in `Penumbra/Penumbra.csproj`) and translates only while Dalamud's `UiLanguage` is `tw`, so English stays available. `Penumbra.cs` calls `Loc.Init` first in the constructor and `Loc.Dispose` on dispose. This step covers P0 and P1 outside the advanced editing window: chat command help and replies, notifications, the main window's Mods, Collections, Changed Items, Effective Changes and Settings tabs, the tutorial, the import popup and the problem window; `docs/zh-TW-inventory.tsv` records every string. Literals are wrapped in `Loc.T`/`Loc.F`; `const` strings used as values became `static readonly` (`TutorialService` collection names and redraw modifiers, `IndividualAssignmentUi` tooltips, `ImportPopup.WindowLabel`, `UiHelpers.SupportInfoButtonText`) or locals. Hardcoded: the manifest `Punchline` and `Description` in `Penumbra/Penumbra.json`. Left English: `u8` literals whose consumer takes only `ReadOnlySpan<byte>` (every tab label through OtterGui's `ITab.Label`, sort-mode names, `ChangedItemMode` names, the migration section), `CollectionType.ToName` (also parsed as a `/penumbra collection` argument), changed-item category names (matched by the `s:` filter), strings drawn inside the submodules, and the deferred P1 rows (advanced editing window, texture and model import/export messages, On-Screen resource tree, Resource Logger) and all P2 rows (changelog, debug tab, IPC tester).

Reference changes not ported:

- Interface translation: `8c03e73` (Traditional Chinese interface strings across `Penumbra/UI`).
- Version, repository and packaging metadata: the `AssemblyVersion`, `RepoUrl` and `Changelog` edits in every reference commit, and the `regression-tests` project of `3b7107b`.
- Workarounds this Taiwan Dalamud does not need: `4ce8af7` and the GameData language commits behind `5847c9a`, `e15b9bc`, `27f1746`, `8114946`, `22264f1` and `007dcda` (`GetSafeExcelSheet`, falling back to Lumina language 8 on `UnsupportedLanguageException`). This machine's Taiwan `Dalamud.dll` maps `ClientLanguage.TraditionalChinese` (7) through `ToLumina` to Lumina `TraditionalChinese` (8), so client-language sheet reads already load. `ccb5084` excludes `SomeParasolAnimation.cs` because its signature had no match then; the same signature now matches the Taiwan executable once, so excluding it would remove the hook.
- Already in the base: `9ae14c3` (upstream reads `CharacterBase.PerSlotStagingArea` through ClientStructs), `165fd96` (upstream `12a218b` already rejects empty resource paths; the reference commit only changes whitespace on this line), and GameData `898fa35` (upstream's `EquipSlot.ChestLegs` already covers equipment category 23).
- Behaviour changes and backports: `747e6f9` (read-only V4 mod compatibility), `5c90622` (SharpCompress 0.48.0), `86ef627` (non-solid PMP archive import with `ArchiveUtility`).
- GameData actor commits `0f3ceb5` and `34382a2` (live-object and stored-identifier bypasses of name and world validation): the shared `api13` GameData branch fixes the same failure inside the validation itself.

Checked and left unchanged:

- `Penumbra.GameData/DataContainers/DictJobGroup.cs` reads `ClassJob` in English, which throws `UnsupportedLanguageException` on the Taiwan client (its `ClassJob` sheet has only `TraditionalChinese`). Penumbra never resolves `DictJobGroup`; only the GameData debug drawer `DictJobGroupDrawer` uses it, and nothing in Penumbra resolves that drawer.
- `Penumbra/Collections/Manager/IndividualCollections.Files.cs` calls the static `ActorIdentifierFactory.VerifyPlayerName` only to migrate the pre-identifier configuration format.

## Build and package

`$DALAMUD_HOME` (machine-local environment variable) points at the Taiwan Dalamud API 13 injector directory. The commands pass it explicitly as `DalamudLibPath`. Initialize submodules first:

```bash
git -c url.https://github.com/.insteadOf=git@github.com: submodule update --init --recursive
dotnet restore Penumbra/Penumbra.csproj --locked-mode "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
dotnet build Penumbra/Penumbra.csproj -c Release --no-restore "-p:DalamudLibPath=$DALAMUD_HOME/" --nologo
```

Last verified build: 2026-11-27, commit `c51316a32eb5b595c163d6f871cd52fa343a16ee`. The commit adding this record and `AGENTS.md` on top changes no source, so the source is identical to that commit.

- `DalamudApiLevel`: 13.
- `AssemblyVersion`: 9.0.0.1, from `Penumbra/Penumbra.csproj` and `Penumbra/Penumbra.json`. Upstream's release workflow overrides it with the tag name; this branch does not.
- Package: `Penumbra/bin/Release/Penumbra/latest.zip`.
- `latest.zip` SHA-256: `cc27f7232c3b1eaf7e5495bc345835ed2c03d960c9139333cb8f88db331e1fdd`.

Signature scan (`python scripts/sigscan.py Penumbra` in the home repo) against the Taiwan `ffxiv_dx11.exe` (`ffxivgame.ver` 2026.11.05.0000.0000): 99 patterns. The 94 in `Penumbra.GameData/Signatures.cs` match once each. The 5 in `Penumbra/Interop/PathResolving/MetaState.cs` sit in comments only; 3 of them have no match and 1 has two.

## Runtime verification

Confirmed in game: none.

Pending in the Taiwan client:

- Penumbra loads without hook errors in `/xllog`, and the main window shows the tabs, not the source-repository warning, when installed from the EnderWolf50 registry.
- Mods apply to the local player and others: textures, models, materials, metadata (EQP, EQDP, EST, GMP, RSP), animations, sounds and VFX.
- Skin, iris, hair-mask and character shader-package mods render, and logging in with no mods does not crash.
- Individual collection assignments for Taiwan players (by current target, by name and world, and after a reload) and the "Your Character" assignment.
- Glamourer, Customize+ and LoporritSync reach Penumbra over IPC.
- Fixed memory layouts the plugin defines itself, outside ClientStructs, which no scan covers: `Penumbra/Interop/Structs/*.cs`, the `VolatileOffsets` reads in `Penumbra/Interop/Hooks/Animation/ApricotListenerSoundPlay.cs`, `SomePapLoad.cs` and `Penumbra/Interop/Hooks/Meta/UpdateModel.cs`, the `Human` virtual-table indices 4, 58, 59, 64 and 101, and the `0xE8`/`0x24` offsets in `ShaderReplacementFixer.GetMaterialResourceHandle`. Between the reference fork's merge base `be8987a` and this base only `Penumbra/Interop/Structs/StructExtensions.cs` changed: `ResolveKdbPathAsByteString` calls ClientStructs' `ResolveKdbPath` instead of reading `CharacterBase` virtual-table index 80. No record says how the reference fork's build behaves with these layouts on the Taiwan client.
- Traditional Chinese interface: with Dalamud's language set to `tw` (`/xlsettings`, Language), `/penumbra help` prints the command help in Chinese, the main window's Mods, Collections and Settings tabs show Chinese labels and tooltips (tab names stay English), and notifications such as creating or deleting a collection appear in Chinese; after switching Dalamud to English, the same places show the original English.

## Rebase policy

Do not fast-forward `api13` across the API 14 transition `3e7511c`; the base is its first parent, so no newer upstream revision stays on API 13. Review and cherry-pick later upstream fixes individually, only once their API 13 compatibility and their signatures on the Taiwan executable are shown. A GameData fix goes on the shared EnderWolf50/Penumbra.GameData `api13` branch as a new commit, and Penumbra and Glamourer move to the same pin. Keep the base above when rebuilding or distributing this branch.
