using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using DG.Tweening;
using TMPro;
using TTT.Data;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Level;
using TTT.Navigation;
using TTT.Persistence;
using TTT.UI.Economy;
using UnityEditor;
using UnityEngine;

// Integration fixture: back up real save AND .bak before Play; stop and restore both after all phases.
public static class CoinRewardRuntimeChecks
{
    private sealed class FailingRepository : IPlayerSaveRepository
    {
        public IPlayerSaveRepository Inner; public bool Fail;
        public PlayerSaveData Load() => Inner.Load();
        public void Save(PlayerSaveData data) { if (Fail) throw new System.IO.IOException("Injected reward save failure"); Inner.Save(data); }
    }
    private static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    private static void Check(bool value, string text) { if (!value) throw new Exception(text); }
    private static T Field<T>(UnityEngine.Object o, string field) where T : UnityEngine.Object
        => (T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    private static async Task Wait(Func<bool> condition)
    {
        var end = Time.realtimeSinceStartup + 20;
        while (!condition()) { Check(Time.realtimeSinceStartup < end, "Timed out"); await Task.Delay(15); }
    }
    private static Sequence Flight => (Sequence)typeof(CoinFlightView).GetField("sequence", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Get<CoinFlightView>());
    private static async Task Win()
    {
        var board = Get<BoardInteractionController>();
        for (var x = 0; x < 3; x++)
        {
            board.SelectCar(board.GetCarView(new Vector2Int(x, 0)));
            await Wait(() => board.RunState != BoardInteractionState.Resolving);
        }
        Check(board.RunState == BoardInteractionState.Won, "Fixture did not win");
    }
    public static async Task<object> WinAndPause()
    {
        Check(Application.isPlaying, "Back up the save and enter Play first");
        var host = EconomyHost.Instance;
        host.Lives.SetCountForDebug(5, out _); host.Wallet.SetBalance(1000);
        Check(Get<SceneFlowController>().TryPlay(0), "Could not open Gameplay");
        await Wait(() => Get<LevelCatalogLoader>() != null && !Get<SceneFlowController>().IsLoading);
        var board = Get<BoardInteractionController>();
        var fixture = UnityEngine.Object.Instantiate(board.Setup.Level); fixture.name = "CoinRewardFixture"; fixture.hideFlags = HideFlags.DontSave;
        var color = fixture.Cars[0].Color;
        fixture.SetLayout(3, 2, new[] { CellType.Floor, CellType.Floor, CellType.Floor, CellType.Wall, CellType.Wall, CellType.Wall },
            Enumerable.Range(0, 3).Select(x => new CarSpawnData(new Vector2Int(x, 0), color)).ToArray(), Enumerable.Range(0, 3).Select(x => new Vector2Int(x, 0)).ToArray());
        host.Transactions.TryCommit(host.Transactions.Revision, next => {
            if (!next.rewardedLevelIds.Contains(fixture.LevelId)) next.rewardedLevelIds = next.rewardedLevelIds.Concat(new[] { fixture.LevelId }).ToArray(); return true;
        }, out _);
        board.Generator.Generate(fixture); Time.timeScale = 4;
        await Win();
        var reward = Get<LevelRewardController>(); var coins = Get<CoinsView>(); var flight = Get<CoinFlightView>();
        Check(reward.RewardSettled && reward.RewardAmount > 0 && host.Transactions.Coins == 1000 + reward.RewardAmount, "Already completed level was not paid");
        Check(flight.IsPlaying && coins.IsPresentingReward && coins.DisplayedCoins == 1000, "Coin presentation did not hold the saved reward");
        Check(flight.GetComponentsInChildren<UnityEngine.UI.Image>().All(i => !i.raycastTarget) || flight.ActiveCoinCount > 0, "Flying coins missing");
        Flight.Goto(.9f, false);
        Check(flight.ActiveCoinCount > 0, "No coins for preview");
        return new { passed = true, savedCoins = host.Transactions.Coins, displayedCoins = coins.DisplayedCoins, flyingCoins = flight.ActiveCoinCount, replayLevelRewarded = true };
    }
    public static async Task<object> ContinueAndCheck()
    {
        var host = EconomyHost.Instance; var board = Get<BoardInteractionController>(); var coins = Get<CoinsView>();
        Flight.Play(); await Wait(() => !Get<CoinFlightView>().IsPlaying);
        Check(coins.DisplayedCoins == host.Transactions.Coins && !coins.IsPresentingReward && Get<CoinFlightView>().ActiveCoinCount == 0, "Arrival did not reconcile/clean coins");
        var before = host.Transactions.Coins; var run = board.Session.RewardRunId;
        board.RestartBoard(); Check(board.Session.RewardRunId != run, "Replay retained reward identity");
        await Win(); Check(host.Transactions.Coins == before + Get<LevelRewardController>().RewardAmount, "Second win did not pay");
        board.RestartBoard();
        Check(!Get<CoinFlightView>().IsPlaying && coins.DisplayedCoins == host.Transactions.Coins && !coins.IsPresentingReward, "Replay during flight left stale display/tweens");
        var field = typeof(EconomyTransactionService).GetField("repository", BindingFlags.Instance | BindingFlags.NonPublic);
        var original = (IPlayerSaveRepository)field.GetValue(host.Transactions);
        var failed = new FailingRepository { Inner = original }; field.SetValue(host.Transactions, failed);
        Action<int> failOnClaim = _ => failed.Fail = true; var rewards = Get<LevelRewardController>(); rewards.ClaimStarting += failOnClaim;
        try
        {
            before = host.Transactions.Coins; await Win();
            Check(!rewards.RewardSettled && host.Transactions.Coins == before && !Get<CoinFlightView>().IsPlaying && !coins.IsPresentingReward
                && coins.DisplayedCoins == before, "Failed save paid/animated/held coins");
            failed.Fail = false; rewards.ClaimStarting -= failOnClaim;
            rewards.TryClaim();
            Check(rewards.RewardSettled && host.Transactions.Coins == before + rewards.RewardAmount && Get<CoinFlightView>().IsPlaying, "Retry did not pay/animate");
            var paid = host.Transactions.Coins; rewards.TryClaim(); Check(paid == host.Transactions.Coins, "Retry paid twice");
            Time.timeScale = 0; await Wait(() => !Get<CoinFlightView>().IsPlaying);
            Check(coins.DisplayedCoins == paid, "Unscaled animation did not finish at timeScale 0");
            var report = new { passed = true, actualReplayWin = true, interruptCleanup = true, failedSaveNoAnimation = true, retryExactlyOnce = true, unscaledAnimation = true };
            return report;
        }
        finally { rewards.ClaimStarting -= failOnClaim; failed.Fail = false; field.SetValue(host.Transactions, original); Time.timeScale = 1; }
    }
}
