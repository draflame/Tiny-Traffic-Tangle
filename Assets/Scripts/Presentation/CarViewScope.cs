using System;
using System.Collections.Generic;
using TTT.Data;
using TTT.Pooling;
using UnityEngine;

namespace TTT.Presentation
{
    /// <summary>Owns every car for a board generation, including cars reparented into queue/animations.</summary>
    public sealed class CarViewScope : IDisposable
    {
        private readonly PoolScope scope;
        private readonly Dictionary<CarView, PoolLease> cars = new Dictionary<CarView, PoolLease>();
        public int ActiveCount => scope.ActiveCount;
        public CarViewScope(PoolService service) { scope = new PoolScope(service); }
        public CarView Rent(GameObject prefab, CarSpawnData spawn, Transform parent, Vector3 position, Quaternion rotation)
        {
            var lease = scope.Rent(prefab, parent);
            try
            {
                var car = lease.GameObject.GetComponent<CarView>();
                if (car == null) throw new InvalidOperationException("Car prefab requires CarView.");
                lease.Transform.SetLocalPositionAndRotation(position, rotation);
                car.name = $"Car_{spawn.Color.name}_{spawn.Cell.x}_{spawn.Cell.y}";
                car.Initialize(spawn); cars.Add(car, lease); lease.Activate(); return car;
            }
            catch { scope.Return(lease); throw; }
        }
        public bool Return(CarView car)
        {
            if (car == null || !cars.TryGetValue(car, out var lease)) return false;
            cars.Remove(car); return scope.Return(lease);
        }
        public void Clear() { scope.Clear(); cars.Clear(); }
        public void Dispose() { scope.Dispose(); cars.Clear(); }
    }
}
