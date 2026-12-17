using System;
using System.Collections.Generic;
using System.Collections;
using TTT.Level;
using TTT.Gameplay.Boosters;
using TTT.Presentation;
using UnityEngine;

namespace TTT.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class BoardInteractionController : MonoBehaviour
    {
        [Header("Views"), SerializeField] private QueueView queueView;
        [Header("Dependencies")]
        [SerializeField] private BoardGenerator generator;
        [SerializeField] private BoardLayoutController layout;
        [SerializeField] private CarMoveAnimator moveAnimator;
        private readonly BoardPathfinder pathfinder = new BoardPathfinder();
        private readonly CarRouteBuilder routeBuilder = new CarRouteBuilder();
        private IReadOnlyList<Vector2Int> selectedPath = Array.Empty<Vector2Int>();
        private readonly Dictionary<Vector2Int, CarView> carViews = new Dictionary<Vector2Int, CarView>();

        public GameSession Session { get; private set; }
        public BoardState State => Session?.Board;
        public QueueState Queue => Session?.Queue;
        public BoardInteractionState RunState => Session?.Phase ?? BoardInteractionState.Ready;
        public BoardGenerator Generator => generator;
        public LevelSetup Setup => generator.GetComponent<LevelSetup>();
        public BoardLayoutController Layout => layout;
        public CarMoveAnimator MoveAnimator => moveAnimator;
        public QueueView QueueView => queueView;
        public event Action<BoardInteractionState> RunStateChanged;
        public event Action StateChanged;
        public event Action SessionReset;
        public event Action<bool> CarClicked;
        public event Func<bool> PlayerActionRequested;
        public bool InputLocked { get; private set; }
        public bool IsPaused { get; private set; }
        public bool ActionsBlocked => InputLocked || IsPaused;
        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused; if (paused) ClearSelection(); StateChanged?.Invoke();
        }
        public void SetInputLocked(bool locked)
        {
            if (InputLocked == locked) return;
            InputLocked = locked; if (locked) ClearSelection(); StateChanged?.Invoke();
        }
        public bool TryAuthorizePlayerAction()
        {
            if (ActionsBlocked) return false;
            if (PlayerActionRequested != null) foreach (Func<bool> guard in PlayerActionRequested.GetInvocationList())
                if (!guard()) return false;
            return !ActionsBlocked;
        }
        public CarView SelectedCar { get; private set; }
        public CarSelectionStatus SelectionStatus { get; private set; }
        public IReadOnlyList<Vector2Int> SelectedPath => selectedPath;

        private void OnEnable()
        {
            if (generator == null) return;
            generator.BoardGenerated += ResetBoard;
            generator.BoardCleared += ClearBoard;
            if (generator.GeneratedRoot != null) ResetBoard();
        }

        private void OnDisable()
        {
            if (generator == null) return;
            generator.BoardGenerated -= ResetBoard;
            generator.BoardCleared -= ClearBoard;
            if (Application.isPlaying) ClearBoard();
            else ClearSelection();
        }

        private void ResetBoard()
        {
            ClearBoard();
            Session = new GameSession(Setup.Level);
            if (queueView != null)
            {
                if (layout != null && layout.IsConfigured) layout.ApplyLayout();
                queueView.Build(Queue.Capacity);
            }
            foreach (var car in generator.GeneratedRoot.GetComponentsInChildren<CarView>()) carViews[car.Cell] = car;
            RefreshCarAvailability();
            StateChanged?.Invoke();
        }

        private void ClearBoard()
        {
            StopAllCoroutines();
            SessionReset?.Invoke();
            moveAnimator.ClearEffects();
            ClearSelection();
            if (queueView != null) queueView.Clear();
            var previous = RunState;
            Session = null;
            carViews.Clear();
            if (previous != BoardInteractionState.Ready) RunStateChanged?.Invoke(BoardInteractionState.Ready);
            StateChanged?.Invoke();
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
            if (ActionsBlocked || RunState != BoardInteractionState.Ready) return;
            if (queueView != null && (!queueView.IsConfigured || moveAnimator == null || !moveAnimator.IsConfigured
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
                    var source = Session;
                    if (!TryAuthorizePlayerAction() || Session != source) return;
                    if (Session.TryMove(car.Cell, path, out var result))
                    {
                        car.SetPathAvailable(true);
                        CarClicked?.Invoke(true);
                        SetRunState(BoardInteractionState.Resolving);
                        StartCoroutine(ResolveMove(car, path, result));
                    }
                }
                return;
            }

            SelectionStatus = CarSelectionStatus.Blocked;
            CarClicked?.Invoke(false);
            if (car.TryGetComponent<CarSelectionFeedback>(out var feedback)) feedback.ShowBlocked();
        }

        private IEnumerator ResolveMove(CarView car, IReadOnlyList<Vector2Int> path, QueueInsertResult result)
        {
            var slot = queueView.GetSlotPosition(result.InsertIndex);
            var points = routeBuilder.Build(layout.Geometry, generator.GeneratedRoot, path, layout.TransitLaneZ, slot);
            yield return queueView.Arrange(result.CarsBeforeMatch);
            queueView.RegisterCar(car);
            yield return moveAnimator.Move(car, points, queueView.transform.rotation);
            yield return queueView.RemoveMatched(result.MatchedCars);
            foreach (var matched in result.MatchedCars) carViews.Remove(matched.Cell);
            yield return queueView.Arrange(result.RemainingCars);
            ClearSelection();
            RefreshCarAvailability();
            SetRunState(Session.Evaluate());
        }

        private void SetRunState(BoardInteractionState state)
        {
            var previous = RunState;
            Session?.SetPhase(state);
            if (previous != RunState) RunStateChanged?.Invoke(RunState);
            StateChanged?.Invoke();
        }

        private void RefreshCarAvailability()
        {
            if (State == null) return;
            foreach (var car in carViews.Values)
            {
                if (car == null || !State.IsOccupied(car.Cell)
                    || !car.transform.IsChildOf(generator.GeneratedRoot)) continue;
                car.SetPathAvailable(pathfinder.TryFindPath(State, car.Cell, out _));
            }
        }

        public CarView GetCarView(Vector2Int cell) => carViews.TryGetValue(cell, out var car) ? car : null;

        public bool TryBeginBooster(GameSession source, int revision)
        {
            if (ActionsBlocked || Session != source || source.Revision != revision
                || (RunState != BoardInteractionState.Ready && RunState != BoardInteractionState.Lost)) return false;
            ClearSelection(); SetRunState(BoardInteractionState.Resolving); return true;
        }

        public void CompleteBooster(GameSession source)
        {
            if (Session != source) return;
            RefreshCarAvailability(); SetRunState(Session.Evaluate());
        }

        public void DeleteCarView(Vector2Int cell)
        {
            queueView.UnregisterCar(cell);
            if (!carViews.TryGetValue(cell, out var car)) return;
            carViews.Remove(cell);
            generator.ReturnCarView(car);
        }

        public void RebuildViewsFromSession()
        {
            queueView.Clear();
            moveAnimator.ClearEffects();
            generator.RebuildCarViews(State.Cars);
            queueView.Build(Queue.Capacity); carViews.Clear();
            foreach (var car in generator.GeneratedRoot.GetComponentsInChildren<CarView>()) carViews[car.Cell] = car;
            for (var i = 0; i < Queue.Cars.Count; i++)
            {
                var spawn = Queue.Cars[i];
                var parent = queueView.CarsRoot;
                var car = generator.CreateCarView(spawn, parent, parent.InverseTransformPoint(queueView.GetSlotPosition(i)),
                    Quaternion.Inverse(parent.rotation) * queueView.transform.rotation);
                car.SetPathAvailable(true);
                queueView.RegisterCar(car); carViews[car.Cell] = car;
            }
            RefreshCarAvailability();
        }

        [ContextMenu("Restart Board")]
        public void RestartBoard()
        {
            generator.Generate();
            if (!Application.isPlaying && queueView != null)
                queueView.Build(GameRules.QueueCapacity);
        }
    }
}
