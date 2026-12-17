using UnityEngine;
namespace TTT.Gameplay
{
    [DisallowMultipleComponent, RequireComponent(typeof(BoardInteractionController))]
    public sealed class GameplayPauseController : MonoBehaviour
    {
        private BoardInteractionController board;
        private bool paused;
        private float previousScale;
        public bool IsPaused => paused;
        private void Awake() => board = GetComponent<BoardInteractionController>();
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
