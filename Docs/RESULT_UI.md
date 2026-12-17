# Result presentation V2

## Assets
- Result sprites: Assets/Textures/Results (gold/purple ribbons, win/lose illustrations, square Next icon).
- Existing Home and Restart PNGs are reused for Home/Replay.
- TTT_Panel_Win/Lose/Base/Settings PNGs in Assets/Textures now contain clean hollow frames. Their center alpha was verified to be zero; GUIDs and sprite identities are preserved.
- Solid UI fills under the frames/ribbons supply opaque clean surfaces. The original source PNG pixels are preserved from imagegen, with no scripted image edits.
- Text assets: Assets/Prefabs/UI/Results/ResultTitle_WIN.prefab and ResultTitle_LOSE.prefab, authored as TMP using Assets/Fonts/ICIELCADENA SDF.asset.
- Reusable icon button prefabs in the same folder: ResultButton_Home, ResultButton_Replay, ResultButton_Next.
- Art prompts/tool record: ArtSource/UI/RESULTS_V2.md.

## Configuration and structure
ResultVisualConfig.asset in Assets/ScriptableObjects/UI selects frames, ribbons, illustrations, font and fill colors.
Body and heading material presets live in Assets/Materials/UI; both use the provided ICIELCADENA atlas.
LevelResultUI.prefab keeps the existing result view/presenter and existing Replay/Next button objects.
It adds a ribbon, state illustration, status text and a HorizontalLayoutGroup row: Home / Replay / Next.
Unavailable buttons use SetActive(false). Next is hidden on loss and after the all-levels-complete message.
The HorizontalLayoutGroup centers the remaining buttons automatically.

ResultActionsLayout on EconomyHUD still docks its Revive/reward controls into the result panel's EconomyActionsAnchor.
EconomyView retains transaction logic and tells LevelResultView whether progression is allowed.
Revive's price label and helper text are split for readability.
Home routes through SceneFlowController, preserving Lives and reward-settlement rules.
The scene assigns presenter.sceneFlow and EconomyView.resultView as prefab instance overrides.

Panel, message and reward copy are English. Result text uses the exact ICIELCADENA font; title prefabs remain editable text rather than a generated imitation font.
Settings and Menu Shop have matching clean blue frame/fill layers so replacing the old dirty Base/Settings images does not leave transparent popup bodies.
Canvas order is unchanged, preserving booster access on loss and Settings above result UI.

## Verification
Manual fixture phases in Tests/UI/ResultPanelChecks.cs:
Win, Next, Lose, Revive, Replay, AllCompleted, Presentation, Home and RetryReward.
Presentation verifies exact font reference, English copy, artwork references, square icon-only buttons, row order and pointer raycasts.
Home verifies zero life cost after winning and one life after leaving a played lost attempt.
RetryReward injects a reward-only save failure, verifies all navigation is locked, then verifies Retry restores it.
Actual Win/Lose/Settings/Shop screenshots were inspected.

These phases modify temporary player state and require a save backup; they are not auto-restoring unit tests.
The task's save/backup and remembered level preference were restored exactly after testing.
No APK/Web build and no commit were produced.
AgentScripts/BuildResultPresentationV2.cs records the targeted prefab/scene authoring.

