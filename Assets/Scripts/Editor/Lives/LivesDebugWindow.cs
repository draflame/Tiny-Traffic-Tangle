using System;
using TTT.Gameplay.Lives;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace TTT.Editor.Lives
{
    public sealed class LivesDebugWindow : EditorWindow
    {
        private Label current;
        private IntegerField amount;
        private HelpBox status;
        [MenuItem("TTT/Lives/Debug")]
        public static void OpenWindow()
        { var window = GetWindow<LivesDebugWindow>("Lives Debug"); window.minSize = new Vector2(430, 330); window.Show(); }
        public void CreateGUI()
        {
            var root = rootVisualElement; root.Clear(); root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 12;
            var heading = new Label("Lives Debug"); heading.style.fontSize = 20; heading.style.unityFontStyleAndWeight = FontStyle.Bold; root.Add(heading);
            current = new Label(); current.style.whiteSpace = WhiteSpace.Normal; current.style.marginTop = current.style.marginBottom = 12; root.Add(current);
            amount = new IntegerField("New lives") { name = "debug-lives" }; root.Add(amount);
            root.Add(new Button(SaveCount) { text = "Save Lives", name = "save-lives" });
            root.Add(new Button(() => SetCount(0)) { text = "Empty (debug)", name = "empty-lives" });
            root.Add(new Button(() => SetCount(LivesEditorAccess.Open().MaxLives)) { text = "Full (debug)", name = "full-lives" });
            root.Add(new Button(AdvanceRecovery) { text = "Advance one recovery interval (debug)", name = "advance-lives" });
            root.Add(new Button(Reload) { text = "Reload" });
            status = new HelpBox("Writes the shared player save. Debug count changes reset attempt tracking; time advance changes the saved recovery deadline, never the system clock.", HelpBoxMessageType.Info); root.Add(status);
            Reload();
        }
        private void OnInspectorUpdate()
        {
            if (current == null) return;
            try { var lives = LivesEditorAccess.Open(); current.text = "Lives: " + lives.Current + "/" + lives.MaxLives + "\nNext recovery: " + lives.SecondsUntilNext + "s\nFull refill: " + lives.RefillPrice + " Coins"; }
            catch (Exception error) { if (status != null) status.text = error.Message; }
        }
        public void Reload()
        { try { amount.SetValueWithoutNotify(LivesEditorAccess.Open().Current); OnInspectorUpdate(); } catch (Exception error) { status.text = error.Message; } }
        public void SaveCount() => SetCount(amount.value);
        private void SetCount(int count)
        {
            try
            {
                if (!LivesEditorAccess.Open().SetCountForDebug(count, out var reason)) throw new InvalidOperationException(reason);
                Reload(); status.text = "Saved Lives.";
            }
            catch (Exception error) { status.text = "Could not save: " + error.Message; }
        }
        public void AdvanceRecovery()
        {
            try
            {
                var lives = LivesEditorAccess.Open();
                if (!lives.AdvanceRecoveryForDebug(lives.RecoverySeconds, out var reason)) throw new InvalidOperationException(reason);
                Reload(); status.text = "Advanced recovery without changing system time.";
            }
            catch (Exception error) { status.text = error.Message; }
        }
    }
}
