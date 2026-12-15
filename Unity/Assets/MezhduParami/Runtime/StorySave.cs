using System;
using System.IO;
using UnityEngine;

namespace MezhduParami
{
    [Serializable]
    internal sealed class StorySave
    {
        public int version, period;
        public string zone, quest, facing;
        public Vector2 position;
        public bool female, worked, shift;
        public PromiseState promise;
        public SandboxState.ProgressData progress;

        internal bool Valid() => version == 1 && period >= 0 && period <= PrototypeDay.PeriodsPerDay
            && (zone == "campus" || zone == "academic" || zone == "city")
            && Mathf.Abs(position.x) < 20.48f && Mathf.Abs(position.y) < 20.48f
            && !string.IsNullOrEmpty(quest) && Enum.IsDefined(typeof(PromiseState), promise)
            && progress != null && progress.Valid();
    }

    public static class StoryStorage
    {
        // Headless editor tests must never touch a player's save.
        public static string TestDirectory { get; set; }
        private static string DirectoryPath => TestDirectory ?? (Application.isEditor
            ? Path.Combine(Application.persistentDataPath, "Editor") : Application.persistentDataPath);
        public static bool Enabled => TestDirectory != null || !Application.isEditor || !Application.isBatchMode;
        private static string FilePath => Path.Combine(DirectoryPath, "story-v1.json");
        internal static StorySave Pending;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() { Pending = null; TestDirectory = null; }

        internal static StorySave Load(out bool recovered)
        {
            recovered = false;
            if (!Enabled) return null;
            var data = Read(FilePath);
            if (data != null) return data;
            data = Read(FilePath + ".bak");
            recovered = data != null;
            return data;
        }

        private static StorySave Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var data = JsonUtility.FromJson<StorySave>(File.ReadAllText(path));
                return data != null && data.Valid() ? data : null;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { return null; }
        }

        internal static bool Write(StorySave data)
        {
            if (!Enabled) return true;
            if (!data.Valid()) return false;
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                string path = FilePath;
                string temp = path + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data));
                if (!File.Exists(path)) File.Move(temp, path);
                else File.Replace(temp, path, Read(path) == null ? null : path + ".bak");
                return true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is NotSupportedException)
            {
                Debug.LogWarning("Не удалось записать сохранение: " + e.Message);
                return false;
            }
        }
    }
}
