# Skill Tree Remaster — Game_DHN

## Scenes and versions
- Unity Editor: `6000.3.2f1`
- Unity VCS branch: `/main/NhanhCuaTao_1/NhanhTestCLI`
- Installed: `Assets/Scenes/Nhan/MAP.unity` and `Assets/Scenes/Nhan/SANH.unity`
- Root object: `SkillTreePanelNew/SkinRemaster_2026`
- Three tabs: Nguyên tố (16), Chiến đấu (8), Sinh tồn (8) — 32 original skill IDs.

## Assets
- `Assets/UI/SkillTreeRemaster/Icons`: 39 PNG (elemental and other skill icon variants).
- `Assets/UI/SkillTreeRemaster/Sprites`: 11 PNG UI panels/buttons/atlas.
- `Assets/UI/SkillTreeRemaster/Vietnamese_Arial_Stable.asset`: TMP font, Vietnamese diacritics.

## No gameplay-rule changes
The original four scripts remain unchanged:
`Scripts/Nhan/SkillTreeSystem/SkillTreeManager.cs`, `SkillTreeData.cs`,
`SkillTreeUI.cs`, and `SkillNodeUI.cs`.
The 32 original SkillNodeUI instances remain as inactive logic-holder components.
Visible cards are connected through `SkillTreeRemasterPresenter.visualButtons`.
Original `SkillTreeUI` still owns the Click-to-Unlock, Reset, Close, KeyCount,
character switch and save/load functionality. Locked-state and key-cost decisions
come from SkillTreeManager as before.

In SANH, the old 15-node `SkillTreePanel` is **retained but inactive** to prevent
two UI panels responding to T simultaneously. The old panel was not deleted.

## Maintenance
Unity Editor menu `Tools > Skill Tree` contains:
- `Apply inventory-style remaster` (MAP, idempotent)
- `Sync remaster to SANH` (idempotent)
- `Validate remaster`
- `Validate both gameplay scenes`
- `Smoke test interactions (non-destructive)`
- `Export visual preview`
- Repair routines for cards and font if needed.

Presentation source: `SkillTreeRemasterPresenter.cs`.
Installer source: `Editor/SkillTreeRemasterInstaller.cs`.
Test source: `Editor/SkillTreeRemasterSmokeTests.cs`.

## QA
CLI command:
`D:\UngDung\Unity\6000.3.2f1\Editor\Unity.com -batchmode -nographics -quit -projectPath D:\DA2\Game_DHN -executeMethod SkillTreeRemaster.Editor.SkillTreeRemasterSmokeTests.Run -logFile C:\Users\HONGHA\AppData\Local\UnityCLI\Logs\SkillTreeRemaster_InteractionSmoke.log`

Interaction smoke test: 10/10 passing across MAP and SANH; validates tab
switching, forwarding card clicks to original SkillNodeUI IDs, selected-state
highlight, and Close button wiring.

This is an **Editor-mode smoke test**, not a gameplay Play Mode test.
Upgrade and Reset buttons were *not invoked* to avoid changing saved data.
Actual player unlock, save/load, and scene transitions still require an
in-game test.

## Backups and preview
- MAP original: `D:\DA2\_UnityBackups\SkillTreeRemaster_20261106_184614\MAP.unity`
- SANH original: `D:\DA2\_UnityBackups\SkillTreeRemaster_20261106_184614\BeforeSANHUpgrade\SANH.unity`
- UI screenshot: `C:\Users\HONGHA\OneDrive\Desktop\SkillTreeRemaster_ActualUI_Preview.png`

No merge, commit, push, branch switch or original skill gameplay script editing
was performed by the remaster work.
