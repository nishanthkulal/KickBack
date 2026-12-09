namespace Portfolio.Core.Save
{
    /// <summary>Persistent JSON storage abstraction.</summary>
    public interface ISaveService
    {
        T Load<T>(string key) where T : new();
        void Save<T>(string key, T data);
        void Delete(string key);
    }
}
