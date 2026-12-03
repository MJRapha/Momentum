// LevelCatalog.cs
//
// The list of levels, in order. Used by the main menu's level select and
// by LevelManager to find the next level. A level unlocks once the one
// before it has been finished (has a best time).
//
// To add a level: build its scene, add it to File > Build Profiles, and add
// a line here.

public static class LevelCatalog
{
    public struct LevelInfo
    {
        public string Scene;
        public string Title;

        public LevelInfo(string scene, string title)
        {
            Scene = scene;
            Title = title;
        }
    }

    public static readonly LevelInfo[] Levels =
    {
        new LevelInfo("Level_01", "First Steps"),
        new LevelInfo("Level_02", "Slide & Dash"),
    };

    public static int IndexOf(string sceneName)
    {
        for (int i = 0; i < Levels.Length; i++)
        {
            if (Levels[i].Scene == sceneName)
            {
                return i;
            }
        }
        return -1;
    }

    public static bool IsUnlocked(int index)
    {
        return index == 0 || (index > 0 && index < Levels.Length && IsCompleted(index - 1));
    }

    public static bool IsCompleted(int index)
    {
        return LevelManager.GetBestTime(Levels[index].Scene) > 0f;
    }

    /// <summary>The level after 'sceneName', or null if it's the last one (or not in the list).</summary>
    public static string NextScene(string sceneName)
    {
        int index = IndexOf(sceneName);
        return index >= 0 && index + 1 < Levels.Length ? Levels[index + 1].Scene : null;
    }
}
