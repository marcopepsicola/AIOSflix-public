using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace AIOSflix.Core.Playback
{
    public sealed class WatchEntry
    {
        public string Type { get; set; }
        public string MetaId { get; set; }
        public string VideoId { get; set; }
        public string Name { get; set; }
        public string Image { get; set; }
        public long PositionMs { get; set; }
        public long DurationMs { get; set; }
        public DateTime UpdatedUtc { get; set; }
    }

    /// <summary>Local watch history: one JSON file per profile uuid in a directory, newest first, last 50, keyed metaId+videoId.</summary>
    public sealed class WatchStore
    {
        public const int MaxEntries = 50;
        readonly string _dir;

        public WatchStore(string dir) { _dir = dir; }

        string PathFor(string profileUuid) =>
            Path.Combine(_dir, string.Concat(profileUuid.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".json");

        public IReadOnlyList<WatchEntry> Load(string profileUuid)
        {
            var p = PathFor(profileUuid);
            if (!File.Exists(p)) return new List<WatchEntry>();
            try { return JsonConvert.DeserializeObject<List<WatchEntry>>(File.ReadAllText(p)) ?? new List<WatchEntry>(); }
            catch (JsonException) { return new List<WatchEntry>(); }
        }

        public WatchEntry Get(string profileUuid, string metaId, string videoId) =>
            Load(profileUuid).FirstOrDefault(e => e.MetaId == metaId && e.VideoId == videoId);

        public void Save(string profileUuid, WatchEntry entry)
        {
            var l = Load(profileUuid).Where(e => !(e.MetaId == entry.MetaId && e.VideoId == entry.VideoId)).ToList();
            l.Insert(0, entry);
            Write(profileUuid, l.Take(MaxEntries).ToList());
        }

        public void Remove(string profileUuid, string metaId, string videoId) =>
            Write(profileUuid, Load(profileUuid).Where(e => !(e.MetaId == metaId && e.VideoId == videoId)).ToList());

        void Write(string profileUuid, List<WatchEntry> l)
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(PathFor(profileUuid), JsonConvert.SerializeObject(l, Formatting.Indented));
        }
    }
}
