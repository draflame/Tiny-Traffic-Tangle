using UnityEngine;
namespace TTT.Data.Audio
{
    [CreateAssetMenu(fileName = "AudioConfig", menuName = "TTT/Audio/Config")]
    public sealed class AudioConfig : ScriptableObject
    {
        [SerializeField] private AudioClip menuMusic, gameplayMusic, buttonClick, carMove, win, lose;
        [SerializeField, Range(0, 1)] private float musicVolume = .45f;
        [SerializeField] private SoundCueDefinition[] soundCues = System.Array.Empty<SoundCueDefinition>();
        public float MusicVolume => musicVolume;
        public SoundCueDefinition Find(SoundCue cue)
        {
            foreach (var definition in soundCues) if (definition != null && definition.Cue == cue) return definition;
            return null;
        }
        public AudioClip MenuMusic => menuMusic;
        public AudioClip GameplayMusic => gameplayMusic;
        public AudioClip ButtonClick => buttonClick;
        public AudioClip CarMove => carMove;
        public AudioClip Win => win;
        public AudioClip Lose => lose;
    }
}
