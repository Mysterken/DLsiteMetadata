using System;
using System.Net.Http;
using DLsiteMetadata.Exceptions;

namespace DLsiteMetadata;

/// <summary>
///     Recognizes the notice DLsite redirects the pages to in regions it blocks. It answers 200 OK, so only the
///     final URL tells it from the page that was asked for.
/// </summary>
public static class RestrictedAccessNotice
{
    private const string PathEnd = "/restricted-access-notice";

    /// <exception cref="RegionBlockedException">The response is the notice.</exception>
    public static void ThrowIfServed(HttpResponseMessage response)
    {
        // After redirects, the request holds the URL that was finally answered.
        var path = response.RequestMessage?.RequestUri?.AbsolutePath;

        if (path?.TrimEnd('/').EndsWith(PathEnd, StringComparison.OrdinalIgnoreCase) == true)
            throw new RegionBlockedException();
    }
}
