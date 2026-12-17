using TTT.Gameplay;
using UnityEngine;
namespace TTT.Audio
{
    public sealed class SceneAudioController : MonoBehaviour
    {
        [SerializeField] private bool gameplay;
        [SerializeField] private BoardInteractionController board;
        private void Start()
        {
            AudioHost.Instance?.PlayMusic(gameplay);
            if (board != null) board.RunStateChanged += OnState;
        }
        private void OnDestroy() { if (board != null) board.RunStateChanged -= OnState; }
        private void OnState(BoardInteractionState phase)
        {
            var host = AudioHost.Instance; if (host == null || host.Config == null) return;
            switch (phase)
            {
                case BoardInteractionState.Resolving: host.PlaySound(host.Config.CarMove); break;
                case BoardInteractionState.Won: host.PlaySound(host.Config.Win); break;
                case BoardInteractionState.Lost: host.PlaySound(host.Config.Lose); break;
            }
        }
    }
}
