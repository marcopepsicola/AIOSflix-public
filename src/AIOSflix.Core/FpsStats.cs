using System;
using System.Collections.Generic;

namespace AIOSflix.Core
{
    /// <summary>Rolling 1 s fps and p95 frame time (ms) over the same window.</summary>
    public class FpsStats
    {
        private readonly Queue<KeyValuePair<double, double>> _frames = new Queue<KeyValuePair<double, double>>();
        private double _lastMs = -1;

        /// <summary>Record a frame at absolute time nowMs.</summary>
        public void Tick(double nowMs)
        {
            if (_lastMs >= 0) _frames.Enqueue(new KeyValuePair<double, double>(nowMs, nowMs - _lastMs));
            _lastMs = nowMs;
            while (_frames.Count > 0 && nowMs - _frames.Peek().Key > 1000) _frames.Dequeue();
        }

        public int Fps => _frames.Count;

        public double P95FrameMs
        {
            get
            {
                if (_frames.Count == 0) return 0;
                var d = new List<double>();
                foreach (var f in _frames) d.Add(f.Value);
                d.Sort();
                int i = (int)Math.Ceiling(d.Count * 0.95) - 1;
                return d[Math.Max(0, i)];
            }
        }
    }
}
