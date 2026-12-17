using System;
using TTT.Data;
using UnityEngine;

namespace TTT.Level
{
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    public sealed class LevelCatalogLoader : MonoBehaviour
    {
        [SerializeField] private LevelCatalog catalog;
        [SerializeField, Min(0)] private int startingLevelIndex;
        [SerializeField] private bool loadOnStart = true;
        [SerializeField] private bool useSavedProgressOnStart = true;
        [Header("Dependencies"), SerializeField] private BoardGenerator generator;
        private int currentLevelIndex = -1;
        private bool loading;
        public event Action<int> LevelLoaded;

        public int CurrentLevelIndex => currentLevelIndex;
        public LevelData CurrentLevel => generator.GetComponent<LevelSetup>().Level;
        public bool IsLastLevel => currentLevelIndex >= 0 && catalog != null
            && currentLevelIndex == catalog.Count - 1;
        public bool HasNextLevel => currentLevelIndex >= 0 && catalog != null
            && catalog.TryGetLevel(currentLevelIndex + 1, out _);

        private void Awake()
        {
            if (!Application.isPlaying || !loadOnStart) return;
            var fallback = startingLevelIndex;
            var progress = TTT.Gameplay.Economy.EconomyHost.Instance?.Progress;
            if (useSavedProgressOnStart && progress != null
                && progress.TryGetPlayLevel(catalog, out var next, out _, out _)) fallback = next;
            LoadLevel(TTT.Navigation.LevelLaunchRequest.Consume(fallback));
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

            if (generator == null) { error = "Board generator is missing."; return false; }
            var previousRoot = generator.GeneratedRoot;
            loading = true;
            try
            {
                generator.Generate(level);
                currentLevelIndex = index;
                NotifyLevelLoaded();
                return true;
            }
            catch (Exception exception)
            {
                // Keep the index consistent if a subscriber failed after the board was committed.
                if (generator.GeneratedRoot != previousRoot && CurrentLevel == level)
                {
                    currentLevelIndex = index;
                    NotifyLevelLoaded();
                }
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

        private void NotifyLevelLoaded()
        {
            if (LevelLoaded == null) return;
            foreach (Action<int> listener in LevelLoaded.GetInvocationList())
                try { listener(currentLevelIndex); }
                catch (Exception exception) { Debug.LogWarning("Level display listener: " + exception.Message, this); }
        }

        public bool LoadNextLevel() => HasNextLevel && LoadLevel(currentLevelIndex + 1);
        public bool ReloadCurrentLevel() => currentLevelIndex >= 0 && LoadLevel(currentLevelIndex);

        [ContextMenu("Load Starting Level")]
        private void LoadStartingLevel() => LoadLevel(startingLevelIndex);
    }
}
