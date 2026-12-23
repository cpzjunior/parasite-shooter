namespace ParasiteShooter;

/// <summary>Constants that describe the game as a whole.</summary>
public static class GameInfo
{
    /// <summary>Title shown on the menus (never translated: it is the brand).</summary>
    public const string Title = "PARASITE SHOOTER";

    /// <summary>Version shown on the main menu.</summary>
    public const string Version = "v1.0.0";

    /// <summary>
    /// True in Debug builds (the default of <c>dotnet run</c>). Enables cheat keys such as
    /// forcing the end of a run; Release builds never include them.
    /// </summary>
    public static bool IsDebugBuild { get; } =
#if DEBUG
        true;
#else
        false;
#endif

    /// <summary>Width of the fixed virtual resolution; the window is scaled with letterboxing.</summary>
    public const int VirtualWidth = 1280;

    /// <summary>Height of the fixed virtual resolution.</summary>
    public const int VirtualHeight = 720;
}
