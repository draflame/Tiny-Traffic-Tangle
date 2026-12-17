using System;
using TTT.Data;
using UnityEngine;

namespace TTT.Level
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent, RequireComponent(typeof(LevelSetup), typeof(BoardGenerator))]
    public sealed class LevelCatalogLoader : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField, Min(0)] private int startingLevelIndex;
        [SerializeField] private bool loadOnStart = true;
        private int currentLevelIndex = -1;
        private bool loading;

        public int CurrentLevelIndex => currentLevelIndex;
        public LevelData CurrentLevel => GetComponent<LevelSetup>().Level;
        public bool IsLastLevel => currentLevelIndex >= 0 && catalog != null
            && currentLevelIndex == catalog.Count - 1;
        public bool HasNextLevel => currentLevelIndex >= 0 && catalog != null
            && catalog.TryGetLevel(currentLevelIndex + 1, out _);

        private void Awake()
        {
            if (Application.isPlaying && loadOnStart) LoadLevel(TTT.Navigation.LevelLaunchRequest.Consume(startingLevelIndex));
        }

        public bool TryLoadLevel(int index, out string error)
        {
            error = null;
            if (loading)
            {
                error = "A level is already loading.";
                return false;
            }
            if (catalog == null)
            {
                error = "Level catalog is missing.";
                return false;
            }
            if (!catalog.TryGetLevel(index, out var level))
            {
                error = $"Catalog entry {index} is missing or outside the catalog.";
                return false;
            }

            var generator = GetComponent<BoardGenerator>();
            var previousRoot = generator.GeneratedRoot;
            loading = true;
            try
            {
                generator.Generate(level);
                currentLevelIndex = index;
                if (Application.isPlaying) TTT.Persistence.LevelProgressStore.Save(index);
                return true;
            }
            catch (Exception exception)
            {
                // Keep the index consistent if a subscriber failed after the board was committed.
                if (generator.GeneratedRoot != previousRoot && CurrentLevel == level) currentLevelIndex = index;
                error = exception.Message;
                return false;
            }
            finally { loading = false; }
        }

        public bool LoadLevel(int index)
        {
            if (TryLoadLevel(index, out var error)) return true;
            Debug.LogWarning(error, this);
            return false;
        }

        public bool LoadNextLevel() => HasNextLevel && LoadLevel(currentLevelIndex + 1);
        public bool ReloadCurrentLevel() => currentLevelIndex >= 0 && LoadLevel(currentLevelIndex);

        [ContextMenu("Load Starting Level")]
        private void LoadStartingLevel() => LoadLevel(startingLevelIndex);
    }
}
