using System.Globalization;

namespace MellstroynostGame.Language;

public enum TextKey
{
    Play, CreateServer, Join, SelectCharacter, SelectCity, Victory, Defeat,
    Language, RussianLanguage, HybridLanguage, KillFeed, Chat
}

/// <summary>Local display preference. Store/transmit original chat and player names, not translated text.</summary>
public sealed class LocalizationService
{
    private static readonly IReadOnlyDictionary<TextKey, (string Russian, string Hybrid)> Phrases =
        new Dictionary<TextKey, (string, string)>
        {
            [TextKey.Play] = ("Играть", "Влететь в меллстройность"),
            [TextKey.CreateServer] = ("Создать сервер", "Сотворить серверность"),
            [TextKey.Join] = ("Войти", "Влететь в бурмалдность"),
            [TextKey.SelectCharacter] = ("Выбор персонажа", "Выбор бурмалдного бойца"),
            [TextKey.SelectCity] = ("Выбор города", "Выбор муринсконорода"),
            [TextKey.Victory] = ("Победа", "Победность!"),
            [TextKey.Defeat] = ("Поражение", "Пораженность..."),
            [TextKey.Language] = ("Язык", "Чзык"),
            [TextKey.RussianLanguage] = ("Обычный русский", "Обычный русский"),
            [TextKey.HybridLanguage] = ("Муринско-Меллстройный", "Муринско-Меллстройный"),
            [TextKey.KillFeed] = ("{0} победил {1}", "{0} отправил в пораженность {1}"),
            [TextKey.Chat] = ("{0}: {1}", "{0}: {1}")
        };

    private readonly BurmaldaTranslator _translator = new();
    private LanguageMode _mode = LanguageMode.Hybrid;

    public LanguageMode Mode
    {
        get => _mode;
        set
        {
            if (!Enum.IsDefined(value)) throw new ArgumentOutOfRangeException(nameof(value));
            _mode = value;
        }
    }

    /// <summary>Menu's two options; detailed translator modes can still be selected programmatically.</summary>
    public void SetFunnyLanguage(bool enabled) => Mode = enabled ? LanguageMode.Hybrid : LanguageMode.Russian;

    public string Get(TextKey key)
    {
        if (!Phrases.TryGetValue(key, out var phrase)) throw new ArgumentOutOfRangeException(nameof(key));
        return Mode switch
        {
            LanguageMode.Russian => phrase.Russian,
            LanguageMode.Hybrid => phrase.Hybrid,
            _ => _translator.Translate(phrase.Russian, Mode)
        };
    }

    public string TranslateText(string originalText) => _translator.Translate(originalText, Mode);

    // Substitution happens after localization so names are never modified or interpreted as a format string.
    public string FormatKillFeed(string killerName, string victimName) =>
        string.Format(CultureInfo.InvariantCulture, Get(TextKey.KillFeed), killerName, victimName);

    public string FormatChat(string senderName, string originalMessage) =>
        string.Format(CultureInfo.InvariantCulture, Get(TextKey.Chat), senderName, TranslateText(originalMessage));
}
