namespace SettingsSystem
{
    /// <summary>
    /// Persistence abstraction (Dependency Inversion) allowing settings to be stored in
    /// PlayerPrefs, JSON files, cloud save backends, or in-memory test doubles.
    /// </summary>
    public interface ISettingsStorage
    {
        float GetFloat(string key, float defaultValue);
        void SetFloat(string key, float value);
        int GetInt(string key, int defaultValue);
        void SetInt(string key, int value);
        void DeleteKey(string key);
        void Save();
    }

    /// <summary>
    /// Default PlayerPrefs-backed implementation of ISettingsStorage.
    /// </summary>
    public sealed class PlayerPrefsSettingsStorage : ISettingsStorage
    {
        public float GetFloat(string key, float defaultValue) => UnityEngine.PlayerPrefs.GetFloat(key, defaultValue);
        public void SetFloat(string key, float value) => UnityEngine.PlayerPrefs.SetFloat(key, value);
        public int GetInt(string key, int defaultValue) => UnityEngine.PlayerPrefs.GetInt(key, defaultValue);
        public void SetInt(string key, int value) => UnityEngine.PlayerPrefs.SetInt(key, value);
        public void DeleteKey(string key) => UnityEngine.PlayerPrefs.DeleteKey(key);
        public void Save() => UnityEngine.PlayerPrefs.Save();
    }
}
