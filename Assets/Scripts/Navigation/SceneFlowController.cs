using System;
using System.Collections;
using TTT.Data.Navigation;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace TTT.Navigation
{
    public sealed class SceneFlowController : MonoBehaviour
    {
        [SerializeField] private SceneFlowConfig config;
        [SerializeField] private LivesGameController attempt;
        [SerializeField] private LevelRewardController reward;
        [SerializeField] private GameplayPauseController pause;
        public bool IsLoading { get; private set; }
        public string Message { get; private set; } = "";
        public TTT.Data.LevelCatalog Catalog => config != null ? config.Catalog : null;
        public event Action Changed;
        public bool TryPlayProgress()
        {
            var progress = EconomyHost.Instance?.Progress;
            if (progress == null) return Fail("Level progress is unavailable.");
            if (!progress.TryGetPlayLevel(config != null ? config.Catalog : null, out var index, out _, out var reason)) return Fail(reason);
            return TryPlay(index);
        }
        public bool TryPlay(int index)
        {
            if (EconomyHost.Instance?.Lives == null || EconomyHost.Instance.Lives.Current <= 0) return Fail("No lives. Refill or wait for recovery.");
            if (config == null || config.Catalog == null || !config.Catalog.TryGetLevel(index, out _)) return Fail("This level is unavailable.");
            if (!CanLoad(config.GameplayScene)) return false;
            if (!TryCloseAttempt()) return false;
            pause?.Resume();
            LevelLaunchRequest.Set(index); Begin(config.GameplayScene); return true;
        }
        public bool TryHome()
        {
            if (config == null || !CanLoad(config.MenuScene)) return false;
            if (!TryCloseAttempt()) return false;
            pause?.Resume(); Begin(config.MenuScene); return true;
        }
        private bool TryCloseAttempt()
        {
            var board = attempt != null ? attempt.Board : null;
            if (board != null && board.RunState == BoardInteractionState.Resolving) return Fail("Please wait for the cars.");
            if (board != null && board.RunState == BoardInteractionState.Won && reward != null && !reward.RewardSettled) return Fail("Save your level reward before leaving.");
            if (attempt != null && !attempt.TryLeave(out var reason)) return Fail(reason);
            return true;
        }
        private bool CanLoad(string scene)
        {
            if (IsLoading) return false;
            return (!string.IsNullOrWhiteSpace(scene) && Application.CanStreamedLevelBeLoaded(scene)) || Fail("Scene is missing from the build list.");
        }
        private bool Fail(string text) { Message = text; Changed?.Invoke(); return false; }
        private void Begin(string scene) { IsLoading = true; Message = ""; Changed?.Invoke(); StartCoroutine(Load(scene)); }
        private IEnumerator Load(string scene)
        {
            AsyncOperation operation = null; string error = null;
            try { operation = SceneManager.LoadSceneAsync(scene); } catch (Exception exception) { error = exception.Message; }
            if (operation == null)
            {
                IsLoading = false; LevelLaunchRequest.Clear(); attempt?.ResumeAfterFailedLeave();
                Fail(error ?? "Could not load the scene."); yield break;
            }
            yield return operation;
        }
    }
}
