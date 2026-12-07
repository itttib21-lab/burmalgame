using MellstroynostGame.Language;

var translator = new BurmaldaTranslator();
int failures = 0;
void Check(string name, string expected, string actual)
{
    if (expected == actual) return;
    Console.Error.WriteLine($"FAIL {name}: expected [{expected}], got [{actual}]");
    failures++;
}

Check("ordinary Russian unchanged", "Я, Группа!", translator.Translate("Я, Группа!", LanguageMode.Russian));
Check("letter case, punctuation", "Ч, Батч! Нруппа, Друн; мач, ЧЧН.",
    translator.Translate("Я, Батя! Группа, Друг; май, ЯЙГ.", LanguageMode.Burmalda));
Check("decomposed Unicode", "ч", translator.Translate("и\u0306", LanguageMode.Burmalda));
Check("hybrid relative", "Матчость", translator.Translate("Мать", LanguageMode.Hybrid));
Check("relatives", "Матч и МАТЧ", translator.Translate("Мать и МАТЬ", LanguageMode.Burmalda));
Check("jobs", "Физрун Трудовун Директрун Электрун",
    translator.Translate("Физрук Трудовик Директор Электрик", LanguageMode.Burmalda));
Check("hybrid job and friend", "Друнность Директрунность",
    translator.Translate("Друг Директор", LanguageMode.Hybrid));
Check("mell nouns", "Котость Маньякость Жительность",
    translator.Translate("Кот Маньяк Житель", LanguageMode.Mellstroynost));
Check("weather and exceptions", "братость непричтность урананность меллстрочность; жинка СЫР Дод",
    translator.Translate("брат неприятность ураган меллстрой; жинка СЫР Дод", LanguageMode.Hybrid));
Check("animals", "зачц-бурмалдаец медведь-бурмалдведь кот-бурмалдот паук-бурмалдаук",
    translator.Translate("заяц медведь кот паук", LanguageMode.Burmalda));
Check("animal capitals", "КОТ-БУРМАЛДОТ Зачц-бурмалдаец",
    translator.Translate("КОТ Заяц", LanguageMode.Burmalda));
Check("hybrid animal", "кот-бурмалдотость", translator.Translate("кот", LanguageMode.Hybrid));
Check("unknown words aren't guessed", "быстро идем", translator.Translate("быстро идем", LanguageMode.Mellstroynost));
Check("exceptions whole words", "сыр сырок", translator.Translate("сыр сырок", LanguageMode.Hybrid));
Check("empty", "", translator.Translate("", LanguageMode.Hybrid));

var localization = new LocalizationService();
Check("default hybrid", "Победность!", localization.Get(TextKey.Victory));
Check("chat name and braces", "Я{0}: Друнность {1}", localization.FormatChat("Я{0}", "Друг {1}"));
Check("kill names", "Я отправил в пораженность Друг", localization.FormatKillFeed("Я", "Друг"));
localization.SetFunnyLanguage(false);
Check("switch UI", "Играть", localization.Get(TextKey.Play));
Check("switch chat", "Я: Друг", localization.FormatChat("Я", "Друг"));
Check("switch kill feed", "Я победил Друг", localization.FormatKillFeed("Я", "Друг"));
localization.SetFunnyLanguage(true);
Check("switch back", "Победность!", localization.Get(TextKey.Victory));

try { translator.Translate("test", (LanguageMode)99); Console.Error.WriteLine("FAIL invalid mode"); failures++; }
catch (ArgumentOutOfRangeException) { }
try { translator.Translate(null!, LanguageMode.Hybrid); Console.Error.WriteLine("FAIL null text"); failures++; }
catch (ArgumentNullException) { }

if (failures > 0) return 1;
Console.WriteLine("All language tests passed.");
return 0;
