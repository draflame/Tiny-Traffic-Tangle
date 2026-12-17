using UnityEngine;
namespace TTT.Gameplay
{
    [DisallowMultipleComponent]
    public sealed class GameplayPauseController : MonoBehaviour
    {
        [SerializeField] private BoardInteractionController board;
        public BoardInteractionController Board => board;
        private bool paused;
        private float previousScale;
        public bool IsPaused => paused;
        public bool TryPause()
        {
            if (paused) return true;
            if (board.RunState == BoardInteractionState.Resolving) return false;
            previousScale = Time.timeScale; paused = true; board.SetPaused(true); Time.timeScale = 0; return true;
        }
        public void Resume()
        {
            if (!paused) return;
            paused = false; Time.timeScale = previousScale;
            if (board != null) board.SetPaused(false);
        }
        private void OnDisable() => Resume();
    }
}
