# Penumbra Taiwan API 13 branch

`api13` keeps xivdev/Penumbra at its last Dalamud API 13 revision for the Taiwan client (game 7.3), plus the changes in `docs/TW_API13_CHANGES.md`. Read that record before changing this branch.

## Invariants

- `Penumbra.GameData` tracks branch `api13` of EnderWolf50/Penumbra.GameData, which Glamourer pins too. Penumbra, Glamourer and Customize+ share GameData's DataShare caches (the Taiwan world list among them), and whichever plugin loads first serves its copy to the others, so a GameData fix lands on that shared branch and every plugin moves to the same commit.
- Leave `Penumbra.Api` and the IPC surface unchanged: Glamourer, Customize+ and LoporritSync call it.
- A Taiwan-only change is gated on `ClientLanguage.TraditionalChinese`, so other clients keep upstream behaviour.
