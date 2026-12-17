using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using TTT.Pooling;
using TTT.UI.Economy;
using UnityEditor;
using UnityEngine;

public static class CoinPoolRuntimeChecks
{
    private static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    public static async Task<object> Run()
    {
        var flight = Get<CoinFlightView>(); var service = Get<PoolService>();
        if (!Application.isPlaying || flight == null || service == null) throw new InvalidOperationException("Open Gameplay in Play Mode first.");
        var prefab = (GameObject)new SerializedObject(flight).FindProperty("coinPrefab").objectReferenceValue;
        var startCreated = service.GetTotalCreated(prefab); var delivered = 0; var completed = 0; var checks = 0;
        void Check(bool value, string text) { if (!value) throw new Exception(text); checks++; }
        async Task Wait(Func<bool> done)
        {
            var until = Time.realtimeSinceStartup + 10;
            while (!done()) { if (Time.realtimeSinceStartup >= until) throw new Exception("Pool flight timed out."); await Task.Delay(20); }
        }
        var scale = Time.timeScale;
        try
        {
            flight.Stop();
            Check(startCreated == 12 && service.GetInactiveCount(prefab) == 12, "Gameplay coin prewarm is not twelve.");
            Check(flight.Play(100, value => delivered = value, () => completed++), "Pooled flight failed to start.");
            var root = (RectTransform)new SerializedObject(flight).FindProperty("flightRoot").objectReferenceValue;
            var firstIds = root.GetComponentsInChildren<PooledInstance>(true).Select(i => i.GetInstanceID()).OrderBy(i => i).ToArray();
            Check(firstIds.Length == 12 && service.GetTotalCreated(prefab) == startCreated, "First flight allocated beyond prewarm.");
            Time.timeScale = 0; await Wait(() => !flight.IsPlaying);
            Check(delivered == 100 && completed == 1 && flight.ActiveCoinCount == 0 && service.GetActiveCount(prefab) == 0, "Finish did not return all coins/exact callback.");
            Check(root.childCount == 0 && service.GetInactiveCount(prefab) == 12, "UI layer retained returned coins.");
            Check(flight.Play(100, _ => { }, () => completed++), "Second flight failed.");
            var secondIds = root.GetComponentsInChildren<PooledInstance>(true).Select(i => i.GetInstanceID()).OrderBy(i => i).ToArray();
            Check(firstIds.SequenceEqual(secondIds), "Second flight did not reuse the same instances.");
            flight.Stop(); await Task.Delay(100);
            Check(service.GetActiveCount(prefab) == 0 && completed == 1, "Stop fired completion or leaked coins.");
            var staleDelivered = 0;
            flight.Play(100, _ => staleDelivered++, () => completed++); flight.Stop();
            Check(flight.Play(7, value => delivered = value, () => completed++), "Flight after cancellation failed.");
            await Wait(() => !flight.IsPlaying);
            Check(delivered == 7 && staleDelivered == 0 && completed == 2, "Canceled callbacks affected a new playback.");
            flight.Play(100, _ => { }, () => completed++); flight.enabled = false; await Task.Delay(40);
            Check(service.GetActiveCount(prefab) == 0 && flight.ActiveCoinCount == 0 && completed == 2, "Disable leaked/replayed callbacks."); flight.enabled = true;
            Check(service.GetTotalCreated(prefab) == startCreated, "Repeated/canceled flights allocated new GameObjects.");
            return new { passed = true, checks, createdBefore = startCreated, createdAfter = service.GetTotalCreated(prefab), sameInstancesReused = true, unscaled = true };
        }
        finally { flight.enabled = true; flight.Stop(); Time.timeScale = scale; }
    }
    public static async Task<object> SceneUnload()
    {
        var flight = Get<CoinFlightView>(); var service = Get<PoolService>(); var callbacks = 0;
        if (flight == null || service == null) throw new Exception("Requires settled Gameplay win.");
        if (!flight.Play(100, _ => callbacks++, () => callbacks++)) throw new Exception("Flight did not start before unload.");
        var flow = Get<TTT.Navigation.SceneFlowController>();
        if (!flow.TryHome()) throw new Exception("Home refused: " + flow.Message);
        var until = Time.realtimeSinceStartup + 15;
        while (Get<TTT.UI.Menu.MenuView>() == null)
        { if (Time.realtimeSinceStartup > until) throw new Exception("Home timed out."); await Task.Delay(20); }
        await Task.Delay(60);
        if (service != null || flight != null || callbacks != 0
            || UnityEngine.Object.FindObjectsByType<PooledInstance>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 0)
            throw new Exception("Scene unload retained pooled objects or fired stale callbacks.");
        if (!Get<TTT.Navigation.SceneFlowController>().TryPlay(0)) throw new Exception("Gameplay reopen failed.");
        while (Get<PoolService>() == null)
        { if (Time.realtimeSinceStartup > until) throw new Exception("Gameplay reopen timed out."); await Task.Delay(20); }
        var nextService = Get<PoolService>(); var nextFlight = Get<CoinFlightView>();
        var prefab = (GameObject)new SerializedObject(nextFlight).FindProperty("coinPrefab").objectReferenceValue;
        if (nextService.GetTotalCreated(prefab) != 12 || nextService.GetActiveCount(prefab) != 0 || nextService.GetInactiveCount(prefab) != 12)
            throw new Exception("Reopened scene did not start with a fresh warmed pool.");
        return new { passed = true, sceneUnloadClearedAll = true, noStaleCallbacks = true, reopenPrewarmed = 12 };
    }
}
