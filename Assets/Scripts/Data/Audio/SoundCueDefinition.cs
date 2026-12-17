using UnityEngine;
namespace TTT.Data.Audio
{
    [CreateAssetMenu(fileName = "SoundCue", menuName = "TTT/Audio/Sound Cue")]
    public sealed class SoundCueDefinition : ScriptableObject
    {
        [SerializeField] private SoundCue cue;
        [SerializeField] private AudioClip clip;
        [SerializeField, Range(0, 1)] private float volume = 1;
        [SerializeField, Min(0)] private float cooldown;
        public SoundCue Cue => cue;
        public AudioClip Clip => clip;
        public float Volume => Mathf.Clamp01(volume);
        public float Cooldown => Mathf.Max(0, cooldown);
    }
}
