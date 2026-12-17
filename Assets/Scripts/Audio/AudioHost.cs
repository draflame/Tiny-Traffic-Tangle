using TTT.Data.Audio;
using TTT.Persistence;
using TTT.Settings;
using UnityEngine;
namespace TTT.Audio
{
    [DefaultExecutionOrder(-250), DisallowMultipleComponent]
    public sealed class AudioHost : MonoBehaviour
    {
        [SerializeField] private AudioConfig config;
        [SerializeField] private AudioSource musicSource, soundSource;
        public static AudioHost Instance { get; private set; }
        public AudioSettingsService Settings { get; private set; }
        public AudioConfig Config => config;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; DontDestroyOnLoad(gameObject);
            Settings = new AudioSettingsService(new PlayerPrefsAudioSettingsStore());
            Settings.Changed += ApplySettings; ApplySettings();
        }
        private void ApplySettings()
        {
            var data = Settings.Current;
            if (musicSource != null) { musicSource.volume = data.MasterVolume; musicSource.mute = !data.MusicEnabled; }
            if (soundSource != null) { soundSource.volume = data.MasterVolume; soundSource.mute = !data.SoundEnabled; }
        }
        public void PlayMusic(bool gameplay)
        {
            if (musicSource == null || config == null) return;
            var clip = gameplay ? config.GameplayMusic : config.MenuMusic;
            if (musicSource.clip == clip && musicSource.isPlaying) return;
            musicSource.Stop(); musicSource.clip = clip; musicSource.loop = true;
            if (clip != null) musicSource.Play();
        }
        public void PlaySound(AudioClip clip)
        {
            if (clip != null && soundSource != null && Settings.Current.SoundEnabled && Settings.Current.MasterVolume > 0) soundSource.PlayOneShot(clip);
        }
        public void PlayClick() => PlaySound(config != null ? config.ButtonClick : null);
        private void OnDestroy()
        {
            if (Instance != this) return;
            if (Settings != null) Settings.Changed -= ApplySettings;
            Instance = null;
        }
    }
}
