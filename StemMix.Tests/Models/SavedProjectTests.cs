using StemMix.Models;
using Xunit;

namespace StemMix.Tests.Models;

public sealed class SavedProjectTests
{
    [Fact]
    public void GetEqualizerGains_ReturnsPersistedTenBandGains()
    {
        var project = new SavedProject
        {
            EqualizerGainsDb = Enumerable.Range(-5, 10).Select(value => (float)value).ToList()
        };

        Assert.Equal(project.EqualizerGainsDb, project.GetEqualizerGains());
    }

    [Fact]
    public void GetEqualizerGains_FallsBackToLegacyGains()
    {
        var project = new SavedProject
        {
            LowGainDb = -2,
            MidGainDb = 3,
            HighGainDb = 5
        };

        Assert.Equal(new[] { -2f, -2f, -2f, 3f, 3f, 3f, 3f, 5f, 5f, 5f },
            project.GetEqualizerGains());
    }

    [Fact]
    public void GetEqualizerGains_ClampsInvalidPersistedValues()
    {
        var project = new SavedProject
        {
            EqualizerGainsDb = Enumerable.Repeat(30f, 10).ToList()
        };

        Assert.All(project.GetEqualizerGains(), gain => Assert.Equal(12f, gain));
    }
}
