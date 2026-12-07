using System.Numerics;
using MellstroynostGame.Language;
using Raylib_cs;

namespace MellstroynostGame.UI;

public static class MenuBackground
{
    public static void Draw(CyrillicFont font, string title, float time, Func<string, string> translate)
    {
        Raylib.DrawRectangle(0, 0, 1200, 760, new Color(13, 19, 30));
        for (int i = 0; i < 12; i++)
        {
            float x = (i * 157 + time * (8 + i % 4 * 3)) % 1400 - 100;
            float y = 90 + i * 67 + MathF.Sin(time * .35f + i) * 22;
            Raylib.DrawCircleV(new Vector2(x, y), 70 + i % 3 * 18, new Color(105, 156, 170, 11));
        }
        for (int i = 0; i < 5; i++)
        {
            Vector2 p = new(100 + i * 250, 100 + MathF.Sin(time + i) * 8);
            Vector2 blade = new(MathF.Cos(time * 2 + i), MathF.Sin(time * 2 + i));
            Raylib.DrawLineEx(p - blade * 33, p + blade * 33, 5, new Color(141, 199, 188, 55));
            Raylib.DrawCircleV(p, 5, new Color(224, 196, 116, 150));
        }
        Raylib.DrawRectangle(0, 0, 1200, 6, new Color(120, 211, 194));
        font.Draw(title, new Vector2(64, 48), 39, Color.White);
        font.Draw(translate("АРЕНА  /  СЕТЬ  /  БОТЫ"), new Vector2(67, 100), 15, new Color(145, 194, 194));
    }
}
