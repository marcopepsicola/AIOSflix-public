using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace AIOSflix.Core.Data
{
    public interface ISecureStore
    {
        string Get(string key);
        void Set(string key, string value);
        void Remove(string key);
    }

    /// <summary>The only keys ever stored. The plaintext password is never stored.</summary>
    public static class StoreKeys
    {
        public const string Cookie = "cookie";
        public const string Server = "server";
        public const string Uuid = "uuid";
        public const string EncryptedPassword = "encryptedPassword";
    }

    /// <summary>JSON file store (store.json) in the app data directory.</summary>
    public sealed class FileSecureStore : ISecureStore
    {
        readonly string _file;
        public FileSecureStore(string dir) { _file = Path.Combine(dir, "store.json"); }

        Dictionary<string, string> Load()
        {
            if (!File.Exists(_file)) return new Dictionary<string, string>();
            try { return JsonConvert.DeserializeObject<Dictionary<string, string>>(File.ReadAllText(_file)) ?? new Dictionary<string, string>(); }
            catch (JsonException) { return new Dictionary<string, string>(); }
        }

        void Save(Dictionary<string, string> d)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file));
            File.WriteAllText(_file, JsonConvert.SerializeObject(d));
        }

        public string Get(string key) => Load().TryGetValue(key, out var v) ? v : null;
        public void Set(string key, string value) { var d = Load(); d[key] = value; Save(d); }
        public void Remove(string key) { var d = Load(); if (d.Remove(key)) Save(d); }
    }
}
