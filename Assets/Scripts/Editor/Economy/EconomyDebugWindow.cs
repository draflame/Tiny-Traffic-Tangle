using System;
using TTT.Gameplay.Economy;
using TTT.Editor.Boosters;
using TTT.Persistence;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
namespace TTT.Editor.Economy
{
    public sealed class EconomyDebugWindow : EditorWindow
    {
        private IntegerField coins;
        private Label current, claimed;
        private HelpBox message;
        [MenuItem("TTT/Economy/Debug")]
        public static void OpenWindow() { var window = GetWindow<EconomyDebugWindow>("Economy Debug"); window.minSize = new Vector2(430, 280); }
        public void CreateGUI()
        {
            var root = rootVisualElement; root.Clear(); root.style.paddingLeft = root.style.paddingRight = 12;
            root.style.paddingTop = root.style.paddingBottom = 12;
            var heading = new Label("Economy Debug"); heading.style.fontSize = 20; heading.style.unityFontStyleAndWeight = FontStyle.Bold; root.Add(heading);
            current = new Label(); root.Add(current);
            coins = new IntegerField("New Coins") { name = "debug-coins" }; root.Add(coins);
            root.Add(new Button(SaveCoins) { text = "Save Coins", name = "save-coins" });
            root.Add(new Button(Reload) { text = "Reload" });
            root.Add(new Button(BoosterInventoryDebugWindow.Open) { text = "Edit Booster Inventory" });
            claimed = new Label(); claimed.style.marginTop = 12; root.Add(claimed);
            root.Add(new Button(ClearRewards) { text = "Clear rewarded level history (debug only)" });
            root.Add(new Button(() => EditorUtility.RevealInFinder(JsonPlayerSaveRepository.DefaultPath)) { text = "Show Save File" });
            message = new HelpBox("Changes are saved immediately. Every new winning run grants Coins. Clearing level history preserves completion and run receipts; it does not change the current board.", HelpBoxMessageType.Info); root.Add(message);
            if (EconomyEditorAccess.HasSave || EconomyHost.Instance != null) Reload();
            else current.text = "No player save yet. Save Coins or start the game to initialize it.";
        }
        private void OnInspectorUpdate()
        {
            if (current == null || (!EconomyEditorAccess.HasSave && EconomyHost.Instance == null)) return;
            try { var economy = EconomyEditorAccess.Open(); current.text = "Current Coins: " + economy.Coins; claimed.text = "Rewarded levels: " + economy.Snapshot().rewardedLevelIds.Length; }
            catch (Exception error) { message.text = error.Message; }
        }
        public void Reload()
        {
            try { var economy = EconomyEditorAccess.Open(); coins.SetValueWithoutNotify(economy.Coins); current.text = "Current Coins: " + economy.Coins; claimed.text = "Rewarded levels: " + economy.Snapshot().rewardedLevelIds.Length; }
            catch (Exception error) { message.text = error.Message; }
        }
        public void SaveCoins()
        {
            try { new WalletService(EconomyEditorAccess.Open()).SetBalance(Mathf.Max(0, coins.value)); Reload(); message.text = "Saved Coins."; }
            catch (Exception error) { message.text = "Could not save: " + error.Message; }
        }
        private void ClearRewards()
        {
            try
            {
                var economy = EconomyEditorAccess.Open();
                if (!economy.TryCommit(economy.Revision, next => { next.rewardedLevelIds = Array.Empty<string>(); return true; }, out var reason))
                    throw new InvalidOperationException(reason);
                Reload(); message.text = "Rewarded level history cleared. New wins always reward Coins; existing run receipts are preserved.";
            }
            catch (Exception error) { message.text = error.Message; }
        }
    }
}
