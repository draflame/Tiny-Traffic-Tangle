using System;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using TTT.Data;
using TTT.Data.Boosters;
using TTT.Gameplay;
using TTT.Gameplay.Boosters;
using TTT.Gameplay.Economy;
using TTT.Gameplay.Lives;
using TTT.Level;
using TTT.Navigation;
using TTT.Pooling;
using TTT.Presentation;
using UnityEditor;
using UnityEngine;

// Scene integration fixture: back up real JSON + .bak before Play, stop Play and restore both afterward.
public static class CarPoolRuntimeChecks
{
    private static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    private static async Task Wait(Func<bool> done)
    {
        var end = Time.realtimeSinceStartup + 20;
        while (!done()) { if (Time.realtimeSinceStartup > end) throw new Exception("Car pool test timed out."); await Task.Delay(15); }
    }
    public static async Task<object> Run()
    {
        if (!Application.isPlaying) throw new Exception("Back up save and enter Play first.");
        var host = EconomyHost.Instance; host.Lives.SetCountForDebug(5, out _); host.Wallet.SetBalance(10000);
        if (Get<BoardInteractionController>() == null)
        {
            if (!Get<SceneFlowController>().TryPlay(0)) throw new Exception("Gameplay did not open.");
            await Wait(() => Get<BoardInteractionController>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex >= 0);
        }
        var board = Get<BoardInteractionController>(); var generator = board.Generator; var pool = Get<PoolService>(); var boosters = Get<BoosterController>();
        var prefab = board.Setup.VisualConfig.CarPrefab; var created = pool.GetTotalCreated(prefab);
        var colors = AssetDatabase.FindAssets("t:CarColorDefinition").Select(g => AssetDatabase.LoadAssetAtPath<CarColorDefinition>(AssetDatabase.GUIDToAssetPath(g))).Take(4).ToArray();
        var fixture = UnityEngine.Object.Instantiate(board.Setup.Level); fixture.hideFlags = HideFlags.DontSave; fixture.name = "CarPoolFixture";
        var so = new SerializedObject(fixture); so.FindProperty("levelId").stringValue = "car-pool-fixture-" + Guid.NewGuid().ToString("N"); so.ApplyModifiedPropertiesWithoutUndo();
        var checks = 0; var scale = Time.timeScale;
        void Check(bool value, string error) { if (!value) throw new Exception(error); checks++; }
        async Task Settle() { await Wait(() => board.RunState != BoardInteractionState.Resolving); await Task.Delay(30); }
        async Task Move(int x, int y = 0) { board.SelectCar(board.GetCarView(new Vector2Int(x, y))); await Settle(); }
        async Task Use(BoosterType type) { if (!boosters.TryUse(type)) throw new Exception(type + ": " + boosters.Message); await Settle(); }
        void Layout(bool wide = false, int color = 0)
        {
            if (wide)
            {
                var cells = new CellType[24]; for (var x = 0; x < 12; x++) cells[x] = CellType.Floor;
                fixture.SetLayout(12, 2, cells, Enumerable.Range(0, 12).Select(x => new CarSpawnData(new Vector2Int(x, 0), colors[x / 3])).ToArray(), Enumerable.Range(0, 12).Select(x => new Vector2Int(x, 0)).ToArray());
            }
            else
            {
                var cells = new CellType[9]; for (var y = 0; y < 3; y++) cells[y * 3] = CellType.Floor;
                fixture.SetLayout(3, 3, cells, Enumerable.Range(0, 3).Select(y => new CarSpawnData(new Vector2Int(0, y), colors[color])).ToArray(), new[] { Vector2Int.zero });
            }
            generator.Generate(fixture); host.Lives.SetCountForDebug(5, out _); Get<LivesGameController>().ResumeAfterFailedLeave();
        }
        void Counts()
        {
            var total = board.State.RemainingCarCount + board.Queue.Count;
            Check(generator.RentedCarCount == total && pool.GetActiveCount(prefab) == total
                && board.QueueView.VisibleCarCount == board.Queue.Count, "Board/queue/lease ownership diverged.");
        }
        async Task ResetWhile(BoosterType? booster = null, bool consume = false)
        {
            Layout(); await Move(0); if (consume || booster == BoosterType.SuperUndo) await Move(0, 1);
            var old = new CarViewHandle(board.GetCarView(Vector2Int.zero));
            if (consume)
            { board.SelectCar(board.GetCarView(new Vector2Int(0, 2))); await Wait(() => board.QueueView.GetComponent<CarConsumeAnimator>().IsPlaying); }
            else if (booster.HasValue)
            { if (!boosters.TryUse(booster.Value)) throw new Exception("Interrupted booster refused: " + boosters.Message); }
            else board.SelectCar(board.GetCarView(new Vector2Int(0, 1)));
            Layout(false, 1); Layout(false, 1); // Force old instances to be eligible for reuse.
            var nextSession = board.Session;
            var views = generator.GeneratedRoot.GetComponentsInChildren<CarView>();
            var positions = views.Select(v => v.transform.position).ToArray(); var scales = views.Select(v => v.VisualRoot.localScale).ToArray();
            await Task.Delay(400);
            Check(!old.IsValid && board.Session == nextSession && board.Queue.Count == 0 && board.RunState == BoardInteractionState.Ready,
                "Interrupted operation survived a reset.");
            Check(views.Select((v, i) => Vector3.Distance(v.transform.position, positions[i]) < .0001f
                && (v.VisualRoot.localScale - scales[i]).sqrMagnitude < .000001f && v.ColorDefinition == colors[1]
                && !v.GetComponent<CarExhaustView>().IsDriving && v.GetComponent<CarExhaustView>().LiveParticleCount == 0).All(v => v),
                "Old tween/color/smoke affected a reused car."); Counts();
        }
        try
        {
            Time.timeScale = 4;
            host.Transactions.SetBoosterCounts(Enum.GetValues(typeof(BoosterType)).Cast<BoosterType>().ToDictionary(t => t, _ => 30));
            Layout(); var front = board.GetCarView(Vector2Int.zero); var handle = new CarViewHandle(front); var lease = front.GetComponent<PooledInstance>().CurrentLease;
            var visualScale = front.VisualRoot.localScale; var visualPosition = front.VisualRoot.localPosition;
            await Move(0); await Use(BoosterType.Undo);
            Check(board.GetCarView(Vector2Int.zero) == front && handle.IsValid && front.GetComponent<PooledInstance>().LeaseVersion == lease.Version,
                "Undo replaced/re-rented its existing car."); Counts();
            var second = board.GetCarView(new Vector2Int(0, 1)); var secondHandle = new CarViewHandle(second);
            await Move(0); await Move(0, 1); await Use(BoosterType.SuperUndo);
            Check(handle.IsValid && secondHandle.IsValid && board.GetCarView(Vector2Int.zero) == front
                && board.GetCarView(new Vector2Int(0, 1)) == second, "Super Undo replaced its cars."); Counts();
            await Move(0); await Move(0, 1); await Move(0, 2);
            Check(board.RunState == BoardInteractionState.Won && pool.GetActiveCount(prefab) == 0 && !handle.IsValid
                && front.ColorDefinition == null && front.VisualRoot.localScale == visualScale && front.VisualRoot.localPosition == visualPosition,
                "Consume did not return/reset all cars.");
            Layout(); await Move(0); await Use(BoosterType.Magnet);
            Check(board.RunState == BoardInteractionState.Won && pool.GetActiveCount(prefab) == 0, "Magnet did not return board + queue cars.");
            Layout(true); await Move(0); await Move(3); var session = board.Session;
            board.RebuildViewsFromSession();
            Check(board.Session == session && board.Queue.Count == 2, "Recovery changed logical session/queue."); Counts();
            Layout(true); await Use(BoosterType.Shuffle); Counts();
            await ResetWhile(); await ResetWhile(BoosterType.Undo); await ResetWhile(BoosterType.SuperUndo);
            await ResetWhile(BoosterType.Magnet); await ResetWhile(consume: true);
            Layout(); var oldSession = board.Session; var oldRoot = generator.GeneratedRoot;
            var invalid = UnityEngine.Object.Instantiate(fixture); invalid.SetLayout(3, 3, new CellType[9], fixture.Cars.ToArray(), Array.Empty<Vector2Int>());
            var rejected = false; try { generator.Generate(invalid); } catch (InvalidOperationException) { rejected = true; }
            UnityEngine.Object.Destroy(invalid);
            Check(rejected && board.Session == oldSession && generator.GeneratedRoot == oldRoot, "Failed generation replaced a valid board."); Counts();
            generator.Clear(); Check(pool.GetActiveCount(prefab) == 0 && board.Session == null, "Clear leaked cars.");
            generator.Generate(fixture); Check(board.Session != null && generator.GeneratedRoot != null && generator.GeneratedRoot.gameObject.activeSelf,
                "Generate without an old root destroyed its staged board."); Counts();
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ScriptableObjects/Levels/LevelCatalog.asset");
            for (var i = 0; i < catalog.Count; i++) { catalog.TryGetLevel(i, out var level); generator.Generate(level); generator.Generate(level); Counts(); }
            Check(pool.GetTotalCreated(prefab) == created, "Warm gameplay/reset allocated more car instances.");
            return new { passed = true, checks, createdBefore = created, createdAfter = pool.GetTotalCreated(prefab), undoIdentity = true,
                superUndoIdentity = true, consume = true, magnet = true, recovery = true, interruptReset = true };
        }
        finally { Time.timeScale = scale; UnityEngine.Object.Destroy(fixture); }
    }
    public static async Task<object> Lifecycle()
    {
        var board = Get<BoardInteractionController>(); var pool = Get<PoolService>(); var prefab = board.Setup.VisualConfig.CarPrefab;
        var baseline = pool.GetActiveCount(prefab); var created = pool.GetTotalCreated(prefab);
        var colors = AssetDatabase.FindAssets("t:CarColorDefinition").Select(g => AssetDatabase.LoadAssetAtPath<CarColorDefinition>(AssetDatabase.GUIDToAssetPath(g))).Take(2).ToArray();
        var parent = new GameObject("CarLifecycleFixture"); var scope = new CarViewScope(pool); var checks = 0;
        void Check(bool value, string error) { if (!value) throw new Exception(error); checks++; }
        try
        {
            var car = scope.Rent(prefab, new CarSpawnData(Vector2Int.one, colors[0]), parent.transform, Vector3.zero, Quaternion.identity);
            var oldHandle = new CarViewHandle(car); var oldPose = new CarVisualPose(car.VisualRoot);
            var position = car.VisualRoot.localPosition; var rotation = car.VisualRoot.localRotation; var scale = car.VisualRoot.localScale;
            var renderers = car.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer)).ToArray(); var enabled = renderers.Select(r => r.enabled).ToArray();
            var colliders = car.GetComponentsInChildren<Collider>(); var colliderEnabled = colliders.Select(c => c.enabled).ToArray();
            car.GetComponent<CarExhaustView>().BeginDrive(); car.GetComponent<CarMotionFeedback>().BeginDrive(); car.GetComponent<CarSelectionFeedback>().ShowBlocked();
            var tween = car.transform.DOMove(Vector3.one * 100, 5); var visualTween = car.VisualRoot.DOScale(Vector3.zero, 5);
            car.SetPathAvailable(false); car.VisualRoot.localRotation = Quaternion.Euler(25, 35, 80);
            foreach (var renderer in renderers) renderer.enabled = false; foreach (var collider in colliders) collider.enabled = false;
            Check(scope.Return(car) && !oldHandle.IsValid && !tween.IsActive() && !visualTween.IsActive(), "Return retained lease/tweens.");
            Check(car.ColorDefinition == null && car.IsPathAvailable && car.GetComponent<CarExhaustView>().LiveParticleCount == 0
                && !car.GetComponent<CarExhaustView>().IsDriving && !car.GetComponent<CarMotionFeedback>().IsDriving
                && !car.GetComponent<CarSelectionFeedback>().IsPlaying, "Return retained color/smoke/feedback state.");
            var reused = scope.Rent(prefab, new CarSpawnData(new Vector2Int(4, 5), colors[1]), parent.transform, Vector3.right, Quaternion.identity);
            Check(reused == car && reused.Cell == new Vector2Int(4, 5) && reused.ColorDefinition == colors[1] && reused.IsPathAvailable,
                "Reuse retained old cell/color/darkness.");
            Check(reused.VisualRoot.localPosition == position && reused.VisualRoot.localRotation == rotation && reused.VisualRoot.localScale == scale,
                "VisualRoot rest pose was not restored.");
            Check(renderers.Select((r, i) => r.enabled == enabled[i]).All(v => v) && colliders.Select((c, i) => c.enabled == colliderEnabled[i]).All(v => v), "Renderer/collider state leaked.");
            var block = new MaterialPropertyBlock(); var body = (Renderer[])typeof(CarView).GetField("bodyRenderers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(car);
            body[0].GetPropertyBlock(block); var expected = colors[1].BodyMaterial != null ? Color.white : colors[1].DisplayColor;
            Check(block.GetColor("_BaseColor") == expected && (colors[1].BodyMaterial == null || body[0].sharedMaterial == colors[1].BodyMaterial), "New material/tint was not applied.");
            reused.VisualRoot.localPosition = position + Vector3.right;
            oldPose.Restore(); Check(reused.VisualRoot.localPosition == position + Vector3.right, "Stale pose restored into a new lease.");
            scope.Clear(); await Task.Delay(100);
            Check(pool.GetActiveCount(prefab) == baseline && pool.GetTotalCreated(prefab) == created, "Lifecycle test leaked/allocated cars.");
            return new { passed = true, checks, colorAndMaterial = true, visualRoot = true, smoke = true, tweens = true, colliders = true, stalePoseSafe = true };
        }
        finally { scope.Dispose(); UnityEngine.Object.Destroy(parent); }
    }
    public static async Task<object> SceneCycle()
    {
        if (!Get<SceneFlowController>().TryPlay(0)) throw new Exception("Could not reload Gameplay.");
        await Wait(() => Get<BoardInteractionController>() != null && !Get<SceneFlowController>().IsLoading);
        var board = Get<BoardInteractionController>(); var pool = Get<PoolService>(); var prefab = board.Setup.VisualConfig.CarPrefab;
        var candidate = board.State.Cars.First(c => new BoardPathfinder().TryFindPath(board.State, c.Cell, out _));
        board.SelectCar(board.GetCarView(candidate.Cell)); await Wait(() => board.RunState != BoardInteractionState.Resolving);
        if (board.Queue.Count != 1) throw new Exception("Expected a queued car before leaving.");
        var rented = UnityEngine.Object.FindObjectsByType<CarView>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(c => c.TryGetComponent<PooledInstance>(out var item) && item.IsRented).ToArray();
        if (rented.Length != pool.GetActiveCount(prefab)) throw new Exception("Orphan car before Home.");
        if (!Get<SceneFlowController>().TryHome()) throw new Exception("Could not leave Gameplay.");
        await Wait(() => Get<TTT.UI.Menu.MenuView>() != null); await Task.Delay(50);
        if (pool != null || rented.Any(c => c != null) || UnityEngine.Object.FindObjectsByType<PooledInstance>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length != 0)
            throw new Exception("Scene unload retained board/queue/pool objects.");
        return new { passed = true, boardAndQueueReleased = true, unloadedCars = rented.Length, sceneScoped = true };
    }
}
