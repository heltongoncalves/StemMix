namespace StemMix.Controllers;

public static class PlaylistNavigation
{
    public static int GetAdjacentIndex(int currentIndex, int itemCount, int direction)
    {
        if (itemCount <= 0)
        {
            return -1;
        }

        var nextIndex = currentIndex < 0
            ? direction > 0 ? 0 : -1
            : currentIndex + direction;
        return nextIndex >= 0 && nextIndex < itemCount ? nextIndex : -1;
    }

    public static int GetInitialIndex(int selectedIndex, int itemCount)
    {
        if (itemCount <= 0)
        {
            return -1;
        }
        return selectedIndex >= 0 && selectedIndex < itemCount ? selectedIndex : 0;
    }
}
