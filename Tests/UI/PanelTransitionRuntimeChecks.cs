using System;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Level;
using TTT.Navigation;
using TTT.UI;
using TTT.UI.Animation;
using TTT.UI.Economy;
using TTT.UI.Lives;
using TTT.UI.Menu;
using TTT.UI.Settings;
using UnityEditor;
using UnityEngine;

// Back up real JSON/.bak before Play; restore both after stopping.
public static class PanelTransitionRuntimeChecks
{
    static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    static T Field<T>(UnityEngine.Object o, string field) where T : UnityEngine.Object => (T)new SerializedObject(o).FindProperty(field).objectReferenceValue;
    static async Task Wait(Func<bool> ready)
    { var end = Time.realtimeSinceStartup + 20; while (!ready()) { if (Time.realtimeSinceStartup > end) throw new Exception("Panel integration timed out"); await Task.Delay(15); } }
    public static async Task<object> Menu()
    {
        var settings = Get<SettingsPanelView>(); var lives = Get<LivesView>(); var shop = Get<MenuShopView>(); var checks = 0;
        void Check(bool yes, string text) { if (!yes) throw new Exception(text); checks++; }
        var popup = Field<UIPanelTween>(settings, "popup"); settings.Open(); await Wait(() => popup.State == UIPanelState.Shown);
        Check(settings.IsOpen && Time.timeScale == 1, "Menu settings failed"); settings.Close(); await Wait(() => !settings.IsOpen);
        var lifeTween = Field<UIPanelTween>(lives, "popupTween"); lives.Open(); await Wait(() => lifeTween.State == UIPanelState.Shown);
        Check(lifeTween.GetComponent<CanvasGroup>().interactable, "Lives did not open"); lives.Close(); await Wait(() => lifeTween.State == UIPanelState.Hidden);
        Check(!Field<GameObject>(lives, "popup").activeSelf, "Lives did not deactivate");
        var shopTween = Field<UIPanelTween>(shop, "popup"); shop.Open(); await Wait(() => shopTween.State == UIPanelState.Shown);
        Check(shopTween.GetComponent<CanvasGroup>().interactable, "Menu shop unavailable"); shop.Close(); await Wait(() => shopTween.State == UIPanelState.Hidden);
        settings.Open(); await Wait(() => popup.State == UIPanelState.Shown); popup.gameObject.SetActive(false); settings.Open(); await Wait(() => popup.State == UIPanelState.Shown);
        Check(settings.IsOpen, "Settings failed to recover after external hide"); settings.Close(); await Wait(() => !settings.IsOpen);
        return new { passed = true, checks, settings = true, lives = true, menuShop = true };
    }
    public static async Task<object> Gameplay()
    {
        EconomyHost.Instance.Lives.SetCountForDebug(5, out _);
        if (Get<BoardInteractionController>() == null)
        { if (!Get<SceneFlowController>().TryPlay(0)) throw new Exception("Cannot launch Gameplay"); await Wait(() => Get<BoardInteractionController>()?.Session != null); }
        var board = Get<BoardInteractionController>(); var settings = Get<SettingsPanelView>(); var checks = 0;
        void Check(bool yes, string text) { if (!yes) throw new Exception(text); checks++; }
        var popup = Field<UIPanelTween>(settings, "popup"); settings.Open(); await Wait(() => popup.State == UIPanelState.Shown);
        Check(Time.timeScale == 0 && board.IsPaused, "Settings did not pause Gameplay");
        settings.Close(); Check(Time.timeScale == 0 && board.IsPaused, "Settings resumed before close animation finished");
        await Wait(() => popup.State == UIPanelState.Hidden); Check(!board.IsPaused && Time.timeScale == 1, "Settings close left game paused");
        var economy = Get<EconomyView>(); var shop = Field<UIPanelTween>(economy, "shopPopup"); economy.OpenShop(); await Wait(() => shop.State == UIPanelState.Shown);
        Check(shop.GetComponent<CanvasGroup>().interactable, "Gameplay shop tween failed"); economy.CloseShop(); await Wait(() => shop.State == UIPanelState.Hidden);
        var lives = Get<LivesView>(); var lifeTween = Field<UIPanelTween>(lives, "popupTween");
        // Zero lives and an active attempt force the Lives popup; it cannot be closed until recovered.
        Get<LivesGameController>().TryLeave(out _); EconomyHost.Instance.Lives.SetCountForDebug(0, out _); Get<LivesGameController>().ResumeAfterFailedLeave();
        await Wait(() => board.InputLocked && lifeTween.State == UIPanelState.Shown); lives.Close();
        Check(lifeTween.IsOpen, "Forced Lives popup closed while input blocked");
        EconomyHost.Instance.Lives.SetCountForDebug(5, out _); Get<LivesGameController>().Retry();
        await Wait(() => lifeTween.State == UIPanelState.Hidden); Check(!board.InputLocked, "Lives recovery did not close/unlock");
        var view = Get<LevelResultView>(); var result = Field<UIPanelTween>(view, "popup");
        var overlay = result.GetComponent<CanvasGroup>(); var won = Field<GameObject>(economy, "wonActions").GetComponent<CanvasGroup>();
        var lost = Field<GameObject>(economy, "lostActions").GetComponent<CanvasGroup>();
        view.ShowLoss(); await Wait(() => result.State == UIPanelState.Shown);
        Check(view.IsVisible && overlay.alpha == 1 && lost.alpha == 1 && lost.interactable, "Lose companion alpha/input mismatch");
        view.Hide(); Check(!view.IsVisible && result.State == UIPanelState.Closing, "Result hide did not start");
        view.ShowWin(true); await Wait(() => result.State == UIPanelState.Shown);
        Check(view.IsVisible && won.alpha == 1 && won.interactable && result.GetComponent<CanvasGroup>().interactable, "Win reopen failed");
        view.ShowAllLevelsCompleted(); Check(!result.IsTransitioning, "Changing result content restarted tween");
        view.Hide(); await Wait(() => result.State == UIPanelState.Hidden);
        Check(!won.blocksRaycasts && !lost.blocksRaycasts && !overlay.blocksRaycasts, "Hidden result actions block clicks");
        return new { passed = true, checks, pauseUntilHidden = true, gameplayShop = true, forcedLives = true, winLose = true, resultCompanions = true };
    }
    public static object PauseSettingsForCapture()
    {
        var settings = Get<SettingsPanelView>(); settings.Open();
        var popup = Field<UIPanelTween>(settings, "popup");
        var sequence = (DG.Tweening.Sequence)typeof(UIPanelTween).GetField("sequence", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(popup);
        sequence.Goto(.12f, false);
        return new { state = popup.State.ToString(), alpha = popup.GetComponent<CanvasGroup>().alpha, timeScale = Time.timeScale };
    }
    public static async Task<object> CloseCapturedSettings()
    {
        var settings = Get<SettingsPanelView>(); settings.Close();
        await Wait(() => !settings.IsOpen); return new { hidden = true, timeScale = Time.timeScale };
    }
}
