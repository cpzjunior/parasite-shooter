using System.Runtime.Versioning;
using System.Threading.Tasks;
using MonoGame.Runtime.Browser.WebGL2;

namespace ParasiteShooter.Browser;

/// <summary>Entry point in the browser. The page (wwwroot/index.html) downloads the game and calls it.</summary>
[SupportedOSPlatform("browser")]
internal static class Program
{
    /// <summary>Runs the game until the tab is closed.</summary>
    private static async Task Main() => await BrowserGame.RunAsync(new ParasiteGame(new WebPlatform()));
}
