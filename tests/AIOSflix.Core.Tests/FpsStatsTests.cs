using AIOSflix.Core;
using Xunit;

public class FpsStatsTests
{
    [Fact]
    public void SixtyFpsSteady()
    {
        var s = new FpsStats();
        for (int i = 0; i <= 120; i++) s.Tick(i * 1000.0 / 60);
        Assert.InRange(s.Fps, 59, 61);
        Assert.InRange(s.P95FrameMs, 16, 17);
    }
}
