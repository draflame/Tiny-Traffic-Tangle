namespace TTT.Settings
{
    public interface IAudioSettingsStore
    {
        AudioSettingsData Load();
        void Save(AudioSettingsData data);
    }
}
