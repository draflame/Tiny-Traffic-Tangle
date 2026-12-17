using UnityEngine;

namespace TTT.Data.Boosters
{
    [CreateAssetMenu(fileName = "Booster", menuName = "TTT/Boosters/Definition")]
    public sealed class BoosterDefinition : ScriptableObject
    {
        [SerializeField] private BoosterType type;
        [SerializeField] private string displayName;
        [SerializeField, TextArea] private string description;
        [SerializeField] private Sprite icon;
        public BoosterType Type => type;
        public string DisplayName => string.IsNullOrEmpty(displayName) ? type.ToString() : displayName;
        public string Description => description;
        public Sprite Icon => icon;
    }
}
