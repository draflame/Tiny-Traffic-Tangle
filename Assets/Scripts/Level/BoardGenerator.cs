using System;
using System.Collections.Generic;
using TTT.Data;
using TTT.Presentation;
using TTT.Validation;
using TTT.Pooling;
using UnityEngine;

namespace TTT.Level
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(LevelSetup))]
    public sealed class BoardGenerator : MonoBehaviour
    {
        [SerializeField] private bool generateOnStart = true;
        [SerializeField, HideInInspector] private Transform generatedRoot;
        private bool generatedInPlayMode;
        [SerializeField] private PoolService poolService;
        private CarViewScope carScope;
        private TerrainViewScope terrainScope;

        public Transform GeneratedRoot => generatedRoot;
        public int RentedCarCount => carScope?.ActiveCount ?? 0;
        public int RentedTerrainCount => terrainScope?.ActiveCount ?? 0;
        public event Action BoardGenerated;
        public event Action BoardCleared;

        private void Start()
        {
            if (generateOnStart && !generatedInPlayMode) Generate();
        }

        [ContextMenu("Generate Board")]
        public void Generate()
        {
            Generate(GetComponent<LevelSetup>().Level);
        }

        public void Generate(LevelData level)
        {
            var setup = GetComponent<LevelSetup>();
            var errors = LevelDataValidator.Validate(level);
            errors.AddRange(BoardVisualConfigValidator.Validate(setup.VisualConfig));
            if (setup.BoardRoot == null) errors.Add("Board root is missing.");
            if (Application.isPlaying && (setup.VisualConfig == null || poolService == null || !poolService.IsRegistered(setup.VisualConfig.CarPrefab)))
                errors.Add("Car prefab must be registered in the board PoolService.");
            if (Application.isPlaying && setup.VisualConfig != null && (poolService == null
                || !poolService.IsRegistered(setup.VisualConfig.FloorPrefab) || !poolService.IsRegistered(setup.VisualConfig.WallPrefab)
                || !poolService.IsRegistered(setup.VisualConfig.BorderPrefab)))
                errors.Add("Floor, wall and border prefabs must be registered in the board PoolService.");
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));

            // Build before replacing the previous board so a failed generation keeps the preview.
            var nextRoot = new GameObject("PendingBoard").transform;
            nextRoot.SetParent(setup.BoardRoot, false);
            var nextCars = Application.isPlaying ? new CarViewScope(poolService) : null;
            var nextTerrain = Application.isPlaying ? new TerrainViewScope(poolService) : null;
            try
            {
                BuildTerrain(level, setup.VisualConfig, CreateGroup("Terrain", nextRoot), nextTerrain);
                BuildBorders(level, setup.VisualConfig, CreateGroup("Borders", nextRoot), nextTerrain);
                BuildCarViews(level.Cars, level, setup.VisualConfig, CreateGroup("Cars", nextRoot), nextCars);
            }
            catch
            {
                nextCars?.Dispose(); nextTerrain?.Dispose(); Release(nextRoot.gameObject);
                throw;
            }

            try { Clear(); }
            catch { nextCars?.Dispose(); nextTerrain?.Dispose(); Release(nextRoot.gameObject); throw; }
            setup.SetLevel(level);
            nextRoot.name = "GeneratedBoard";
            generatedRoot = nextRoot;
            carScope = nextCars;
            terrainScope = nextTerrain;
            if (Application.isPlaying) generatedInPlayMode = true;
            BoardGenerated?.Invoke();
            EditorPreviewPersistence.Record(this);
        }

        [ContextMenu("Clear Board")]
        public void Clear()
        {
            if (generatedRoot == null)
            {
                var boardRoot = GetComponent<LevelSetup>().BoardRoot;
                if (boardRoot != null) generatedRoot = boardRoot.Find("GeneratedBoard");
            }
            if (generatedRoot == null && carScope == null && terrainScope == null) return;
            try { BoardCleared?.Invoke(); } // Cancel all old animations before returning leases.
            finally
            {
                carScope?.Dispose(); carScope = null;
                terrainScope?.Dispose(); terrainScope = null;
                if (generatedRoot != null) Release(generatedRoot.gameObject);
                generatedRoot = null;
            }
            EditorPreviewPersistence.Record(this);
        }

        public Vector3 CellToLocal(Vector2Int cell)
        {
            var setup = GetComponent<LevelSetup>();
            return GetPosition(cell, setup.Level, setup.VisualConfig);
        }

        private static Transform CreateGroup(string name, Transform parent)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private static Vector3 GetPosition(Vector2Int cell, LevelData level, BoardVisualConfig config)
        {
            return new BoardGeometry(level, config.CellSize).CellToLocal(cell);
        }

        private static bool IsFloor(Vector2Int cell, LevelData level)
        {
            return level.Contains(cell) && level.GetCell(cell) == CellType.Floor;
        }

        private static void BuildTerrain(LevelData level, BoardVisualConfig config, Transform parent, TerrainViewScope scope)
        {
            var padding = config.WallPadding;
            for (var y = 0; y < level.Height + padding; y++)
            {
                for (var x = -padding; x < level.Width + padding; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var floor = IsFloor(cell, level);
                    var prefab = floor ? config.FloorPrefab : config.WallPrefab;
                    var scale = Vector3.Scale(prefab.transform.localScale, new Vector3(config.CellSize.x, 1f, config.CellSize.y));
                    CreateTerrainView(scope, prefab, parent, $"{(floor ? "Floor" : "Wall")}_{x}_{y}",
                        GetPosition(cell, level, config), prefab.transform.localRotation, scale);
                }
            }
        }

        private static void BuildBorders(LevelData level, BoardVisualConfig config, Transform parent, TerrainViewScope scope)
        {
            var directions = new[] { Vector2Int.left, Vector2Int.right, Vector2Int.up, Vector2Int.down };
            var exits = new HashSet<Vector2Int>(level.ExitCells);
            for (var y = 0; y < level.Height; y++)
            {
                for (var x = 0; x < level.Width; x++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!IsFloor(cell, level)) continue;
                    foreach (var direction in directions)
                    {
                        if (IsFloor(cell + direction, level)) continue;
                        if (direction == Vector2Int.down && exits.Contains(cell)) continue;
                        AddBorder(cell, direction, level, config, parent, scope);
                    }
                }
            }

        }

        private static void AddBorder(Vector2Int cell, Vector2Int direction,
            LevelData level, BoardVisualConfig config, Transform parent, TerrainViewScope scope)
        {
            var horizontal = direction.y != 0;
            var position = GetPosition(cell, level, config) + new Vector3(
                direction.x * config.CellSize.x * 0.5f, config.BorderHeight * 0.5f,
                direction.y * config.CellSize.y * 0.5f);
            // Half-width end caps meet at both convex and concave corners.
            var scale = new Vector3(
                horizontal ? config.CellSize.x + config.BorderWidth : config.BorderWidth,
                config.BorderHeight,
                horizontal ? config.BorderWidth : config.CellSize.y + config.BorderWidth);
            CreateTerrainView(scope, config.BorderPrefab, parent, $"Border_{cell.x}_{cell.y}_{direction.x}_{direction.y}",
                position, Quaternion.identity, scale);
        }

        private static GameObject CreateTerrainView(TerrainViewScope scope, GameObject prefab, Transform parent,
            string name, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if (Application.isPlaying)
            {
                if (scope == null) throw new InvalidOperationException("No active terrain pool scope.");
                return scope.Rent(prefab, parent, name, position, rotation, scale);
            }
            var instance = Instantiate(prefab, parent, false); instance.name = name;
            instance.transform.SetLocalPositionAndRotation(position, rotation); instance.transform.localScale = scale;
            return instance;
        }

        public void RebuildCarViews(IEnumerable<CarSpawnData> cars)
        {
            var parent = generatedRoot.Find("Cars");
            var children = new List<Transform>();
            foreach (Transform child in parent) children.Add(child);
            carScope?.Clear();
            foreach (var child in children) if (child != null) ReturnCarView(child.GetComponent<CarView>());
            var setup = GetComponent<LevelSetup>();
            BuildCarViews(cars, setup.Level, setup.VisualConfig, parent, carScope);
        }

        private static void BuildCarViews(IEnumerable<CarSpawnData> cars, LevelData level, BoardVisualConfig config, Transform parent, CarViewScope scope)
        {
            foreach (var spawn in cars)
            {
                CreateCarView(scope, config.CarPrefab, spawn, parent, GetPosition(spawn.Cell, level, config), config.CarPrefab.transform.localRotation);
            }
        }

        public CarView CreateCarView(CarSpawnData spawn, Transform parent, Vector3 localPosition, Quaternion localRotation)
            => CreateCarView(carScope, GetComponent<LevelSetup>().VisualConfig.CarPrefab, spawn, parent, localPosition, localRotation);

        private static CarView CreateCarView(CarViewScope scope, GameObject prefab, CarSpawnData spawn, Transform parent, Vector3 position, Quaternion rotation)
        {
            if (Application.isPlaying)
            {
                if (scope == null) throw new InvalidOperationException("No active car pool scope.");
                return scope.Rent(prefab, spawn, parent, position, rotation);
            }
            var instance = Instantiate(prefab, parent, false);
            instance.name = $"Car_{spawn.Color.name}_{spawn.Cell.x}_{spawn.Cell.y}";
            instance.transform.SetLocalPositionAndRotation(position, rotation);
            var car = instance.GetComponent<CarView>(); car.Initialize(spawn); return car;
        }

        public void ReturnCarView(CarView car)
        {
            if (car == null || (carScope != null && carScope.Return(car))) return;
            if (car.TryGetComponent<PooledInstance>(out var instance) && instance.IsPoolOwned) return;
            Release(car.gameObject); // Editor preview or an unpooled preview inherited on entering Play.
        }

        private void OnDestroy() { carScope?.Dispose(); carScope = null; terrainScope?.Dispose(); terrainScope = null; }

        private static void Release(GameObject target)
        {
            target.SetActive(false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
