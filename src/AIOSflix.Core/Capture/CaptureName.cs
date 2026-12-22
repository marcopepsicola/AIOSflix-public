using System;

namespace AIOSflix.Core
{
    /// <summary>Screenshot file names: "&lt;specId&gt;-&lt;n&gt;.png", n = first free integer from 1.</summary>
    public static class CaptureName
    {
        public static string Next(string specId, Func<string, bool> exists)
        {
            for (int n = 1; ; n++)
            {
                var name = specId + "-" + n + ".png";
                if (!exists(name)) return name;
            }
        }
    }
}
