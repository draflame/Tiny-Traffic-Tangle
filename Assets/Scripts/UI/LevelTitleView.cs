using TMPro;
using TTT.Level;
using UnityEngine;

namespace TTT.UI
{
    [DisallowMultipleComponent]
    public sealed class LevelTitleView : MonoBehaviour
    {
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private LevelCatalogLoader levelLoader;

        private void OnEnable()
        {
            if (levelLoader != null) levelLoader.LevelLoaded += Render;
            Render(levelLoader != null ? levelLoader.CurrentLevelIndex : -1);
        }

        private void OnDisable()
        {
            if (levelLoader != null) levelLoader.LevelLoaded -= Render;
        }

        private void Render(int index)
        {
            if (levelText != null) levelText.text = index >= 0 ? "Level " + (index + 1) : "Level";
        }
    }
}
