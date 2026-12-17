using TTT.Data.Audio;
using TTT.Persistence;
using TTT.Settings;
using UnityEngine;
using System.Collections.Generic;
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
        private readonly Dictionary<SoundCue, double> lastPlayed = new Dictionary<SoundCue, double>();
        public event System.Action<SoundCue> SoundPlayed;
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
            if (musicSource != null) { musicSource.volume = data.MasterVolume * (config != null ? config.MusicVolume : 1); musicSource.mute = !data.MusicEnabled; }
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
        public bool Play(SoundCue cue)
        {
            if (Settings == null || !Settings.Current.SoundEnabled || Settings.Current.MasterVolume <= 0 || soundSource == null || config == null) return false;
            var definition = config.Find(cue);
            var clip = definition != null ? definition.Clip : cue == SoundCue.Button ? config.ButtonClick
                : cue == SoundCue.ActiveCarClick ? config.CarMove : cue == SoundCue.Win ? config.Win : cue == SoundCue.Lose ? config.Lose : null;
            if (clip == null || (definition != null && definition.Volume <= 0)) return false;
            var now = Time.unscaledTimeAsDouble;
            if (lastPlayed.TryGetValue(cue, out var previous) && now - previous < (definition != null ? definition.Cooldown : 0)) return false;
            lastPlayed[cue] = now;
            soundSource.PlayOneShot(clip, definition != null ? definition.Volume : 1);
            if (SoundPlayed != null) foreach (System.Action<SoundCue> listener in SoundPlayed.GetInvocationList())
                try { listener(cue); } catch (System.Exception error) { Debug.LogWarning("Audio listener: " + error.Message); }
            return true;
        }
        public void StopEffects() { soundSource?.Stop(); lastPlayed.Clear(); }
        public void PlayClick() => Play(SoundCue.Button);
        private void OnDestroy()
        {
            if (Instance != this) return;
            if (Settings != null) Settings.Changed -= ApplySettings;
            Instance = null;
        }
    }
}
