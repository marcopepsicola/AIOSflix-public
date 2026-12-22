using System;
using AIOSflix.Core.Playback;

namespace AIOSflix.Tv.Player
{
    /// <summary>ITicker on a NUI timer (UI thread).</summary>
    public sealed class NuiTicker : ITicker
    {
        Tizen.NUI.Timer _t;
        Action _tick;

        public void Start(int intervalMs, Action tick)
        {
            Stop();
            _tick = tick;
            _t = new Tizen.NUI.Timer((uint)intervalMs);
            _t.Tick += OnTick;
            _t.Start();
        }

        public void Stop()
        {
            if (_t == null) return;
            _t.Stop();
            _t.Tick -= OnTick;
            _t = null;
        }

        bool OnTick(object sender, Tizen.NUI.Timer.TickEventArgs e)
        {
            if (_t == null) return false;
            _tick?.Invoke();
            return _t != null;
        }
    }
}
