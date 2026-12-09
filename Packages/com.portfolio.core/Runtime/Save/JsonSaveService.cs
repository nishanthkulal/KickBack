using System;
using System.IO;
using UnityEngine;

namespace Portfolio.Core.Save
{
    /// <summary>JSON save service writing cleanly under persistentDataPath with corruption fallback.</summary>
    public class JsonSaveService : ISaveService
    {
        private readonly string _rootPath;

        public JsonSaveService(string rootPath = null)
        {
            _rootPath = string.IsNullOrEmpty(rootPath) ? Application.persistentDataPath : rootPath;
        }

        public T Load<T>(string key) where T : new()
        {
            string path = GetPath(key);
            if (!File.Exists(path))
            {
                return new T();
            }

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json))
                {
                    return new T();
                }
                T loaded = JsonUtility.FromJson<T>(json);
                return loaded != null ? loaded : new T();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Corrupted save at '{path}', falling back to defaults: {ex.Message}");
                return new T();
            }
        }

        public void Save<T>(string key, T data)
        {
            string path = GetPath(key);
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(data, true);
                string tmp = path + ".tmp";
                File.WriteAllText(tmp, json);
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
                File.Move(tmp, path);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonSaveService] Failed saving '{path}': {ex.Message}");
            }
        }

        public void Delete(string key)
        {
            string path = GetPath(key);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private string GetPath(string key) => Path.Combine(_rootPath, $"{key}.json");
    }
}
