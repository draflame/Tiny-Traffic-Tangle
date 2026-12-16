using System;
using TTT.Data;
using TTT.Presentation;
using UnityEngine;

namespace TTT.Level
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(LevelSetup), typeof(BoardGenerator))]
    public sealed class BoardLayoutController : MonoBehaviour
    {
        [SerializeField] private BoardLayoutConfig config;
        [SerializeField] private QueueView queueView;

        public bool IsConfigured => config != null && queueView != null && queueView.IsConfigured;
        public BoardGeometry Geometry { get; private set; }
        public float TransitLaneZ { get; private set; }
        public float QueueCenterZ { get; private set; }
        public float CarTurnRadius { get; private set; }
        public Vector2 QueueHalfSize { get; private set; }
        public event Action LayoutChanged;

        private void OnEnable()
        {
            GetComponent<BoardGenerator>().BoardGenerated += OnBoardGenerated;
            var setup = GetComponent<LevelSetup>();
            if (IsConfigured && setup.Level != null && setup.VisualConfig != null && setup.BoardRoot != null) ApplyLayout();
        }

        private void OnDisable() => GetComponent<BoardGenerator>().BoardGenerated -= OnBoardGenerated;

        private void OnBoardGenerated()
        {
            if (!IsConfigured) return;
            ApplyLayout();
            if (!Application.isPlaying) queueView.Build(TTT.Gameplay.GameRules.QueueCapacity);
        }

        [ContextMenu("Apply Board Layout")]
        public void ApplyLayout()
        {
            if (!IsConfigured) throw new InvalidOperationException("Board layout config and queue view are required.");
            var setup = GetComponent<LevelSetup>();
            Geometry = new BoardGeometry(setup.Level, setup.VisualConfig.CellSize);
            var car = PlanarFootprint.Measure(setup.VisualConfig.CarPrefab);
            var slot = PlanarFootprint.Measure(queueView.SlotPrefab);
            CarTurnRadius = car.TurnRadius;
            var boardClearance = car.TurnRadius + config.SafetyMargin + setup.VisualConfig.BorderWidth * 0.5f;
            TransitLaneZ = Geometry.BottomEdgeZ - boardClearance;
            var queueHalfLength = Mathf.Max(car.HalfLength, slot.HalfLength);
            QueueHalfSize = new Vector2((TTT.Gameplay.GameRules.QueueCapacity - 1) * queueView.SlotSpacing * 0.5f
                + Mathf.Max(car.HalfWidth, slot.HalfWidth), queueHalfLength);
            var laneToQueue = car.TurnRadius + queueHalfLength + config.SafetyMargin;
            QueueCenterZ = Mathf.Min(TransitLaneZ - laneToQueue,
                Geometry.BottomEdgeZ - config.MinimumQueueGap - queueHalfLength);

            queueView.transform.SetParent(setup.BoardRoot, false);
            queueView.transform.localPosition = new Vector3(0f, 0f, QueueCenterZ);
            queueView.transform.localRotation = Quaternion.identity;
            queueView.transform.localScale = Vector3.one;
            LayoutChanged?.Invoke();
        }
    }
}
