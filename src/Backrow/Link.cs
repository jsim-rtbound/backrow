#if __WASM__
using System.Runtime.InteropServices.JavaScript;
#endif

namespace Backrow;

/// <summary>Reads and writes the address bar when there is one.</summary>
public static partial class Link
{
#if __WASM__
    [JSImport("globalThis.backrow.address")]
    private static partial string Address();

    [JSImport("globalThis.backrow.query")]
    private static partial string Query();

    public static string? Incoming => Query();
    public static string Around(string card) => $"{Address()}?seat={card}";
#else
    public static string? Incoming => Environment.GetCommandLineArgs().Skip(1).FirstOrDefault(a => a.Contains("BR1.", StringComparison.Ordinal));
    public static string Around(string card) => card;
#endif
}
