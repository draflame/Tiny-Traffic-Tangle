using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TTT.Data.Pooling;
using TTT.Pooling;
using UnityEditor;
using UnityEngine;

public static class PoolRuntimeChecks
{
    private static void Ref(UnityEngine.Object obj, string name, UnityEngine.Object value)
    { var so = new SerializedObject(obj); so.FindProperty(name).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    private static PoolConfig Config(GameObject prefab, int prewarm, int max)
    {
        var result = ScriptableObject.CreateInstance<PoolConfig>(); var so = new SerializedObject(result); var entries = so.FindProperty("entries"); entries.arraySize = 1;
        var entry = entries.GetArrayElementAtIndex(0); entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
        entry.FindPropertyRelative("prewarmCount").intValue = prewarm; entry.FindPropertyRelative("maxInactive").intValue = max;
        so.ApplyModifiedPropertiesWithoutUndo(); return result;
    }
    private static PoolService Create(PoolConfig config)
    {
        var root = new GameObject("PoolCheckService"); root.SetActive(false);
        var storage = new GameObject("Storage").transform; storage.SetParent(root.transform, false);
        var service = root.AddComponent<PoolService>(); Ref(service, "config", config); Ref(service, "poolRoot", storage);
        root.SetActive(true); return service;
    }
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Run pool lifecycle checks in Play Mode.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/Effects/FlyingCoin.prefab");
        var config = Config(prefab, 3, 3); var otherConfig = Config(prefab, 0, 3);
        var service = Create(config); var other = Create(otherConfig);
        var parent = new GameObject("PoolCheckParent", typeof(RectTransform));
        var moved = new GameObject("ReparentedCoin", typeof(RectTransform));
        var checks = 0; void Check(bool value, string reason) { if (!value) throw new Exception(reason); checks++; }
        try
        {
            Check(service.GetTotalCreated(prefab) == 3 && service.GetInactiveCount(prefab) == 3, "Prewarm reused one instance instead of creating three.");
            var a = service.Rent(prefab, parent.transform); var b = service.Rent(prefab, parent.transform); var c = service.Rent(prefab, parent.transform);
            Check(new[] { a.Instance, b.Instance, c.Instance }.Distinct().Count() == 3 && service.GetTotalCreated(prefab) == 3, "Warm rents allocated/aliased.");
            Check(a.IsValid && !a.GameObject.activeSelf && a.Transform.parent == parent.transform, "Rent activated before configuration.");
            Check(a.Activate() && a.GameObject.activeInHierarchy && service.GetActiveCount(prefab) == 3, "Activate failed.");
            var go = a.GameObject; var image = go.GetComponent<UnityEngine.UI.Image>(); image.color = Color.red;
            go.transform.localScale = Vector3.one * .13f; go.transform.localRotation = Quaternion.Euler(0, 0, 45);
            Check(!other.Return(a) && a.IsValid, "Wrong service returned a foreign instance.");
            Check(service.Return(a) && !a.IsValid && !go.activeSelf, "Return did not invalidate/deactivate.");
            var reused = service.Rent(prefab, parent.transform);
            Check(reused.Instance == a.Instance && reused.Version != a.Version && image.color == Color.white
                && go.transform.localScale == Vector3.one && go.transform.localRotation == Quaternion.identity, "Reused coin retained old visual state.");
            Check(!service.Return(a) && reused.IsValid && !a.Activate(), "Stale handle affected the next lease.");
            Check(service.Return(reused) && !service.Return(reused), "Double return accepted.");
            service.Return(b); service.Return(c);
            var warmed = service.GetTotalCreated(prefab);
            for (var i = 0; i < 20; i++) { var item = service.Rent(prefab, parent.transform); item.Activate(); service.Return(item); }
            Check(service.GetTotalCreated(prefab) == warmed, "Repeated warm use allocated new coins.");
            using (var scope = new PoolScope(service))
            {
                var x = scope.Rent(prefab, parent.transform); var y = scope.Rent(prefab, parent.transform);
                x.Transform.SetParent(moved.transform, false); scope.Clear();
                Check(!x.IsValid && !y.IsValid && scope.ActiveCount == 0 && service.GetActiveCount(prefab) == 0, "Scope leaked reparented instances.");
            }
            var manual = service.Rent(prefab, parent.transform); manual.Activate(); manual.GameObject.SetActive(false);
            Check(manual.IsValid && service.GetActiveCount(prefab) == 1, "OnDisable auto-returned a live lease."); service.Return(manual);
            var overflow = new List<PoolLease>(); for (var i = 0; i < 5; i++) overflow.Add(service.Rent(prefab, parent.transform));
            Check(service.GetActiveCount(prefab) == 5, "Max Inactive incorrectly capped active objects.");
            foreach (var lease in overflow) service.Return(lease);
            Check(service.GetInactiveCount(prefab) == 3 && service.GetActiveCount(prefab) == 0, "Inactive capacity was not enforced.");
            var invalid = false; try { service.Rent(parent, parent.transform); } catch (InvalidOperationException) { invalid = true; }
            Check(invalid, "Unregistered prefab was accepted.");
            var duplicate = new SerializedObject(otherConfig); duplicate.FindProperty("entries").arraySize = 2; duplicate.ApplyModifiedPropertiesWithoutUndo();
            invalid = false; try { otherConfig.Validate(); } catch (InvalidOperationException) { invalid = true; }
            Check(invalid, "Duplicate config entry was accepted.");
            var outstanding = service.Rent(prefab, parent.transform); var outstandingGo = outstanding.GameObject;
            UnityEngine.Object.Destroy(service.gameObject); await Task.Delay(80);
            Check(!outstanding.IsValid && outstandingGo == null, "Service shutdown leaked an active object parented elsewhere.");
            return new { passed = true, checks, prewarmExact = true, staleLeaseSafe = true, parentIndependent = true, boundedInactive = true };
        }
        finally
        {
            if (service != null) UnityEngine.Object.Destroy(service.gameObject);
            if (other != null) UnityEngine.Object.Destroy(other.gameObject);
            UnityEngine.Object.Destroy(parent); UnityEngine.Object.Destroy(moved);
            UnityEngine.Object.Destroy(config); UnityEngine.Object.Destroy(otherConfig);
        }
    }
}
