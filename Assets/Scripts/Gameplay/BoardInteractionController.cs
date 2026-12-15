using System;
using System.Collections.Generic;
using TTT.Level;
using TTT.Presentation;
using UnityEngine;

namespace TTT.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoardGenerator))]
    public sealed class BoardInteractionController : MonoBehaviour
    {
        [SerializeField] private BoardPathView pathView;
        private BoardGenerator generator;
        private readonly BoardPathfinder pathfinder = new BoardPathfinder();
        private IReadOnlyList<Vector2Int> selectedPath = Array.Empty<Vector2Int>();

        public BoardState State { get; private set; }
        public CarView SelectedCar { get; private set; }
        public CarSelectionStatus SelectionStatus { get; private set; }
        public IReadOnlyList<Vector2Int> SelectedPath => selectedPath;

        private void OnEnable()
        {
            generator = GetComponent<BoardGenerator>();
            generator.BoardGenerated += ResetBoard;
            generator.BoardCleared += ClearBoard;
            if (generator.GeneratedRoot != null) ResetBoard();
        }

        private void OnDisable()
        {
            generator.BoardGenerated -= ResetBoard;
            generator.BoardCleared -= ClearBoard;
            ClearBoard();
        }

        private void ResetBoard()
        {
            ClearBoard();
            State = new BoardState(GetComponent<LevelSetup>().Level);
        }

        private void ClearBoard()
        {
            ClearSelection();
            State = null;
        }

        public void ClearSelection()
        {
            if (SelectedCar != null && SelectedCar.TryGetComponent<CarSelectionFeedback>(out var feedback))
                feedback.ResetFeedback();
            if (pathView != null) pathView.Clear();
            SelectedCar = null;
            SelectionStatus = CarSelectionStatus.None;
            selectedPath = Array.Empty<Vector2Int>();
        }

        public void SelectCar(CarView car)
        {
            ClearSelection();
            if (State == null || car == null || generator.GeneratedRoot == null
                || !car.transform.IsChildOf(generator.GeneratedRoot) || !State.IsOccupied(car.Cell)) return;

            SelectedCar = car;
            if (pathfinder.TryFindPath(State, car.Cell, out var path))
            {
                SelectionStatus = CarSelectionStatus.PathAvailable;
                selectedPath = path.AsReadOnly();
                if (pathView != null) pathView.Show(selectedPath, generator);
                return;
            }

            SelectionStatus = CarSelectionStatus.Blocked;
            if (car.TryGetComponent<CarSelectionFeedback>(out var feedback)) feedback.ShowBlocked();
        }
    }
}
