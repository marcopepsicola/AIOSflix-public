using System.Collections.Generic;
using AIOSflix.Core.Data;

namespace AIOSflix.Core.Auth
{
    public enum TileKind { Profile, SignedInConfig, AddProfile }

    public sealed record ProfileTile(TileKind Kind, string Name, ConfigProfile Profile);

    /// <summary>Picker items: the listed profiles; when the list is empty, the signed-in config plus an "Add profile" tile.</summary>
    public static class ProfileListBuilder
    {
        public static IReadOnlyList<ProfileTile> Build(IReadOnlyList<ConfigProfile> profiles, string signedInUuid)
        {
            var tiles = new List<ProfileTile>();
            if (profiles != null)
                foreach (var p in profiles)
                    tiles.Add(new ProfileTile(TileKind.Profile, FirstOf(p.Label, p.Alias, p.Uuid), p));
            if (tiles.Count == 0)
            {
                var cfg = new ConfigProfile(null, signedInUuid, "My config", null, false, null, null, null);
                tiles.Add(new ProfileTile(TileKind.SignedInConfig, cfg.Label, cfg));
                tiles.Add(new ProfileTile(TileKind.AddProfile, "Add profile", null));
            }
            return tiles;
        }

        static string FirstOf(params string[] s)
        {
            foreach (var x in s) if (!string.IsNullOrEmpty(x)) return x;
            return "Profile";
        }
    }
}
