using TTT.Pooling;
using UnityEngine;

namespace TTT.Presentation
{
    /// <summary>Captures one car deployment so stale animations cannot affect its next lease.</summary>
    public readonly struct CarViewHandle
    {
        public CarView View { get; }
        private readonly PoolLease lease;
        private readonly bool tracked;
        public CarViewHandle(CarView view)
        {
            View = view; lease = default; tracked = false;
            if (Application.isPlaying && view != null && view.TryGetComponent<PooledInstance>(out var instance) && instance.IsPoolOwned)
            { tracked = true; lease = instance.CurrentLease; }
        }
        public bool IsValid => View != null && (!tracked || lease.IsValid);
    }
}
