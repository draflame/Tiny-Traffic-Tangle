using System;
using System.Collections.Generic;
using System.Collections;
using TTT.Level;
using TTT.Presentation;
using UnityEngine;

namespace TTT.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoardGenerator), typeof(CarMoveAnimator), typeof(BoardLayoutController))]
    public sealed class BoardInteractionController : MonoBehaviour
    {
        [SerializeField] private QueueView queueView;
        private BoardGenerator generator;
        private readonly BoardPathfinder pathfinder = new BoardPathfinder();
        private readonly CarRouteBuilder routeBuilder = new CarRouteBuilder();
        private IReadOnlyList<Vector2Int> selectedPath = Array.Empty<Vector2Int>();
        private CarView[] boardCars = Array.Empty<CarView>();

        public BoardState State { get; private set; }
        public QueueState Queue { get; private set; }
        public BoardInteractionState RunState { get; private set; }
        public event Action<BoardInteractionState> RunStateChanged;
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
            if (Application.isPlaying) ClearBoard();
            else ClearSelection();
        }

        private void ResetBoard()
        {
            ClearBoard();
            State = new BoardState(GetComponent<LevelSetup>().Level);
            Queue = new QueueState(GameRules.QueueCapacity);
            if (queueView != null)
            {
                if (TryGetComponent<BoardLayoutController>(out var layout) && layout.IsConfigured) layout.ApplyLayout();
                queueView.Build(Queue.Capacity);
            }
            boardCars = generator.GeneratedRoot.GetComponentsInChildren<CarView>();
            RefreshCarAvailability();
        }

        private void ClearBoard()
        {
            StopAllCoroutines();
            GetComponent<CarMoveAnimator>().ClearEffects();
            ClearSelection();
            if (queueView != null) queueView.Clear();
            State = null;
            Queue = null;
            boardCars = Array.Empty<CarView>();
            SetRunState(BoardInteractionState.Ready);
        }

        public void ClearSelection()
        {
            if (SelectedCar != null && SelectedCar.TryGetComponent<CarSelectionFeedback>(out var feedback))
                feedback.ResetFeedback();
            SelectedCar = null;
            SelectionStatus = CarSelectionStatus.None;
            selectedPath = Array.Empty<Vector2Int>();
        }

        public void SelectCar(CarView car)
        {
            if (RunState != BoardInteractionState.Ready) return;
            var layout = GetComponent<BoardLayoutController>();
            if (queueView != null && (!queueView.IsConfigured || !GetComponent<CarMoveAnimator>().IsConfigured
                || layout == null || !layout.IsConfigured))
            {
                Debug.LogError("Queue visuals, car motion and board layout must be configured before moving.", this);
                return;
            }
            ClearSelection();
            if (State == null || car == null || generator.GeneratedRoot == null
                || !car.transform.IsChildOf(generator.GeneratedRoot) || !State.IsOccupied(car.Cell)) return;

            SelectedCar = car;
            if (pathfinder.TryFindPath(State, car.Cell, out var path))
            {
                SelectionStatus = CarSelectionStatus.PathAvailable;
                selectedPath = path.AsReadOnly();
                if (queueView != null)
                {
                    var spawn = new TTT.Data.CarSpawnData(car.Cell, car.ColorDefinition);
                    if (Queue.TryInsert(spawn, out var result))
                    {
                        State.RemoveCar(car.Cell);
                        car.SetPathAvailable(true);
                        SetRunState(BoardInteractionState.Resolving);
                        StartCoroutine(ResolveMove(car, path, result));
                    }
                }
                return;
            }

            SelectionStatus = CarSelectionStatus.Blocked;
            if (car.TryGetComponent<CarSelectionFeedback>(out var feedback)) feedback.ShowBlocked();
        }

        private IEnumerator ResolveMove(CarView car, IReadOnlyList<Vector2Int> path, QueueInsertResult result)
        {
            var layout = GetComponent<BoardLayoutController>();
            var slot = queueView.GetSlotPosition(result.InsertIndex);
            var points = routeBuilder.Build(layout.Geometry, generator.GeneratedRoot, path, layout.TransitLaneZ, slot);
            yield return queueView.Arrange(result.CarsBeforeMatch);
            queueView.RegisterCar(car);
            yield return GetComponent<CarMoveAnimator>().Move(car, points, queueView.transform.rotation);
            yield return queueView.RemoveMatched(result.MatchedCars);
            yield return queueView.Arrange(result.RemainingCars);
            ClearSelection();
            RefreshCarAvailability();
            SetRunState(State.RemainingCarCount == 0 && Queue.Count == 0
                ? BoardInteractionState.Won
                : Queue.IsFull ? BoardInteractionState.Lost : BoardInteractionState.Ready);
        }

        private void SetRunState(BoardInteractionState state)
        {
            if (RunState == state) return;
            RunState = state;
            RunStateChanged?.Invoke(state);
        }

        private void RefreshCarAvailability()
        {
            foreach (var car in boardCars)
            {
                if (car == null || !State.IsOccupied(car.Cell)
                    || !car.transform.IsChildOf(generator.GeneratedRoot)) continue;
                car.SetPathAvailable(pathfinder.TryFindPath(State, car.Cell, out _));
            }
        }

        [ContextMenu("Restart Board")]
        public void RestartBoard()
        {
            GetComponent<BoardGenerator>().Generate();
            if (!Application.isPlaying && queueView != null)
                queueView.Build(GameRules.QueueCapacity);
        }
    }
}
