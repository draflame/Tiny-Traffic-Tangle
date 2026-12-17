using System;
using UnityEngine;
namespace TTT.Settings
{
    public sealed class AudioSettingsService
    {
        private readonly IAudioSettingsStore store;
        public AudioSettingsData Current { get; private set; }
        public event Action Changed;
        public AudioSettingsService(IAudioSettingsStore store)
        {
            this.store = store ?? throw new ArgumentNullException(nameof(store));
            var data = store.Load(); data.MasterVolume = CleanVolume(data.MasterVolume); Current = data;
        }
        private static float CleanVolume(float value) => float.IsNaN(value) || float.IsInfinity(value) ? 1f : Mathf.Clamp01(value);
        public void SetMusicEnabled(bool enabled) { var next = Current; next.MusicEnabled = enabled; Apply(next); }
        public void SetSoundEnabled(bool enabled) { var next = Current; next.SoundEnabled = enabled; Apply(next); }
        public void SetMasterVolume(float volume) { var next = Current; next.MasterVolume = CleanVolume(volume); Apply(next); }
        private void Apply(AudioSettingsData next)
        {
            if (next.MusicEnabled == Current.MusicEnabled && next.SoundEnabled == Current.SoundEnabled && next.MasterVolume == Current.MasterVolume) return;
            store.Save(next); Current = next; Changed?.Invoke();
        }
    }
}
