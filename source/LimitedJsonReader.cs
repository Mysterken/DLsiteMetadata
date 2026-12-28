using System.IO;
using Newtonsoft.Json;

namespace DLsiteMetadata;

/// <summary>
///     JSON reader with a nesting limit. Plugins run on the Newtonsoft.Json 10 Playnite ships, which has none by
///     default, so working with an excessively nested answer could exhaust the stack (GHSA-5crp-9r3c-p9vr).
/// </summary>
public static class LimitedJsonReader
{
    private const int MaxDepth = 64;

    public static JsonReader Open(string json)
    {
        return new JsonTextReader(new StringReader(json)) { MaxDepth = MaxDepth };
    }
}
