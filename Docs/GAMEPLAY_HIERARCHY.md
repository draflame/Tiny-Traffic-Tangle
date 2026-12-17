# Gameplay systems hierarchy

Gameplay_Scene now uses Assets/Prefabs/Gameplay/GameplaySystems.prefab.
The root is a plain container. Each child group owns a small set of related components:

```text
GameplaySystems
├── Managers
│   ├── BoardSystem         LevelSetup, BoardGenerator, BoardLayoutController
│   ├── LevelManager        LevelCatalogLoader
│   ├── BoardManager        BoardInteractionController, GameplayPauseController
│   ├── InputManager        CarPointerInput
│   ├── AnimationManager    CarMoveAnimator, CarReturnAnimator, ShuffleAnimator, MagnetAnimator
│   ├── BoosterManager      BoosterController
│   ├── SessionManager      LivesGameController, LevelRewardController, ReviveController
│   ├── EnvironmentManager  EnvironmentView
│   └── SceneManager        SceneFlowController, SceneAudioController
└── Views
    └── BoardRoot
        ├── Queue           QueueView, QueueAnimator, CarConsumeAnimator
        ├── MagnetTarget    effect destination anchor
        └── Generated...    scene preview / runtime output, not baked into the prefab
```

## Where to configure
- Starting catalog/index: Managers/LevelManager.
- Current level preview, car/floor/wall visuals and safe exit/queue spacing: Managers/BoardSystem.
- Drive motion, return, shuffle and magnet animation: Managers/AnimationManager.
- Booster rules/catalog: Managers/BoosterManager.
- Revive and first-clear reward configs: Managers/SessionManager.
- Background materials/fill: Managers/EnvironmentManager.
- Queue slots, matching animation and consume config: Views/BoardRoot/Queue.
- Home/navigation and scene music selection: Managers/SceneManager.

Runtime data (BoardState, QueueState, GameSession) stays in plain C# classes. No duplicate state manager was added.
Controllers use serialized references across groups. Local GetComponent remains for intentionally co-located BoardSystem
and AnimationManager components, and the existing Queue/car view components.
Config and Dependencies headers separate editable settings from wiring.

## Prefab workflow
Edit common config references in GameplaySystems.prefab. Use scene instance overrides for a specific scene.
Do not move individual groups into separate independent prefabs: references between them form one reusable gameplay unit.
Presentation prefabs such as the car, queue slot, UI and ScriptableObject configs remain independent assets.
UI canvases remain scene/prefab roots and point to the appropriate manager components in the gameplay prefab instance.
Persistent EconomyServices and AudioServices stay separate; they are not duplicated in GameplaySystems.

For a new gameplay scene, add GameplaySystems plus EconomyServices, AudioServices, a MainCamera-tagged camera
and the existing UI prefabs; bind UI presenter references to the new instance. InputManager and EnvironmentManager can
use Camera.main when their explicit camera fields are empty. BoosterManager uses the persistent inventory host at runtime.
The scene migration keeps existing explicit camera/inventory references as scene overrides.

The prefab contains no generated cars, terrain or queue slots. BoardGenerator produces them from LevelData.
The current scene can retain an editor preview. EditorPreviewPersistence records generated-root overrides so saving/reopening
does not lose ownership; generation also cleans an old owned preview if the link was absent.
Do not Apply generated preview children/fields into the source prefab; generate a new preview from the BoardSystem context menu.
Changing a level does not require editing the prefab.

## Verification
- Tests/Gameplay/GameplayPrefabChecks.cs: wiring, internal references, maximum group size, no baked map or missing scripts.
- Tests/Gameplay/GameplayPreviewChecks.cs: 8 checks for missing-reference recovery, repeated generation, save/reopen and prefab connection.
- Tests/Gameplay/GameplayRuntimeChecks.cs: 14 groups using a fresh prefab in a temporary standalone scene, including raycast input,
  blocked moves, upright cars, all four boosters, Revive, queue loss, consume, win and rewards.
- Tests/Settings/MenuSettingsRuntimeChecks.cs: 23 Menu/Settings/Lives integration groups against the actual Gameplay scene.

Use unity command script run --file <file> --entry <Class>.Run.
Runtime tests temporarily modify save data and restore it in finally. An additional exact disk/prefs backup was restored
after this refactor's validation. No APK/Web build was produced.
AgentScripts/SplitGameplaySystems.cs records the one-time migration; it refuses to run when the old Level root is absent.

