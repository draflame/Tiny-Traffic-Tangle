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

        public void SetLevel(LevelData value) => level = value;

        [ContextMenu("Validate Setup")]
        public void ValidateSetup()
        {
            var errors = LevelDataValidator.Validate(level);
            if (boardRoot == null) errors.Add("Board root is missing.");
            errors.AddRange(BoardVisualConfigValidator.Validate(visualConfig));

            if (errors.Count == 0)
                Debug.Log("Level setup is valid. Solvability still requires gameplay verification.", this);
            else
                Debug.LogError(string.Join("\n", errors), this);
        }
    }
}
