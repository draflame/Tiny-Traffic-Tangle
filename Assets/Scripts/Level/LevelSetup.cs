using TTT.Data;
using TTT.Validation;
using UnityEngine;

namespace TTT.Level
{
    [DisallowMultipleComponent]
    public sealed class LevelSetup : MonoBehaviour
    {
        [SerializeField] private LevelData level;
        [SerializeField] private BoardVisualConfig visualConfig;
        [SerializeField] private Transform boardRoot;

        public LevelData Level => level;
        public BoardVisualConfig VisualConfig => visualConfig;
        public Transform BoardRoot => boardRoot;

        [ContextMenu("Validate Setup")]
        public void ValidateSetup()
        {
            var errors = LevelDataValidator.Validate(level);
            if (boardRoot == null) errors.Add("Board root is missing.");
            if (visualConfig == null)
                errors.Add("Board visual config is missing.");
            else
            {
                var size = visualConfig.CellSize;
                if (float.IsNaN(size.x) || float.IsNaN(size.y) || float.IsInfinity(size.x)
                    || float.IsInfinity(size.y) || size.x <= 0f || size.y <= 0f)
                    errors.Add("Cell size must be finite and positive.");
                if (visualConfig.FloorPrefab == null) errors.Add("Floor prefab is missing.");
                if (visualConfig.WallPrefab == null) errors.Add("Wall prefab is missing.");
                if (visualConfig.CarPrefab == null) errors.Add("Car prefab is missing.");
            }

            if (errors.Count == 0)
                Debug.Log("Level setup is valid. Solvability still requires gameplay verification.", this);
            else
                Debug.LogError(string.Join("\n", errors), this);
        }
    }
}
