using TTT.Settings;
using UnityEngine;
namespace TTT.Persistence
{
    public sealed class PlayerPrefsAudioSettingsStore : IAudioSettingsStore
    {
        private readonly string prefix;
        public PlayerPrefsAudioSettingsStore(string prefix = "TTT.Settings.Audio.") { this.prefix = prefix; }
        public AudioSettingsData Load() => new AudioSettingsData {
            MusicEnabled = PlayerPrefs.GetInt(prefix + "Music", 1) != 0,
            SoundEnabled = PlayerPrefs.GetInt(prefix + "Sound", 1) != 0,
            MasterVolume = PlayerPrefs.GetFloat(prefix + "Volume", 1f)
        };
        public void Save(AudioSettingsData data)
        {
            PlayerPrefs.SetInt(prefix + "Music", data.MusicEnabled ? 1 : 0);
            PlayerPrefs.SetInt(prefix + "Sound", data.SoundEnabled ? 1 : 0);
            PlayerPrefs.SetFloat(prefix + "Volume", data.MasterVolume); PlayerPrefs.Save();
        }
    }
}
