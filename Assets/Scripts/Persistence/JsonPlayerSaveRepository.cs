using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace TTT.Persistence
{
    public sealed class JsonPlayerSaveRepository : IPlayerSaveRepository
    {
        public string FilePath { get; }
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, "player-save-v1.json");
        public JsonPlayerSaveRepository(string path = null) { FilePath = Path.GetFullPath(path ?? DefaultPath); }
        public PlayerSaveData Load()
        {
            if (!File.Exists(FilePath) && !File.Exists(FilePath + ".bak")) return null;
            Exception firstError = null;
            foreach (var path in new[] { FilePath, FilePath + ".bak" })
            {
                if (!File.Exists(path)) continue;
                PlayerSaveData data;
                try
                {
                    data = JsonUtility.FromJson<PlayerSaveData>(File.ReadAllText(path));
                    if (data != null && data.schemaVersion > PlayerSaveValidation.CurrentVersion) throw new NotSupportedException("This save belongs to a newer game version.");
                    PlayerSaveValidation.Validate(data);
                }
                catch (NotSupportedException) { throw; }
                catch (Exception error) { firstError = firstError ?? error; continue; }
                if (path != FilePath) File.Copy(path, FilePath, true);
                return data;
            }
            throw new InvalidDataException("Cannot load player save or its backup. Existing files were preserved.", firstError);
        }
        public void Save(PlayerSaveData data)
        {
            PlayerSaveValidation.Validate(data);
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
            var temporary = FilePath + ".tmp";
            try
            {
                File.WriteAllText(temporary, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                if (File.Exists(FilePath)) File.Replace(temporary, FilePath, FilePath + ".bak");
                else File.Move(temporary, FilePath);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
