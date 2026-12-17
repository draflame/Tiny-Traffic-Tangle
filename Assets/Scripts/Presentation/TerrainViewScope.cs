using System;
using TTT.Pooling;
using UnityEngine;

namespace TTT.Presentation
{
    /// <summary>Owns floor, wall and border leases for one staged/generated board.</summary>
    public sealed class TerrainViewScope : IDisposable
    {
        private readonly PoolScope scope;
        public int ActiveCount => scope.ActiveCount;
        public TerrainViewScope(PoolService service) { scope = new PoolScope(service); }
        public GameObject Rent(GameObject prefab, Transform parent, string name, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var lease = scope.Rent(prefab, parent);
            try
            {
                var instance = lease.GameObject; instance.name = name;
                lease.Transform.SetLocalPositionAndRotation(position, rotation);
                lease.Transform.localScale = scale;
                lease.Activate(); return instance;
            }
            catch { scope.Return(lease); throw; }
        }
        public void Dispose() => scope.Dispose();
    }
}
