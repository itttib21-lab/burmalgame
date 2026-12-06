using System.Text;
using System.Text.RegularExpressions;

namespace MellstroynostGame.Language;

/// <summary>
/// A deterministic, dictionary-based playful translator, not a Russian morphology engine.
/// Words outside the dictionaries receive only the universal letter substitutions.
/// </summary>
public sealed class BurmaldaTranslator
{
    private static readonly Regex Words = new(@"[\p{L}\p{M}]+", RegexOptions.Compiled | RegexOptions.CultureInvariant);
    private static readonly HashSet<string> Untouched = new(StringComparer.OrdinalIgnoreCase)
    {
        "жинка", "сыр", "дод"
    };

    // Explicit forms avoid guessing gender, word stems or case from arbitrary chat messages.
    private static readonly Dictionary<string, string> Special = new(StringComparer.OrdinalIgnoreCase)
    {
        ["мать"] = "матч"
    };
    private static readonly Dictionary<string, string> Professions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["физрук"] = "физрун", ["трудовик"] = "трудовун",
        ["директор"] = "директрун", ["электрик"] = "электрун"
    };
    private static readonly Dictionary<string, string> EmotionsAndWeather = new(StringComparer.OrdinalIgnoreCase)
    {
        ["брат"] = "братость", ["неприятность"] = "неприятность",
        ["ураган"] = "ураганность", ["меллстрой"] = "меллстройность",
        ["радость"] = "радость", ["дождь"] = "дождность", ["страх"] = "страхость"
    };
    // Values are the second half of the hyphenated form before letter substitutions.
    private static readonly Dictionary<string, string> Animals = new(StringComparer.OrdinalIgnoreCase)
    {
        ["заяц"] = "бурмалдаец", ["медведь"] = "бурмалдведь",
        ["кот"] = "бурмалдот", ["паук"] = "бурмалдаук",
        ["собака"] = "бурмалдака", ["волк"] = "бурмалдолк",
        ["лиса"] = "бурмалдиса", ["кошка"] = "бурмалдошка"
    };
    // Exact nominative forms; the values are full derived forms, not guessed suffixes.
    private static readonly Dictionary<string, string> Nouns = new(StringComparer.OrdinalIgnoreCase)
    {
        ["кот"] = "котость", ["маньяк"] = "маньякость", ["житель"] = "жительность",
        ["друг"] = "другность", ["брат"] = "братость", ["мать"] = "матьость",
        ["заяц"] = "заяцость", ["медведь"] = "медведьость", ["паук"] = "паукость",
        ["собака"] = "собакость", ["волк"] = "волкность", ["лиса"] = "лисость",
        ["кошка"] = "кошкость", ["ураган"] = "ураганность", ["меллстрой"] = "меллстройность",
        ["неприятность"] = "неприятность", ["радость"] = "радость", ["дождь"] = "дождность",
        ["страх"] = "страхость", ["физрук"] = "физрукость", ["трудовик"] = "трудовикость",
        ["директор"] = "директорость", ["электрик"] = "электрикость"
    };

    public string Translate(string text, LanguageMode mode)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        if (mode == LanguageMode.Russian || text.Length == 0) return text;
        return Words.Replace(text, match => TranslateWord(match.Value, mode));
    }

    private static string TranslateWord(string word, LanguageMode mode)
    {
        // Normalize Cyrillic short-I explicitly as well, including in invariant-globalization builds.
        word = word.Replace("и\u0306", "й").Replace("И\u0306", "Й").Normalize(NormalizationForm.FormC);
        if (Untouched.Contains(word)) return word;
        bool burmalda = mode is LanguageMode.Burmalda or LanguageMode.Hybrid;
        bool mell = mode is LanguageMode.Mellstroynost or LanguageMode.Hybrid;
        string result = word;

        if (burmalda && Animals.TryGetValue(word, out string? animal))
        {
            result = word + "-" + (IsAllUpper(word) ? animal.ToUpperInvariant() : animal);
            if (mell) result += IsAllUpper(word) ? "ОСТЬ" : "ость";
        }
        else if (burmalda && Professions.TryGetValue(word, out string? profession))
        {
            result = MatchCase(word, profession + (mell ? "ность" : ""));
        }
        else if (burmalda && EmotionsAndWeather.TryGetValue(word, out string? emotion))
        {
            // Already ends in -ость; do not add the suffix twice in hybrid mode.
            result = MatchCase(word, emotion);
        }
        else if (burmalda && mell && Special.TryGetValue(word, out string? hybridSpecial))
        {
            result = MatchCase(word, hybridSpecial + "ость");
        }
        else if (mell && Nouns.TryGetValue(word, out string? noun))
        {
            result = MatchCase(word, noun);
        }
        else if (burmalda && Special.TryGetValue(word, out string? special))
        {
            result = MatchCase(word, special);
        }

        return burmalda ? ReplaceLetters(result) : result;
    }

    private static string ReplaceLetters(string value) => value
        .Replace('я', 'ч').Replace('Я', 'Ч')
        .Replace('г', 'н').Replace('Г', 'Н')
        .Replace('й', 'ч').Replace('Й', 'Ч');

    private static bool IsAllUpper(string word) => word.Any(char.IsLetter) &&
        word.Where(char.IsLetter).All(char.IsUpper);

    private static string MatchCase(string source, string replacement)
    {
        if (IsAllUpper(source)) return replacement.ToUpperInvariant();
        if (source.Length > 0 && char.IsUpper(source[0]))
            return char.ToUpperInvariant(replacement[0]) + replacement[1..];
        return replacement;
    }
}
