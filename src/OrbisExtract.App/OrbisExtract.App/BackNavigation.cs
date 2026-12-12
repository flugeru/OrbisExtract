using System;

namespace OrbisExtract.App.Shared;

public static class BackNavigation
{
    public static Func<bool>? Handler { get; set; }
}
