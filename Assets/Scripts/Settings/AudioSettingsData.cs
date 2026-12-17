namespace TTT.Settings
{
    public struct AudioSettingsData
    {
        public bool MusicEnabled, SoundEnabled;
        public float MasterVolume;
        public static AudioSettingsData Default => new AudioSettingsData { MusicEnabled = true, SoundEnabled = true, MasterVolume = 1f };
    }
}
