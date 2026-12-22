using System;
using System.Diagnostics;
using System.IO;
using AIOSflix.Core;
using AIOSflix.Core.Auth;
using AIOSflix.Core.Focus;
using AIOSflix.Tv.Ui;
using AIOSflix.Tv.Player;
using Tizen.NUI;
using Tizen.NUI.BaseComponents;

namespace AIOSflix.Tv
{
    // Per-frame callback registered on the Window (Tizen.NUI.Window.AddFrameCallback, API8 docs).
    internal class FrameProbe : FrameCallbackInterface
    {
        public Action<double> Frame;
        public override void OnUpdate(float elapsedSeconds) { Frame?.Invoke(0); }
    }

    public class App : NUIApplication
    {
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly FpsStats _stats = new FpsStats();
        private TextLabel _fps, _key;
        private Tizen.NUI.Timer _ui, _frameTimer;
        private object _probe; // a FrameProbe; typed object so App loads without Tizen.NUI.FrameCallbackInterface
        private long _frames;
        private long _startMs = -1; // cold start: process start until the first Home row's posters are ready
        private string _mode = "frame-cb";
        private bool _overlay = true;
        private ScreenStack _screens;
        private AppServices _svc;
        private View _bar;
        private Tizen.NUI.Capture _capture;
        private TextLabel _toast;
        private Tizen.NUI.Timer _toastTimer;

        protected override void OnCreate()
        {
            base.OnCreate();
            try
            {
                Build();
            }
            catch (Exception ex)
            {
                Fail(ex);
            }
        }

        private void Build()
        {
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Fail(e.ExceptionObject as Exception);
            System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (s, e) => Fail(e.Exception);

            var window = Window.Instance;
            window.WindowSize = new Size2D(1920, 1080);
            window.BackgroundColor = Color.Black;

            _screens = new ScreenStack(window, () => Exit());
            var dirs = Tizen.Applications.Application.Current.DirectoryInfo;
            // Bundled Inter (OFL), registered before any label exists so FontFamily "Inter" resolves.
            FontClient.Instance.AddCustomFontDirectory(System.IO.Path.Combine(dirs.Resource, "res", "fonts"));
            _svc = new AppServices(dirs.Data, dirs.Resource);
            // Screens added later would cover the FPS overlay, so it is raised after every push.
            _svc.Push = s => { _screens.Push(s); RaiseOverlay(); SyncWindow(); };
            _svc.Pop = () => { _screens.Pop(); SyncWindow(); };
            _svc.HomeFirstRowReady += RecordStartup;
            _fps = Overlay(60, "FPS 0 | p95 0.0 ms");
            _key = Overlay(110, "Key: -");

            // Root screen: profile picker when a session is saved (and its server address parses), else sign-in.
            if (StartupRoute.Choose(_svc.Store) == StartRoute.Profiles && _svc.TryRestore()) _screens.Push(new ProfileScreen(_svc));
            else _screens.Push(new SignInScreen(_svc));
            window.Add(_fps);
            window.Add(_key);

            // Keeps the renderer busy so FPS measures real frame cost, not idle (DALi renders only on change).
            _bar = new View { BackgroundColor = Color.Red, Size = new Size(40, 8), Position = new Position(190, 1040) };
            window.Add(_bar);
            var anim = new Animation(2000) { Looping = true };
            anim.AnimateTo(_bar, "PositionX", 1500.0f);
            anim.Play();

            window.KeyEvent += OnKey;

            // FrameProbe derives from a Tizen.NUI type that this TV's runtime does not have (TypeLoadException
            // at JIT time), so it lives in its own method: a failure there only switches to the timer.
            try { StartFrameCallback(window); }
            catch (Exception) { _mode = "timer"; }
            if (_mode == "timer") StartFrameTimer();

            _ui = new Tizen.NUI.Timer(500);
            _ui.Tick += OnUiTick;
            _ui.Start();
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private void StartFrameCallback(Window window)
        {
            var probe = new FrameProbe { Frame = _ => OnFrame() };
            window.AddFrameCallback(probe);
            _probe = probe;
        }

        private void RaiseOverlay()
        {
            _fps?.RaiseToTop();
            _key?.RaiseToTop();
            _bar?.RaiseToTop();
        }

        private static TextLabel Overlay(int y, string text) => new TextLabel
        {
            Text = text,
            TextColor = Color.White,
            PointSize = 22,
            HorizontalAlignment = HorizontalAlignment.End,
            Position = new Position(1920 - 20 - 700, y),
            Size = new Size(700, 40),
        };

        private void StartFrameTimer()
        {
            _mode = "timer";
            _frameTimer = new Tizen.NUI.Timer(16);
            _frameTimer.Tick += (s, e) => { OnFrame(); return true; };
            _frameTimer.Start();
        }

        private void OnFrame()
        {
            _frames++;
            _stats.Tick(_clock.Elapsed.TotalMilliseconds);
        }

        private bool OnUiTick(object sender, Tizen.NUI.Timer.TickEventArgs e)
        {
            if (_mode == "frame-cb" && _frames == 0 && _clock.Elapsed.TotalSeconds > 3) StartFrameTimer();
            _fps.Text = $"FPS {_stats.Fps} | p95 {_stats.P95FrameMs:F1} ms" + (_mode == "timer" ? " (timer)" : "") + (_startMs >= 0 ? " | start " + _startMs + " ms" : "");
            return true;
        }

        // T9: cold start time, shown on the FPS overlay and appended to Data/startup.log. Cache hit = a catalog came from the saved copy.
        private void RecordStartup()
        {
            _startMs = _clock.ElapsedMilliseconds;
            bool hit = (_svc.Data as AIOSflix.Core.Data.CachedDataSource)?.CatalogServedFromCache ?? false;
            try
            {
                string dir = Tizen.Applications.Application.Current.DirectoryInfo.Data;
                File.AppendAllText(System.IO.Path.Combine(dir, "startup.log"), AIOSflix.Core.Playback.StartupTiming.FormatLine(DateTime.Now, _startMs, _svc.Demo, hit) + "\n");
            }
            catch (Exception) { }
        }

        private void OnKey(object sender, Window.KeyEventArgs e)
        {
            if (e.Key.State != Key.StateType.Down) return;
            var name = e.Key.KeyPressedName;
            _key.Text = "Key: " + name;
            var action = KeyMap.Map(name);
            if (action == KeyAction.ToggleFps)
            {
                _overlay = !_overlay;
                _fps.Opacity = _overlay ? 1.0f : 0.0f;
                _screens.Top?.OnKey(action); // the player screen shows its debug line with the same key
            }
            else if (action == KeyAction.Capture) StartCapture();
            else _screens.OnKey(action);
            SyncWindow();
        }

        // T7: screenshot of the window's default layer to Data/captures/<specId>-<n>.png, overlays hidden meanwhile.
        private void StartCapture()
        {
            if (_capture != null) return;
            var dir = System.IO.Path.Combine(Tizen.Applications.Application.Current.DirectoryInfo.Data, "captures");
            Directory.CreateDirectory(dir);
            var name = CaptureName.Next(_screens.Top?.SpecId ?? "screen", n => File.Exists(System.IO.Path.Combine(dir, n)));
            float fpsOp = _fps.Opacity, keyOp = _key.Opacity;
            _fps.Opacity = 0.0f; _key.Opacity = 0.0f;
            _capture = new Tizen.NUI.Capture();
            _capture.Finished += (s, ev) =>
            {
                _fps.Opacity = fpsOp; _key.Opacity = keyOp;
                _capture = null;
                ShowToast(ev.Success ? "Saved " + name : "Capture failed");
            };
            _capture.Start(Window.Instance.GetDefaultLayer(), new Size(1920, 1080), System.IO.Path.Combine(dir, name));
        }

        private void ShowToast(string text)
        {
            _toast?.Unparent();
            _toastTimer?.Stop();
            _toast = Overlay(160, text);
            Window.Instance.Add(_toast);
            _toastTimer = new Tizen.NUI.Timer(2000);
            _toastTimer.Tick += (s, e) => { _toast?.Unparent(); _toast = null; return false; };
            _toastTimer.Start();
        }

        // The video plays under the window, so the window must be transparent while the player is on top.
        private void SyncWindow()
        {
            Window.Instance.BackgroundColor = _screens.Top is PlayerScreen ? Color.Transparent : Color.Black;
        }

        private void Fail(Exception ex)
        {
            string msg = ex == null ? "unknown error" : ex.ToString();
            try
            {
                string dir = Tizen.Applications.Application.Current.DirectoryInfo.Data;
                File.AppendAllText(System.IO.Path.Combine(dir, "crash.log"), DateTime.Now.ToString("o") + "\n" + msg + "\n\n");
            }
            catch (Exception) { }
            try
            {
                var w = Window.Instance;
                var bg = new View { BackgroundColor = Color.Red, Size = new Size(1920, 1080) };
                var t = new TextLabel
                {
                    Text = msg,
                    TextColor = Color.White,
                    PointSize = 16,
                    MultiLine = true,
                    Position = new Position(40, 40),
                    Size = new Size(1840, 1000),
                };
                bg.Add(t);
                w.Add(bg);
            }
            catch (Exception) { }
        }
    }
}
