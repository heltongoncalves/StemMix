using StemMix.Controllers;
using Xunit;

namespace StemMix.Tests.Controllers;

public sealed class PlaylistNavigationTests
{
    [Theory]
    [InlineData(-1, 3, 1, 0)]
    [InlineData(-1, 3, -1, -1)]
    [InlineData(0, 3, 1, 1)]
    [InlineData(1, 3, 1, 2)]
    [InlineData(2, 3, 1, -1)]
    [InlineData(1, 3, -1, 0)]
    [InlineData(0, 3, -1, -1)]
    public void GetAdjacentIndex_ReturnsExpectedIndex(
        int currentIndex,
        int itemCount,
        int direction,
        int expected)
    {
        Assert.Equal(expected, PlaylistNavigation.GetAdjacentIndex(currentIndex, itemCount, direction));
    }

    [Fact]
    public void GetInitialIndex_UsesSelectedIndexWhenValid()
    {
        Assert.Equal(2, PlaylistNavigation.GetInitialIndex(2, 4));
    }

    [Fact]
    public void GetInitialIndex_FallsBackToZero()
    {
        Assert.Equal(0, PlaylistNavigation.GetInitialIndex(-1, 4));
        Assert.Equal(-1, PlaylistNavigation.GetInitialIndex(0, 0));
    }
}
