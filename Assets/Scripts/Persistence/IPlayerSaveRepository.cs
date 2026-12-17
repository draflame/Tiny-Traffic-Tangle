namespace TTT.Persistence
{
    public interface IPlayerSaveRepository
    {
        PlayerSaveData Load();
        void Save(PlayerSaveData data);
    }
}
