using System.Collections;
using System.Collections.Generic;
using TTT.Data;
using TTT.Level;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent, RequireComponent(typeof(QueueAnimator), typeof(CarConsumeAnimator))]
    public sealed class QueueView : MonoBehaviour
    {
        [SerializeField] private QueueVisualConfig config;
        [SerializeField] private BoardGenerator generator;
        [SerializeField, HideInInspector] private Transform generatedRoot;
        private readonly Dictionary<Vector2Int, CarView> cars = new Dictionary<Vector2Int, CarView>();
        private Transform carsRoot;
        private int capacity;

        public int VisibleCarCount => cars.Count;
        public Transform CarsRoot => carsRoot;
        public bool IsConfigured => config != null && config.SlotPrefab != null
            && TryGetComponent<QueueAnimator>(out var arrange) && arrange.IsConfigured
            && TryGetComponent<CarConsumeAnimator>(out var consume) && consume.IsConfigured;
        public GameObject SlotPrefab => config != null ? config.SlotPrefab : null;
        public float SlotSpacing => config != null ? config.SlotSpacing : 0f;

        public void Build(int slotCount)
        {
            if (config == null || config.SlotPrefab == null)
                throw new System.InvalidOperationException("Queue visual config and slot prefab are required.");
            Clear();
            capacity = slotCount;
            generatedRoot = new GameObject("GeneratedQueue").transform;
            generatedRoot.SetParent(transform, false);
            carsRoot = new GameObject("Cars").transform;
            carsRoot.SetParent(generatedRoot, false);
            for (var i = 0; i < capacity; i++)
            {
                var slot = Instantiate(config.SlotPrefab, generatedRoot, false);
                slot.name = $"Slot_{i}";
                slot.transform.localPosition = GetSlotLocal(i);
            }
            EditorPreviewPersistence.Record(this);
        }

        public void Clear()
        {
            CancelAnimations();
            if (generatedRoot == null) generatedRoot = transform.Find("GeneratedQueue");
            var release = new HashSet<CarView>(cars.Values);
            if (generatedRoot != null)
                foreach (var car in generatedRoot.GetComponentsInChildren<CarView>(true)) release.Add(car);
            foreach (var car in release) ReturnCar(car);
            cars.Clear();
            carsRoot = null;
            if (generatedRoot == null) generatedRoot = transform.Find("GeneratedQueue");
            if (generatedRoot != null) Release(generatedRoot.gameObject);
            generatedRoot = null;
            EditorPreviewPersistence.Record(this);
        }

        private Vector3 GetSlotLocal(int index)
        {
            return new Vector3((index - (capacity - 1) * 0.5f) * config.SlotSpacing, 0f, 0f);
        }

        public Vector3 GetSlotPosition(int index) => transform.TransformPoint(GetSlotLocal(index));

        public void RegisterCar(CarView car)
        {
            cars.Add(car.Cell, car);
            car.transform.SetParent(carsRoot, true);
        }

        public void UnregisterCar(Vector2Int cell) => cars.Remove(cell);

        public IEnumerator Arrange(IReadOnlyList<CarSpawnData> order)
        {
            var moving = new List<CarView>();
            var targets = new List<Vector3>();
            for (var i = 0; i < order.Count; i++)
            {
                if (!cars.TryGetValue(order[i].Cell, out var car)) continue;
                moving.Add(car);
                targets.Add(GetSlotPosition(i));
            }
            yield return GetComponent<QueueAnimator>().Arrange(moving, targets);
        }

        public IEnumerator RemoveMatched(IReadOnlyList<CarSpawnData> matched)
        {
            if (matched.Count == 0) yield break;
            var matchedViews = new List<CarView>();
            var handles = new List<CarViewHandle>();
            foreach (var entry in matched)
            {
                var car = cars[entry.Cell];
                matchedViews.Add(car);
                handles.Add(new CarViewHandle(car));
            }
            var animator = GetComponent<CarConsumeAnimator>();
            yield return animator.Consume(matchedViews);
            if (!animator.LastPlaybackCompleted) yield break;
            foreach (var handle in handles)
            {
                if (!handle.IsValid) continue;
                var car = handle.View;
                cars.Remove(car.Cell);
                ReturnCar(car);
            }
        }

        private void CancelAnimations()
        {
            if (TryGetComponent<QueueAnimator>(out var arrange)) arrange.Cancel();
            if (TryGetComponent<CarConsumeAnimator>(out var consume)) consume.Cancel();
        }

        private void OnDisable() => CancelAnimations();

        private void ReturnCar(CarView car)
        {
            if (car == null) return;
            if (generator != null) generator.ReturnCarView(car);
            else if (!Application.isPlaying) Release(car.gameObject);
            else throw new System.InvalidOperationException("Queue requires its BoardGenerator to return pooled cars.");
        }

        private static void Release(GameObject target)
        {
            target.SetActive(false);
            if (Application.isPlaying) Destroy(target);
            else DestroyImmediate(target);
        }
    }
}
