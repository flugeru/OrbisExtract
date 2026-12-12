using System;

namespace OrbisExtract.App.Shared;

/// <summary>Ponte entre o botão voltar do Android e a navegação interna do app.</summary>
public static class BackNavigation
{
    public static Func<bool>? Handler { get; set; }
}
