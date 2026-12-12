using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace OrbisExtract.App.Localization;

/// <summary>
/// Idiomas da interface, os mesmos do flugel.dev. O texto-fonte do código é português; cada idioma
/// tem um arquivo <c>Strings/&lt;código&gt;.tsv</c> (chave em português, tabulação, tradução).
/// </summary>
public static class AppLanguage
{
    public sealed record Language(string Code, string Name);

    /// <summary>Nomes na própria língua, como no seletor do site.</summary>
    public static readonly IReadOnlyList<Language> Languages =
    [
        new("en", "English"), new("pt", "Português"), new("es", "Español"), new("fr", "Français"),
        new("de", "Deutsch"), new("it", "Italiano"), new("ru", "Русский"), new("ja", "日本語"),
        new("zh", "简体中文"), new("ko", "한국어"), new("tr", "Türkçe"), new("id", "Bahasa Indonesia")
    ];

    private static readonly string PreferencePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "OrbisExtract", "language.txt");
    private static readonly Dictionary<string, Dictionary<string, string>> Loaded = new(StringComparer.Ordinal);

    public static event Action? Changed;
    public static string Mode { get; private set; } = LoadMode();

    /// <summary>Código do idioma em uso (nunca "system").</summary>
    public static string Code => Mode == "system" ? FromSystem() : Mode;

    public static bool IsEnglish => Code == "en";
    public static bool IsPortuguese => Code == "pt";

    private static string FromSystem()
    {
        var culture = CultureInfo.CurrentUICulture;
        var code = culture.TwoLetterISOLanguageName.ToLowerInvariant();
        foreach (var language in Languages)
            if (language.Code == code) return code;
        return "en";
    }

    public static string Text(string portuguese)
    {
        var code = Code;
        if (code == "pt") return portuguese;
        if (Table(code).TryGetValue(portuguese, out var translated)) return translated;
        if (code != "en" && Table("en").TryGetValue(portuguese, out var english)) return english;
        return portuguese;
    }

    /// <summary>Traduz uma mensagem inteira ou só o começo conhecido dela (o resto é dado dinâmico).</summary>
    public static string Message(string message)
    {
        var code = Code;
        if (code == "pt") return message;
        var table = Table(code);
        var fallback = code == "en" ? null : Table("en");
        if (table.TryGetValue(message, out var exact)) return exact;
        if (fallback is not null && fallback.TryGetValue(message, out var exactEnglish)) return exactEnglish;
        return TranslatePrefix(table, message) ?? (fallback is null ? null : TranslatePrefix(fallback, message)) ?? message;
    }

    private static string? TranslatePrefix(Dictionary<string, string> table, string message)
    {
        string? best = null, bestTranslation = null;
        foreach (var (original, translation) in table)
        {
            if (best is not null && original.Length <= best.Length) continue;
            var open = original.EndsWith(' ') || original.EndsWith('\'');
            if (message.StartsWith(original + " ", StringComparison.Ordinal) || open && message.StartsWith(original, StringComparison.Ordinal))
            {
                best = original;
                bestTranslation = translation;
            }
        }
        return best is null ? null : bestTranslation + message[best.Length..];
    }

    public static void SetMode(string mode)
    {
        if (!IsValid(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        if (Mode == mode) return;
        Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath)!);
        File.WriteAllText(PreferencePath, mode);
        Mode = mode;
        Changed?.Invoke();
    }

    private static bool IsValid(string mode) =>
        mode == "system" || Languages.Any(language => language.Code == mode);

    private static string LoadMode()
    {
        try
        {
            var value = File.ReadAllText(PreferencePath).Trim();
            return IsValid(value) ? value : "system";
        }
        catch (IOException) { return "system"; }
        catch (UnauthorizedAccessException) { return "system"; }
    }

    private static Dictionary<string, string> Table(string code)
    {
        lock (Loaded)
        {
            if (Loaded.TryGetValue(code, out var table)) return table;
            table = new Dictionary<string, string>(StringComparer.Ordinal);
            using var stream = typeof(AppLanguage).Assembly.GetManifestResourceStream($"OrbisExtract.Strings.{code}.tsv");
            if (stream is not null)
            {
                using var reader = new StreamReader(stream);
                while (reader.ReadLine() is { } line)
                {
                    var tab = line.IndexOf('\t');
                    if (tab <= 0) continue;
                    table[Unescape(line[..tab])] = Unescape(line[(tab + 1)..]);
                }
            }
            return Loaded[code] = table;
        }
    }

    private static string Unescape(string text)
    {
        if (!text.Contains('\\')) return text;
        var result = new System.Text.StringBuilder(text.Length);
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] != '\\' || i + 1 >= text.Length) { result.Append(text[i]); continue; }
            i++;
            result.Append(text[i] switch { 'n' => '\n', 't' => '\t', var other => other });
        }
        return result.ToString();
    }
}
