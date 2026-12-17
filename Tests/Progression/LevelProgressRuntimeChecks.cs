using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using TTT.Data;
using TTT.Editor.Progression;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Level;
using TTT.Navigation;
using TTT.UI.Menu;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

// Explicit integration fixture: back up the real JSON + .bak before Play, then stop and restore BOTH afterward.
// Like other scene integration checks in this project, this temporarily exercises the real save/scene route.
public static class LevelProgressRuntimeChecks
{
    private static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    private static T Field<T>(UnityEngine.Object owner, string name) where T : UnityEngine.Object
        => (T)new SerializedObject(owner).FindProperty(name).objectReferenceValue;
    private static async Task Wait(Func<bool> ready)
    {
        var until = Time.realtimeSinceStartup + 20;
        while (!ready()) { if (Time.realtimeSinceStartup > until) throw new Exception("Runtime condition timed out"); await Task.Delay(30); }
        await Task.Delay(80);
    }
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new Exception("Enter Play Mode after backing up the real save first.");
        var checks = 0; void Check(bool value, string reason) { if (!value) throw new Exception(reason); checks++; }
        var host = EconomyHost.Instance; var economy = host.Transactions; var catalog = Get<SceneFlowController>().Catalog;
        var scale = Time.timeScale; LevelData fixture = null;
        try
        {
            Check(economy.TryCommit(economy.Revision, next => { next.coins = 1000; next.completedLevelIds = Array.Empty<string>(); next.rewardedLevelIds = Array.Empty<string>(); return true; }, out _), "Fixture reset failed");
            host.Lives.SetCountForDebug(5, out _);
            Check(Get<SceneFlowController>().TryPlayProgress(), "Could not start first progress level");
            await Wait(() => Get<LevelCatalogLoader>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex == 0 && !Get<SceneFlowController>().IsLoading);
            var board = Get<BoardInteractionController>(); var id = board.Setup.Level.LevelId;
            fixture = UnityEngine.Object.Instantiate(board.Setup.Level); fixture.hideFlags = HideFlags.DontSave;
            var color = fixture.Cars[0].Color;
            fixture.SetLayout(3, 2, new[] { CellType.Floor, CellType.Floor, CellType.Floor, CellType.Wall, CellType.Wall, CellType.Wall },
                Enumerable.Range(0, 3).Select(x => new CarSpawnData(new Vector2Int(x, 0), color)).ToArray(),
                Enumerable.Range(0, 3).Select(x => new Vector2Int(x, 0)).ToArray());
            board.Generator.Generate(fixture); Time.timeScale = 4;
            for (var x = 0; x < 3; x++)
            {
                board.SelectCar(board.GetCarView(new Vector2Int(x, 0)));
                await Wait(() => board.RunState != BoardInteractionState.Resolving);
            }
            Check(board.RunState == BoardInteractionState.Won && Get<LevelRewardController>().RewardSettled && host.Progress.IsCompleted(id), "Actual win did not persist completion");
            var reward = Field<TTT.Data.Economy.LevelRewardConfig>(Get<LevelRewardController>(), "config").GetCoins(fixture.Difficulty);
            Check(economy.Coins == 1000 + reward && host.Lives.Current == 5, "Win reward/life rule changed");
            Check(Get<SceneFlowController>().TryHome(), "Home from win failed");
            await Wait(() => Get<MenuView>() != null);
            Check(Field<TMPro.TMP_Text>(Get<MenuView>(), "levelText").text == "LEVEL 2", "Menu did not advance after win");
            Check(Get<SceneFlowController>().TryPlayProgress(), "Menu Play failed");
            await Wait(() => Get<LevelCatalogLoader>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex == 1);
            Check(Get<LevelCatalogLoader>().CurrentLevel.LevelId != id && host.Lives.Current == 5, "Gameplay launch request/lives mismatch");
            var window = EditorWindow.GetWindow<LevelProgressDebugWindow>(); window.Show();
            typeof(LevelProgressDebugWindow).GetField("catalog", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, catalog);
            window.CreateGUI();
            Check(window.rootVisualElement.Q<Button>("reset-progress") != null && window.rootVisualElement.Q<Button>("play-selected").enabledSelf, "Debug controls missing/unavailable");
            typeof(LevelProgressDebugWindow).GetField("selectedIndex", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(window, 2);
            typeof(LevelProgressDebugWindow).GetMethod("SetSelected", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, new object[] { true });
            catalog.TryGetLevel(2, out var third);
            Check(host.Progress.IsCompleted(third.LevelId) && !economy.HasReward(third.LevelId), "Debug completion affected reward claims");
            typeof(LevelProgressDebugWindow).GetMethod("LoadSelected", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, null);
            await Wait(() => Get<LevelCatalogLoader>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex == 2);
            Check(host.Lives.Current == 5, "Debug switch of untouched level spent a life");
            for (var i = 0; i < catalog.Count; i++) { catalog.TryGetLevel(i, out var level); host.Progress.TrySetCompleted(level.LevelId, true, out _); }
            Check(Get<SceneFlowController>().TryHome(), "Home for completion summary failed");
            await Wait(() => Get<MenuView>() != null);
            Check(Field<TMPro.TMP_Text>(Get<MenuView>(), "levelText").text == "REPLAY LEVEL " + catalog.Count
                && Field<TMPro.TMP_Text>(Get<MenuView>(), "messageText").text == "All levels complete!", "All-complete Menu state failed");
            Check(Get<SceneFlowController>().TryPlayProgress(), "Replay final level failed");
            await Wait(() => Get<LevelCatalogLoader>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex == catalog.Count - 1);
            host.Lives.SetCountForDebug(0, out _);
            Check(!Get<SceneFlowController>().TryPlayProgress(), "Progress launch bypassed zero Lives");
            host.Lives.SetCountForDebug(5, out _);
            typeof(LevelProgressDebugWindow).GetMethod("ResetProgress", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(window, null);
            Check(host.Progress.CompletedIds.Length == 0 && economy.HasReward(id) && economy.Coins == 1000 + reward, "Debug reset changed economy/claims");
            return new { passed = true, checks, actualWin = true, menuPlay = true, debugLoad = true, allCompleted = true };
        }
        finally { Time.timeScale = scale; if (fixture != null) UnityEngine.Object.Destroy(fixture); }
    }
    public static object CloseWindow()
    {
        foreach (var window in Resources.FindObjectsOfTypeAll<LevelProgressDebugWindow>()) window.Close();
        return true;
    }
}
