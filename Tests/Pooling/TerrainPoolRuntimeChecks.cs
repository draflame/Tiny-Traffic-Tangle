using System;
using System.Linq;
using System.Threading.Tasks;
using DG.Tweening;
using TTT.Data;
using TTT.Gameplay;
using TTT.Gameplay.Economy;
using TTT.Level;
using TTT.Navigation;
using TTT.Pooling;
using TTT.Presentation;
using UnityEditor;
using UnityEngine;

// Scene fixture: back up JSON + .bak before Play; stop Play and restore both afterward.
public static class TerrainPoolRuntimeChecks
{
    private static T Get<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();
    private static void Require(bool value, string text) { if (!value) throw new Exception(text); }
    private static async Task Wait(Func<bool> ready)
    {
        var end = Time.realtimeSinceStartup + 20;
        while (!ready()) { Require(Time.realtimeSinceStartup < end, "Terrain pool check timed out."); await Task.Delay(15); }
    }
    private static void Ref(UnityEngine.Object obj, string field, UnityEngine.Object value)
    { var so = new SerializedObject(obj); so.FindProperty(field).objectReferenceValue = value; so.ApplyModifiedPropertiesWithoutUndo(); }
    private static bool Near(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < .000001f;

    private static void Geometry(BoardInteractionController board, PoolService pool)
    {
        var level = board.Setup.Level; var visual = board.Setup.VisualConfig; var geometry = new BoardGeometry(level, visual.CellSize);
        var root = board.Generator.GeneratedRoot; var terrain = root.Find("Terrain"); var borders = root.Find("Borders");
        bool Floor(Vector2Int cell) => level.Contains(cell) && level.GetCell(cell) == CellType.Floor;
        var floors = 0; var adjacencies = 0;
        for (var y = 0; y < level.Height; y++) for (var x = 0; x < level.Width; x++)
        {
            var cell = new Vector2Int(x, y); if (!Floor(cell)) continue; floors++;
            if (Floor(cell + Vector2Int.right)) adjacencies++;
            if (Floor(cell + Vector2Int.up)) adjacencies++;
        }
        var expectedBorders = floors * 4 - adjacencies * 2 - level.ExitCells.Count;
        var total = (level.Width + visual.WallPadding * 2) * (level.Height + visual.WallPadding);
        Require(terrain.childCount == total && borders.childCount == expectedBorders, "Terrain/perimeter count is wrong.");
        Require(pool.GetActiveCount(visual.FloorPrefab) == floors && pool.GetActiveCount(visual.WallPrefab) == total - floors
            && pool.GetActiveCount(visual.BorderPrefab) == expectedBorders && board.Generator.RentedTerrainCount == total + expectedBorders,
            "Active terrain leases differ from the generated board.");
        foreach (Transform tile in terrain)
        {
            var parts = tile.name.Split('_'); var cell = new Vector2Int(int.Parse(parts[1]), int.Parse(parts[2])); var floor = Floor(cell);
            var prefab = floor ? visual.FloorPrefab : visual.WallPrefab;
            var expectedScale = Vector3.Scale(prefab.transform.localScale, new Vector3(visual.CellSize.x, 1, visual.CellSize.y));
            Require(parts[0] == (floor ? "Floor" : "Wall") && Near(tile.localPosition, geometry.CellToLocal(cell))
                && Near(tile.localScale, expectedScale) && Quaternion.Angle(tile.localRotation, prefab.transform.localRotation) < .001f,
                "Reused tile retained old pose/scale/type.");
            Require(tile.GetComponent<PooledInstance>().IsRented && tile.gameObject.activeInHierarchy, "Tile is not an active rental.");
        }
        foreach (Transform edge in borders)
        {
            var parts = edge.name.Split('_'); var cell = new Vector2Int(int.Parse(parts[1]), int.Parse(parts[2]));
            var direction = new Vector2Int(int.Parse(parts[3]), int.Parse(parts[4])); var horizontal = direction.y != 0;
            var position = geometry.CellToLocal(cell) + new Vector3(direction.x * visual.CellSize.x / 2, visual.BorderHeight / 2, direction.y * visual.CellSize.y / 2);
            var size = new Vector3(horizontal ? visual.CellSize.x + visual.BorderWidth : visual.BorderWidth, visual.BorderHeight,
                horizontal ? visual.BorderWidth : visual.CellSize.y + visual.BorderWidth);
            Require(Floor(cell) && !Floor(cell + direction) && !(direction == Vector2Int.down && level.ExitCells.Contains(cell)), "Border blocks an exit or crosses floor.");
            Require(Near(edge.localPosition, position) && Near(edge.localScale, size) && Quaternion.Angle(edge.localRotation, Quaternion.identity) < .001f
                && edge.GetComponent<PooledInstance>().IsRented, "Reused border retained another orientation/scale.");
        }
    }
    public static async Task<object> Run()
    {
        Require(Application.isPlaying, "Back up the save and enter Play first.");
        EconomyHost.Instance.Lives.SetCountForDebug(5, out _);
        if (Get<BoardInteractionController>() == null)
        {
            Require(Get<SceneFlowController>().TryPlay(0), "Gameplay launch failed.");
            await Wait(() => Get<BoardInteractionController>() != null && Get<LevelCatalogLoader>().CurrentLevelIndex >= 0);
        }
        var board = Get<BoardInteractionController>(); var generator = board.Generator; var loader = Get<LevelCatalogLoader>(); var pool = Get<PoolService>();
        var originalVisual = board.Setup.VisualConfig; var alternate = UnityEngine.Object.Instantiate(originalVisual);
        var settings = new SerializedObject(alternate); settings.FindProperty("cellSize").vector2Value = new Vector2(1.35f, 2.2f);
        settings.FindProperty("borderWidth").floatValue = .17f; settings.FindProperty("borderHeight").floatValue = .2f; settings.ApplyModifiedPropertiesWithoutUndo();
        var prefabs = new[] { originalVisual.FloorPrefab, originalVisual.WallPrefab, originalVisual.BorderPrefab };
        var created = prefabs.Select(pool.GetTotalCreated).ToArray(); var checks = 0; var boards = 0; var scale = Time.timeScale; LevelData fixture = null;
        void Check(bool value, string message) { Require(value, message); checks++; }
        try
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ScriptableObjects/Levels/LevelCatalog.asset");
            for (var i = 0; i < catalog.Count; i++)
                foreach (var visual in new[] { originalVisual, alternate })
                {
                    Ref(board.Setup, "visualConfig", visual);
                    Check(loader.TryLoadLevel(i, out _), "Catalog load failed."); Geometry(board, pool); boards++;
                    var old = generator.GeneratedRoot.GetComponentsInChildren<TerrainPoolLifecycle>().Select(t => t.GetComponent<PooledInstance>().CurrentLease).ToArray();
                    generator.Generate(); Geometry(board, pool); boards++;
                    Check(old.All(l => !l.IsValid), "Reset retained old generation leases.");
                }
            Ref(board.Setup, "visualConfig", originalVisual);
            var currentRoot = generator.GeneratedRoot; var session = board.Session;
            var invalid = UnityEngine.Object.Instantiate(board.Setup.Level);
            invalid.SetLayout(invalid.Width, invalid.Height, new CellType[invalid.Width * invalid.Height], invalid.Cars.ToArray(), Array.Empty<Vector2Int>());
            var rejected = false; try { generator.Generate(invalid); } catch (InvalidOperationException) { rejected = true; }
            UnityEngine.Object.Destroy(invalid);
            Check(rejected && board.Session == session && generator.GeneratedRoot == currentRoot, "Invalid generation replaced the current board.");
            var baseline = prefabs.Select(pool.GetActiveCount).ToArray(); var parent = new GameObject("StagedTerrainFixture");
            try
            {
                using (var staged = new TerrainViewScope(pool))
                {
                    staged.Rent(prefabs[0], parent.transform, "StagedFloor", Vector3.zero, Quaternion.identity, Vector3.one);
                    staged.Rent(parent, parent.transform, "Unregistered", Vector3.zero, Quaternion.identity, Vector3.one);
                }
            }
            catch (InvalidOperationException) { rejected = true; }
            finally { UnityEngine.Object.Destroy(parent); }
            Check(prefabs.Select(pool.GetActiveCount).SequenceEqual(baseline) && board.Session == session, "Failed staged scope leaked or touched the live board.");
            generator.Clear(); Check(prefabs.All(p => pool.GetActiveCount(p) == 0) && generator.RentedTerrainCount == 0, "Clear retained terrain leases.");
            Require(loader.TryLoadLevel(0, out _), "Could not prepare Next Level fixture.");
            fixture = UnityEngine.Object.Instantiate(board.Setup.Level); fixture.hideFlags = HideFlags.DontSave;
            var color = fixture.Cars[0].Color;
            fixture.SetLayout(3, 2, new[] { CellType.Floor, CellType.Floor, CellType.Floor, CellType.Wall, CellType.Wall, CellType.Wall },
                Enumerable.Range(0, 3).Select(x => new CarSpawnData(new Vector2Int(x, 0), color)).ToArray(), Enumerable.Range(0, 3).Select(x => new Vector2Int(x, 0)).ToArray());
            generator.Generate(fixture); Time.timeScale = 4;
            for (var x = 0; x < 3; x++) { board.SelectCar(board.GetCarView(new Vector2Int(x, 0))); await Wait(() => board.RunState != BoardInteractionState.Resolving); }
            Check(board.RunState == BoardInteractionState.Won && Get<LevelRewardController>().RewardSettled, "Win fixture failed.");
            var beforeNext = generator.GeneratedRoot.GetComponentsInChildren<TerrainPoolLifecycle>().Select(t => t.GetComponent<PooledInstance>().CurrentLease).ToArray();
            var view = Get<TTT.UI.LevelResultView>(); var button = (UnityEngine.UI.Button)new SerializedObject(view).FindProperty("nextLevelButton").objectReferenceValue;
            Check(button.gameObject.activeInHierarchy && button.IsInteractable(), "Next Level button unavailable."); button.onClick.Invoke();
            await Wait(() => loader.CurrentLevelIndex == 1); Geometry(board, pool);
            Check(beforeNext.All(l => !l.IsValid) && board.RunState == BoardInteractionState.Ready, "Next did not return old terrain/start the new level.");
            Check(prefabs.Select(pool.GetTotalCreated).SequenceEqual(created), "Warm catalog/reset/Next created additional terrain instances.");
            return new { passed = true, checks, boardsValidated = boards, floorCreated = created[0], wallCreated = created[1], borderCreated = created[2],
                createdAfter = prefabs.Select(pool.GetTotalCreated).ToArray(), nextViaWinButton = true, alternateCellSize = true, rollback = true };
        }
        finally
        {
            Time.timeScale = scale; Ref(board.Setup, "visualConfig", originalVisual);
            UnityEngine.Object.Destroy(alternate); if (fixture != null) UnityEngine.Object.Destroy(fixture);
        }
    }
    public static async Task<object> Lifecycle()
    {
        var board = Get<BoardInteractionController>(); var pool = Get<PoolService>(); var visual = board.Setup.VisualConfig;
        var prefabs = new[] { visual.FloorPrefab, visual.WallPrefab, visual.BorderPrefab }; var parent = new GameObject("TerrainLifecycleFixture"); var checks = 0;
        try
        {
            foreach (var prefab in prefabs)
            {
                var baseline = pool.GetActiveCount(prefab); var created = pool.GetTotalCreated(prefab);
                GameObject item; PoolLease old;
                using (var scope = new TerrainViewScope(pool))
                {
                    item = scope.Rent(prefab, parent.transform, "DirtyTerrain", Vector3.one, Quaternion.Euler(0, 30, 0), new Vector3(3, 4, 5)); old = item.GetComponent<PooledInstance>().CurrentLease;
                    var renderer = item.GetComponentInChildren<Renderer>(); var block = new MaterialPropertyBlock(); block.SetColor("_BaseColor", Color.red); renderer.SetPropertyBlock(block); renderer.enabled = false;
                    renderer.sharedMaterial = visual.WallPrefab.GetComponentInChildren<Renderer>().sharedMaterial;
                    foreach (var collider in item.GetComponentsInChildren<Collider>()) collider.enabled = !collider.enabled;
                    var tween = item.transform.DOScale(Vector3.zero, 5); scope.Dispose();
                    Require(!old.IsValid && !tween.IsActive(), "Terrain return retained lease/tween."); checks++;
                }
                using (var next = new TerrainViewScope(pool))
                {
                    var reused = next.Rent(prefab, parent.transform, "ReusedTerrain", Vector3.right, Quaternion.identity, new Vector3(.1f, .2f, 2.3f));
                    var renderer = reused.GetComponentInChildren<Renderer>(); var block = new MaterialPropertyBlock(); renderer.GetPropertyBlock(block);
                    var originalRenderer = prefab.GetComponentInChildren<Renderer>();
                    Require(reused == item && !old.IsValid && Near(reused.transform.localPosition, Vector3.right) && Near(reused.transform.localScale, new Vector3(.1f, .2f, 2.3f))
                        && Quaternion.Angle(reused.transform.localRotation, Quaternion.identity) < .001f, "Reused terrain retained transform or accumulated scale."); checks++;
                    Require(renderer.enabled == originalRenderer.enabled && renderer.sharedMaterials.SequenceEqual(originalRenderer.sharedMaterials) && block.isEmpty,
                        "Terrain retained old render/material/tint."); checks++;
                    Require(reused.GetComponentsInChildren<Collider>().Select(c => c.enabled).SequenceEqual(prefab.GetComponentsInChildren<Collider>().Select(c => c.enabled)), "Terrain retained collider state."); checks++;
                }
                await Task.Delay(20);
                Require(pool.GetActiveCount(prefab) == baseline && pool.GetTotalCreated(prefab) == created, "Terrain lifecycle leaked/allocated instances."); checks++;
            }
            return new { passed = true, checks, allThreePrefabs = true, scaleReset = true, materialReset = true, colliderReset = true, tweenCleanup = true };
        }
        finally { UnityEngine.Object.Destroy(parent); }
    }
    public static async Task<object> SceneCycle()
    {
        var generator = Get<BoardGenerator>(); var pool = Get<PoolService>();
        var active = generator.GeneratedRoot.GetComponentsInChildren<TerrainPoolLifecycle>().ToArray();
        Require(Get<SceneFlowController>().TryHome(), "Home refused.");
        await Wait(() => Get<TTT.UI.Menu.MenuView>() != null); await Task.Delay(50);
        Require(pool == null && active.All(t => t == null) && UnityEngine.Object.FindObjectsByType<PooledInstance>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length == 0,
            "Scene unload left terrain/pool objects.");
        return new { passed = true, sceneScoped = true, releasedTerrainObjects = active.Length };
    }
}
