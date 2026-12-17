using UnityEngine;
namespace TTT.Data.Audio
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "TTT/Audio/Config")]
    public sealed class AudioConfig : ScriptableObject
    {
        [SerializeField] private AudioClip menuMusic, gameplayMusic, buttonClick, carMove, win, lose;
        public AudioClip MenuMusic => menuMusic;
        public AudioClip GameplayMusic => gameplayMusic;
        public AudioClip ButtonClick => buttonClick;
        public AudioClip CarMove => carMove;
        public AudioClip Win => win;
        public AudioClip Lose => lose;
    }
}
