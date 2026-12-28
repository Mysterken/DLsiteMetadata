using System;

namespace DLsiteMetadata.Exceptions;

/// <summary>DLsite served its restricted access notice instead of the page that was asked for.</summary>
public class RegionBlockedException : Exception
{
    public RegionBlockedException()
        : base("DLsite is currently blocking access to its pages from your region.") { }
}
