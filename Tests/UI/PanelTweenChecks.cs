using System;
using System.Threading.Tasks;
using DG.Tweening;
using TTT.Data.UI;
using TTT.UI.Animation;
using UnityEditor;
using UnityEngine;

public static class PanelTweenChecks
{
    static void Ref(UnityEngine.Object o, string field, UnityEngine.Object value)
    { var so = new SerializedObject(o); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    static void Refs(UnityEngine.Object o, string field, params UnityEngine.Object[] values)
    { var so = new SerializedObject(o); var p = so.FindProperty(field); p.arraySize = values.Length; for (var i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i]; so.ApplyModifiedPropertiesWithoutUndo(); }
    static async Task Wait(Func<bool> done)
    { var end = Time.realtimeSinceStartup + 5; while (!done()) { if (Time.realtimeSinceStartup > end) throw new Exception("Panel transition timed out"); await Task.Delay(10); } }
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new Exception("Run in Play Mode.");
        var root = new GameObject("PanelTweenFixture", typeof(RectTransform), typeof(CanvasGroup)); root.SetActive(false);
        var visual = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>(); visual.SetParent(root.transform, false); visual.localScale = new Vector3(1.2f, 1.2f, 1);
        var shadow = new GameObject("Shadow", typeof(RectTransform)).GetComponent<RectTransform>(); shadow.SetParent(root.transform, false); shadow.localScale = Vector3.one * .9f;
        var companion = new GameObject("ExternalActions", typeof(RectTransform), typeof(CanvasGroup));
        var group = root.GetComponent<CanvasGroup>(); var extra = companion.GetComponent<CanvasGroup>();
        var config = ScriptableObject.CreateInstance<UIPanelTweenConfig>(); var tween = root.AddComponent<UIPanelTween>();
        Ref(tween, "panel", visual); Ref(tween, "config", config); Refs(tween, "companionGroups", extra); Refs(tween, "companionPanels", shadow);
        var checks = 0; var scale = Time.timeScale; var original = visual.localScale; var shadowScale = shadow.localScale;
        void Check(bool yes, string message) { if (!yes) throw new Exception(message); checks++; }
        try
        {
            Time.timeScale = 0; tween.HideInstant(); tween.Open();
            Check(root.activeSelf && tween.State == UIPanelState.Opening && tween.IsOpen && !group.interactable && group.blocksRaycasts && extra.blocksRaycasts, "Opening input state wrong");
            await Wait(() => tween.State == UIPanelState.Shown);
            Check(group.alpha == 1 && group.interactable && extra.alpha == 1 && extra.interactable && visual.localScale == original && shadow.localScale == shadowScale, "Open did not finish/reconcile companions");
            var callbacks = 0; tween.Close(() => callbacks++);
            Check(!tween.IsOpen && tween.State == UIPanelState.Closing && !group.interactable && group.blocksRaycasts, "Closing input state wrong");
            await Task.Delay(30); tween.Open(); await Wait(() => tween.State == UIPanelState.Shown); await Task.Delay(180);
            Check(root.activeSelf && callbacks == 0 && visual.localScale == original && group.alpha == 1, "Canceled close hid the reopened panel or ran its callback");
            for (var i = 0; i < 5; i++) { tween.Close(); await Task.Delay(12); tween.Open(); }
            await Wait(() => tween.State == UIPanelState.Shown);
            Check(visual.localScale == original && shadow.localScale == shadowScale && group.interactable, "Rapid toggle accumulated scale/state");
            tween.Open(); Check(!tween.IsTransitioning && group.alpha == 1, "Repeated Open restarted shown panel");
            tween.Close(() => callbacks++); tween.Close(() => callbacks++); await Wait(() => !root.activeSelf);
            Check(callbacks == 2 && tween.State == UIPanelState.Hidden && group.alpha == 0 && !group.blocksRaycasts && !extra.blocksRaycasts && visual.localScale == original, "Close completion/cleanup wrong");
            tween.Open(); await Task.Delay(30); root.SetActive(false); await Task.Delay(300);
            Check(tween.State == UIPanelState.Hidden && group.alpha == 0 && !group.blocksRaycasts && visual.localScale == original, "External disable left stale state/tweens");
            tween.Open(); await Wait(() => tween.State == UIPanelState.Shown);
            tween.Close(() => callbacks++); tween.HideInstant(); await Task.Delay(250);
            Check(callbacks == 2 && !root.activeSelf && !DOTween.IsTweening(tween), "Instant hide left callbacks/tweens");
            tween.Open(); await Wait(() => tween.State == UIPanelState.Shown);
            Check(visual.localScale == original && group.interactable, "Reopen after cancellation failed");
            return new { passed = true, checks, unscaled = true, rapidToggle = true, externalDisable = true, companions = true, noScaleDrift = true };
        }
        finally { Time.timeScale = scale; UnityEngine.Object.Destroy(root); UnityEngine.Object.Destroy(companion); UnityEngine.Object.Destroy(config); }
    }
}
