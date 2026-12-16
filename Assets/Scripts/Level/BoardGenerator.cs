using System;
using System.Collections.Generic;
using TTT.Data;
using TTT.Presentation;
using TTT.Validation;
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

        public Transform GeneratedRoot => generatedRoot;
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
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));

            // Build before replacing the previous board so a failed generation keeps the preview.
            var nextRoot = new GameObject("GeneratedBoard").transform;
            nextRoot.SetParent(setup.BoardRoot, false);
            try
            {
                BuildTerrain(level, setup.VisualConfig, CreateGroup("Terrain", nextRoot));
                BuildBorders(level, setup.VisualConfig, CreateGroup("Borders", nextRoot));
                BuildCars(level, setup.VisualConfig, CreateGroup("Cars", nextRoot));
            }
            catch
            {
                Release(nextRoot.gameObject);
                throw;
            }

            setup.SetLevel(level);
            Clear();
            generatedRoot = nextRoot;
            if (Application.isPlaying) generatedInPlayMode = true;
            BoardGenerated?.Invoke();
        }

        [ContextMenu("Clear Board")]
        public void Clear()
        {
            if (generatedRoot == null) return;
            Release(generatedRoot.gameObject);
            generatedRoot = null;
            BoardCleared?.Invoke();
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
            return new Vector3((cell.x - (level.Width - 1) * 0.5f) * config.CellSize.x,
                0f, (cell.y - (level.Height - 1) * 0.5f) * config.CellSize.y);
        }

        private static bool IsFloor(Vector2Int cell, LevelData level)
        {
            return level.Contains(cell) && level.GetCell(cell) == CellType.Floor;
        }

        private static void BuildTerrain(LevelData level, BoardVisualConfig config, Transform parent)
        {
            var padding = config.WallPadding;
            var exits = new HashSet<Vector2Int>(level.ExitCells);
            for (var y = -padding; y < level.Height + padding; y++)
            {
                for (var x = -padding; x < level.Width + padding; x++)
                {
                    var cell = new Vector2Int(x, y);
                    // Carry the exit lane through the decorative padding to the shared road.
                    var floor = IsFloor(cell, level) || (y < 0 && exits.Contains(new Vector2Int(x, 0)));
                    var tile = Instantiate(floor ? config.FloorPrefab : config.WallPrefab, parent, false);
                    tile.name = $"{(floor ? "Floor" : "Wall")}_{x}_{y}";
                    tile.transform.localPosition = GetPosition(cell, level, config);
                    tile.transform.localScale = Vector3.Scale(tile.transform.localScale,
                        new Vector3(config.CellSize.x, 1f, config.CellSize.y));
                }
            }
        }

        private static void BuildBorders(LevelData level, BoardVisualConfig config, Transform parent)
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
                        AddBorder(cell, direction, level, config, parent);
                    }
                }
            }

            // Continue both sides of each exit lane across the decorative wall padding.
            foreach (var exit in exits)
            {
                for (var y = -config.WallPadding; y < 0; y++)
                {
                    var cell = new Vector2Int(exit.x, y);
                    if (!exits.Contains(exit + Vector2Int.left))
                        AddBorder(cell, Vector2Int.left, level, config, parent);
                    if (!exits.Contains(exit + Vector2Int.right))
                        AddBorder(cell, Vector2Int.right, level, config, parent);
                }
            }
        }

        private static void AddBorder(Vector2Int cell, Vector2Int direction,
            LevelData level, BoardVisualConfig config, Transform parent)
        {
            var horizontal = direction.y != 0;
            var edge = Instantiate(config.BorderPrefab, parent, false);
            edge.name = $"Border_{cell.x}_{cell.y}_{direction.x}_{direction.y}";
            edge.transform.localPosition = GetPosition(cell, level, config) + new Vector3(
                direction.x * config.CellSize.x * 0.5f, config.BorderHeight * 0.5f,
                direction.y * config.CellSize.y * 0.5f);
            edge.transform.localRotation = Quaternion.identity;
            // Half-width end caps meet at both convex and concave corners.
            edge.transform.localScale = new Vector3(
                horizontal ? config.CellSize.x + config.BorderWidth : config.BorderWidth,
                config.BorderHeight,
                horizontal ? config.BorderWidth : config.CellSize.y + config.BorderWidth);
        }

        private static void BuildCars(LevelData level, BoardVisualConfig config, Transform parent)
        {
            foreach (var spawn in level.Cars)
            {
                var car = Instantiate(config.CarPrefab, parent, false);
                car.name = $"Car_{spawn.Color.name}_{spawn.Cell.x}_{spawn.Cell.y}";
                car.transform.localPosition = GetPosition(spawn.Cell, level, config);
                car.GetComponent<CarView>().Initialize(spawn);
            }
        }

        private static void Release(GameObject target)
        {
            target.SetActive(false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
