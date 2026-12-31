using System.Runtime.Versioning;
using System.Threading.Tasks;
using Duack.Sample.Dungeon;
using MonoGame.Runtime.Browser.WebGL2;

namespace Duack.Sample.Dungeon;

[SupportedOSPlatform("browser")]
public static class Program
{
    public static async Task Main(string[] args)
    {
        await BrowserGame.RunAsync(new Game1());
    }
}
