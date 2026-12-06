using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Language;
using MellstroynostGame.Rendering;
using Raylib_cs;

namespace MellstroynostGame.UI;

public sealed record CharacterInfo(string Lore, string[] Skills);
public static class CharacterCards
{
    private static readonly Dictionary<string, CharacterInfo> Info = new(StringComparer.OrdinalIgnoreCase)
    {
        ["arthur"] = new("Сила без границ", ["ЛКМ: удар", "ПКМ: блинк", "E: время назад", "Q: призыв Фога"]),
        ["herman"] = new("Эхо из Новгорода", ["ЛКМ: удар", "ПКМ: блинк", "E: время назад", "Q: призыв Фога"]),
        ["fog"] = new("Туман из Мурино", ["ЛКМ: когти", "ПКМ: мимикрия", "E: туман", "Q: усиление"]),
        ["mytya"] = new("Служит Мойдодруну", ["ЛКМ: пена", "ПКМ: рывок", "E: очищение", "Q: мыльная волна"]),
        ["spider"] = new("Паук из Молочного", ["ЛКМ: укус", "ПКМ: паутина", "E: прыжок", "Q: рост и скорость"])
    };
    public static void Draw(CyrillicFont font, CharacterDefinition hero, Rectangle rect, bool selected, float time,
        Func<string, string> translate, bool compact = false)
    {
        Raylib.DrawRectangleRec(rect, selected ? new Color(41, 76, 85) : new Color(25, 36, 50));
        Raylib.DrawRectangleLinesEx(rect, selected ? 3 : 1, selected ? new Color(133, 226, 203) : new Color(70, 94, 106));
        Raylib.DrawRectangle((int)rect.X + 1, (int)rect.Y + 1, (int)rect.Width - 2, 3, selected ? Color.Yellow : Color.SkyBlue);
        FighterRenderer.DrawPortrait(hero.Id, new Vector2(rect.X + rect.Width / 2, rect.Y + (compact ? 46 : 48)), hero.Id == "fog" ? 32 : 27, time);
        DrawFit(font, hero.Tag + " " + translate(hero.Name), new Vector2(rect.X + 10, rect.Y + 85), compact ? 16 : 18, Color.White, rect.Width - 20);
        DrawFit(font, translate(hero.City), new Vector2(rect.X + 10, rect.Y + 108), 13, Color.SkyBlue, rect.Width - 20);
        if (!Info.TryGetValue(hero.Id, out var info)) return;
        DrawFit(font, translate(info.Lore), new Vector2(rect.X + 10, rect.Y + 126), 12, Color.LightGray, rect.Width - 20);
        for (int i = 0; i < info.Skills.Length; i++)
            DrawFit(font, translate(info.Skills[i]), new Vector2(rect.X + 10, rect.Y + 146 + i * 17), 12, Color.White, rect.Width - 20);
    }
    private static void DrawFit(CyrillicFont font, string text, Vector2 position, float size, Color color, float width)
    {
        float actual = font.Measure(text, size).X;
        if (actual > width) size = Math.Max(8, size * width / actual);
        font.Draw(text, position, size, color);
    }
}
