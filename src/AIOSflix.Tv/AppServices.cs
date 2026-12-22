using System;
using System.IO;
using System.Net.Http;
using System.Threading;
using AIOSflix.Core.Data;
using AIOSflix.Core.Playback;
using AIOSflix.Core.Title;

namespace AIOSflix.Tv
{
    /// <summary>What screens share: session store, AIOStreams client, the active data source (live or demo), screen navigation.</summary>
    public sealed class AppServices
    {
        readonly string _root;
        public ISecureStore Store { get; }
        public AioClient Client { get; }
        public IDataSource Data { get; private set; }
        public bool Demo { get; private set; }
        public Action<Screen> Push { get; set; }
        public Action Pop { get; set; }
        public string DataDir { get; }
        const long ImageCacheMaxBytes = 150L * 1024 * 1024; // own choice: poster/backdrop files kept on the TV, oldest-used evicted first
        const int ImageDownloads = 3;                       // own choice: parallel image downloads (the TV's CPU and network are small)
        /// <summary>Remote art as local files (disk LRU, prioritised queue); screens show it through UiKit.ShowImage.</summary>
        /// <remarks>Built on first use from UI code (a screen), so its callbacks post to the same SynchronizationContext as every await in the
        /// screens (T6: capturing it inside OnCreate was unverified on the TV).</remarks>
        public ImageFileCache Images
        {
            get
            {
                return _images ?? (_images = new ImageFileCache(Path.Combine(Tizen.Applications.Application.Current.DirectoryInfo.Cache, "images"),
                    new HttpImageDownloader(new HttpClient { Timeout = TimeSpan.FromSeconds(20) }), ImageCacheMaxBytes, ImageDownloads, SynchronizationContext.Current));
            }
        }
        ImageFileCache _images;

        /// <param name="dataDir">App data dir (store.json).</param>
        /// <param name="resourceDir">Tizen resource dir ("&lt;app&gt;/res/"); its parent is the app root that "res/demo/..." paths hang off.</param>
        public AppServices(string dataDir, string resourceDir)
        {
            DataDir = dataDir;
            Store = new FileSecureStore(dataDir);
            // UseCookies off: the client keeps the session cookie itself and sends it on every call, so it does not
            // depend on the platform's cookie jar (path and Secure rules differ on the TV).
            Client = new AioClient(new HttpClientHandler { UseCookies = false });
            _root = Path.GetFullPath(Path.Combine(resourceDir, ".."));
        }

        /// <summary>Restores server + cookie from the store and switches to live data. False when the store has no usable session.</summary>
        public bool TryRestore()
        {
            Uri server;
            string cookie = Store.Get(StoreKeys.Cookie);
            if (string.IsNullOrEmpty(cookie) || !Uri.TryCreate(Store.Get(StoreKeys.Server), UriKind.Absolute, out server)) return false;
            Client.RestoreSession(server, cookie);
            Data = Live();
            Demo = false;
            return true;
        }

        /// <summary>Saves the session after sign-in (cookie, server, uuid; never the password) and switches to live data.</summary>
        public void SaveSession(Uri server, SessionInfo s, string encryptedPassword = null)
        {
            if (string.IsNullOrEmpty(Client.SessionCookie)) Store.Remove(StoreKeys.Cookie); else Store.Set(StoreKeys.Cookie, Client.SessionCookie);
            Store.Set(StoreKeys.Server, server.ToString());
            Store.Set(StoreKeys.Uuid, s.Uuid ?? "");
            if (string.IsNullOrEmpty(encryptedPassword)) Store.Remove(StoreKeys.EncryptedPassword); else Store.Set(StoreKeys.EncryptedPassword, encryptedPassword);
            Data = Live();
            Demo = false;
        }

        /// <summary>Live data through the request cache (Cache dir of the app, "requests").</summary>
        IDataSource Live()
        {
            var dir = Path.Combine(Tizen.Applications.Application.Current.DirectoryInfo.Cache, "requests");
            return new CachedDataSource(Client, new RequestCache(new FileCacheStorage(dir), new SystemClock()));
        }

        public void UseDemo()
        {
            Data = new DemoDataSource(Path.Combine(_root, "res", "demo"));
            Demo = true;
        }

        IWatchState _watch;
        string _watchUuid;
        bool _jellyfinOff;
        /// <summary>Local watch state of the current profile (also the fallback of the server one).</summary>
        public LocalWatchState Local { get; private set; }
        /// <summary>The server's Jellyfin API answered 404: progress is kept on this TV only. May be raised off the UI thread.</summary>
        public event Action WatchFellBack;
        /// <summary>The first Home row's visible posters are ready: raised once per process, on the UI thread (cold start time, T9).</summary>
        public event Action HomeFirstRowReady;
        bool _homeSignalled;
        public void SignalHomeFirstRowReady() { if (_homeSignalled) return; _homeSignalled = true; HomeFirstRowReady?.Invoke(); }
        public bool WatchIsLocalOnly { get { return _watch != null && !_watch.IsServer; } }

        /// <summary>Watch state of a profile: the server's (Jellyfin API) when signed in live, else this TV's. Demo mode is local only.</summary>
        public IWatchState WatchFor(OpenedProfile op)
        {
            if (_watch != null && _watchUuid == op.Uuid) return _watch;
            Local = new LocalWatchState(new WatchStore(Path.Combine(DataDir, "watch")), op.Uuid);
            Uri server;
            if (Demo || _jellyfinOff || !Uri.TryCreate(Store.Get(StoreKeys.Server), UriKind.Absolute, out server)) _watch = Local;
            else
            {
                var aio = new AioWatchState(new HttpClientHandler(), server, op, Local);
                aio.Log = LogWatch;
                aio.FellBackToLocal += () => { _jellyfinOff = true; WatchFellBack?.Invoke(); };
                _watch = aio;
            }
            _watchUuid = op.Uuid;
            return _watch;
        }

        TitleRatings _ratings;
        string _ratingsUuid;
        /// <summary>Title ratings of a profile: stored on this TV, mirrored to the server when signed in live (same test as WatchFor).</summary>
        public TitleRatings RatingsFor(OpenedProfile op)
        {
            if (_ratings != null && _ratingsUuid == op.Uuid) return _ratings;
            RatingMirror mirror = null;
            Uri server;
            if (!Demo && !_jellyfinOff && Uri.TryCreate(Store.Get(StoreKeys.Server), UriKind.Absolute, out server))
                mirror = new RatingMirror(new HttpClientHandler(), server, op);
            _ratings = new TitleRatings(new RatingStore(Path.Combine(DataDir, "ratings")), mirror, op.Uuid);
            _ratingsUuid = op.Uuid;
            return _ratings;
        }

        void LogWatch(string line)
        {
            try { File.AppendAllText(Path.Combine(DataDir, "watch.log"), DateTime.Now.ToString("s") + " " + line + "\n"); } catch (Exception) { }
        }

        /// <summary>File path for a poster/backdrop url: http(s) urls pass through, "res/..." hangs off the app root.</summary>
        public string ImagePath(string url)
        {
            if (string.IsNullOrEmpty(url)) return null;
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) return url;
            return Path.Combine(_root, url.Replace('/', Path.DirectorySeparatorChar));
        }

        /// <summary>Own avatar art (scripts/make_brand_assets.py) by profile index (8 images, wraps).</summary>
        public string Avatar(int index) { return ImagePath("res/ui/avatar-" + (index % 8 + 1) + ".png"); }

        /// <summary>Message safe to show: T2's text for AioException, else a generic line (never the exception text).</summary>
        public static string Message(Exception e)
        {
            var a = e as AioException;
            return a != null ? a.UserMessage : "Something went wrong (" + e.GetType().Name + ").";
        }
    }
}
