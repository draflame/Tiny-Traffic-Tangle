using System.Collections;
using System.Collections.Generic;
using TTT.Data;
using UnityEngine;

namespace TTT.Presentation
{
    [DisallowMultipleComponent]
    public sealed class QueueView : MonoBehaviour
    {
        [SerializeField] private QueueVisualConfig config;
        [SerializeField, HideInInspector] private Transform generatedRoot;
        private readonly Dictionary<Vector2Int, CarView> cars = new Dictionary<Vector2Int, CarView>();
        private Transform carsRoot;
        private int capacity;

        public int VisibleCarCount => cars.Count;
        public bool IsConfigured => config != null && config.SlotPrefab != null;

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
        }

        public void Clear()
        {
            cars.Clear();
            carsRoot = null;
            if (generatedRoot != null) Release(generatedRoot.gameObject);
            generatedRoot = null;
        }

        private Vector3 GetSlotLocal(int index)
        {
            return new Vector3((index - (capacity - 1) * 0.5f) * config.SlotSpacing, 0f, 0f);
        }

        public Vector3 GetSlotPosition(int index) => transform.TransformPoint(GetSlotLocal(index));

        public Vector3 GetEntryPosition(Vector3 worldPosition)
        {
            var local = transform.InverseTransformPoint(worldPosition);
            local.y = 0f;
            local.z = config.EntryLaneOffset;
            return transform.TransformPoint(local);
        }

        public void RegisterCar(CarView car)
        {
            cars.Add(car.Cell, car);
            car.transform.SetParent(carsRoot, true);
        }

        public IEnumerator Arrange(IReadOnlyList<CarSpawnData> order)
        {
            var moving = new List<CarView>();
            var starts = new List<Vector3>();
            var targets = new List<Vector3>();
            for (var i = 0; i < order.Count; i++)
            {
                if (!cars.TryGetValue(order[i].Cell, out var car)) continue;
                moving.Add(car);
                starts.Add(car.transform.position);
                targets.Add(GetSlotPosition(i));
            }
            var elapsed = 0f;
            var duration = Mathf.Max(0.01f, config.ArrangeDuration);
            while (elapsed < duration)
            {
                var t = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                for (var i = 0; i < moving.Count; i++)
                    moving[i].transform.position = Vector3.Lerp(starts[i], targets[i], t);
                elapsed += Time.deltaTime;
                yield return null;
            }
            for (var i = 0; i < moving.Count; i++) moving[i].transform.position = targets[i];
        }

        public IEnumerator RemoveMatched(IReadOnlyList<CarSpawnData> matched)
        {
            if (matched.Count == 0) yield break;
            var matchedViews = new List<CarView>();
            var scales = new List<Vector3>();
            foreach (var entry in matched)
            {
                var car = cars[entry.Cell];
                matchedViews.Add(car);
                scales.Add(car.transform.localScale);
            }
            var elapsed = 0f;
            var duration = Mathf.Max(0.01f, config.MatchDuration);
            while (elapsed < duration)
            {
                var scale = 1f - Mathf.SmoothStep(0f, 1f, elapsed / duration);
                for (var i = 0; i < matchedViews.Count; i++) matchedViews[i].transform.localScale = scales[i] * scale;
                elapsed += Time.deltaTime;
                yield return null;
            }
            foreach (var car in matchedViews)
            {
                cars.Remove(car.Cell);
                Release(car.gameObject);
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
