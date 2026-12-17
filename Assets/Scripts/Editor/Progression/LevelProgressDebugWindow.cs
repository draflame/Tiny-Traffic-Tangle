using System;
using System.Collections.Generic;
using System.Linq;
using TTT.Data;
using TTT.Editor.Economy;
using TTT.Gameplay.Economy;
using TTT.Gameplay;
using TTT.Level;
using TTT.Navigation;
using TTT.Persistence;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace TTT.Editor.Progression
{
    public sealed class LevelProgressDebugWindow : EditorWindow
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField] private int selectedIndex;
        private PopupField<string> selection;
        private Label summary, levels;
        private HelpBox message;
        private Button load;

        [MenuItem("TTT/Levels/Progress Debug")]
        public static void OpenWindow()
        {
            var window = GetWindow<LevelProgressDebugWindow>("Level Progress");
            window.minSize = new Vector2(480, 430);
        }

        public void CreateGUI()
        {
            var root = rootVisualElement; root.Clear();
            root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 12;
            var title = new Label("Level Progress Debug");
            title.style.fontSize = 20; title.style.unityFontStyleAndWeight = FontStyle.Bold; root.Add(title);
            var field = new ObjectField("Catalog") { objectType = typeof(LevelCatalog), allowSceneObjects = false };
            if (catalog == null)
            {
                var guid = AssetDatabase.FindAssets("t:LevelCatalog").FirstOrDefault();
                if (guid != null) catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(AssetDatabase.GUIDToAssetPath(guid));
            }
            field.SetValueWithoutNotify(catalog);
            field.RegisterValueChangedCallback(change => { catalog = change.newValue as LevelCatalog; RebuildChoices(); Refresh(); });
            root.Add(field);
            selection = new PopupField<string>("Selected level", new List<string> { "No levels" }, 0);
            selection.RegisterValueChangedCallback(_ => { selectedIndex = selection.index; Refresh(); }); root.Add(selection);
            summary = new Label { name = "progress-summary" }; summary.style.whiteSpace = WhiteSpace.Normal; root.Add(summary);
            root.Add(new Button(() => SetSelected(true)) { text = "Mark selected complete", name = "mark-complete" });
            root.Add(new Button(() => SetSelected(false)) { text = "Mark selected not complete", name = "mark-incomplete" });
            root.Add(new Button(ResetProgress) { text = "Reset ALL completion progress", name = "reset-progress" });
            load = new Button(LoadSelected) { text = "Play selected level (Play Mode only)", name = "play-selected" }; root.Add(load);
            root.Add(new HelpBox("Edits save immediately to the shared JSON save. Reset keeps Coins, Lives, boosters and reward claims. Playing a different level abandons the current attempt using the normal Lives rule.", HelpBoxMessageType.Info));
            var scroll = new ScrollView(); scroll.style.flexGrow = 1;
            levels = new Label { name = "level-statuses" }; levels.style.whiteSpace = WhiteSpace.Normal; scroll.Add(levels); root.Add(scroll);
            root.Add(new Button(Refresh) { text = "Refresh" });
            root.Add(new Button(() => EditorUtility.RevealInFinder(JsonPlayerSaveRepository.DefaultPath)) { text = "Show save file" });
            message = new HelpBox("Debugging does not grant Coins or clear first-clear reward claims.", HelpBoxMessageType.Info); root.Add(message);
            RebuildChoices(); Refresh();
        }

        private void RebuildChoices()
        {
            if (selection == null) return;
            var choices = new List<string>();
            for (var i = 0; catalog != null && i < catalog.Count; i++)
                choices.Add(catalog.TryGetLevel(i, out var level) ? $"Level {i + 1} — {level.LevelId}" : $"Level {i + 1} — Missing");
            if (choices.Count == 0) choices.Add("No levels");
            selectedIndex = Mathf.Clamp(selectedIndex, 0, choices.Count - 1);
            selection.choices = choices; selection.SetValueWithoutNotify(choices[selectedIndex]);
        }

        private void OnInspectorUpdate() { if (summary != null) Refresh(); }
        private void Refresh()
        {
            load.SetEnabled(Application.isPlaying && !EditorApplication.isCompiling);
            try
            {
                if (!LevelProgressService.ValidateCatalog(catalog, out var error)) { summary.text = error; levels.text = ""; return; }
                // Opening the window alone must not create a new player save.
                if (!EconomyEditorAccess.HasSave && EconomyHost.Instance == null)
                { summary.text = "No save yet. Start the game or edit a completion flag to initialize it."; levels.text = ""; return; }
                var progress = new LevelProgressService(EconomyEditorAccess.Open());
                progress.TryGetPlayLevel(catalog, out var next, out var allComplete, out _);
                var completed = new HashSet<string>(progress.CompletedIds, StringComparer.Ordinal);
                var rows = new List<string>(); var count = 0;
                for (var i = 0; i < catalog.Count; i++)
                {
                    catalog.TryGetLevel(i, out var level); var done = completed.Contains(level.LevelId);
                    if (done) count++;
                    rows.Add($"{(done ? "[DONE]" : "[    ]")} Level {i + 1} | {level.LevelId}");
                }
                summary.text = $"Completed: {count}/{catalog.Count} | Play: Level {next + 1}" + (allComplete ? " (replay)" : "");
                levels.text = string.Join("\n", rows);
            }
            catch (Exception error) { summary.text = error.Message; }
        }

        private bool CanEdit()
        {
            if (Application.isPlaying)
            {
                var board = UnityEngine.Object.FindAnyObjectByType<BoardInteractionController>();
                var reward = UnityEngine.Object.FindAnyObjectByType<LevelRewardController>();
                var flow = UnityEngine.Object.FindAnyObjectByType<SceneFlowController>();
                if ((flow != null && flow.IsLoading) || (board != null && (board.RunState == BoardInteractionState.Resolving
                    || (board.RunState == BoardInteractionState.Won && (reward == null || !reward.RewardSettled)))))
                { message.text = "Wait until movement and the win save have finished."; return false; }
            }
            return true;
        }
        private void SetSelected(bool complete)
        {
            if (!CanEdit()) return;
            try
            {
                if (!LevelProgressService.ValidateCatalog(catalog, out var reason)) throw new InvalidOperationException(reason);
                catalog.TryGetLevel(selectedIndex, out var level);
                if (!new LevelProgressService(EconomyEditorAccess.Open()).TrySetCompleted(level.LevelId, complete, out reason)) throw new InvalidOperationException(reason);
                message.text = "Saved completion status. Reward claims unchanged."; Refresh();
            }
            catch (Exception error) { message.text = error.Message; }
        }
        private void ResetProgress()
        {
            if (!CanEdit()) return;
            try
            {
                if (!new LevelProgressService(EconomyEditorAccess.Open()).TryReset(out var reason)) throw new InvalidOperationException(reason);
                message.text = "Completion progress reset. Play now selects the first level. The current board is unchanged."; Refresh();
            }
            catch (Exception error) { message.text = error.Message; }
        }
        private void LoadSelected()
        {
            if (!Application.isPlaying || !CanEdit()) return;
            var flow = UnityEngine.Object.FindAnyObjectByType<SceneFlowController>();
            if (flow == null || flow.Catalog != catalog) { message.text = "Select the catalog used by the active SceneFlowController."; return; }
            message.text = flow.TryPlay(selectedIndex) ? "Loading selected level…" : flow.Message;
        }
    }
}
