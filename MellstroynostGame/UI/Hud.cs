using System.Numerics;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Language;
using MellstroynostGame.Network;
using Raylib_cs;

namespace MellstroynostGame.UI;

public static class Hud
{
    public static void Draw(CyrillicFont font, FighterState self, Func<string, string> translate)
    {
        Raylib.DrawRectangle(0, 700, 1200, 60, new Color(16, 23, 36, 245));
        float hp = self.MaxHealth > 0 ? Math.Clamp(self.Health / self.MaxHealth, 0, 1) : 0;
        Raylib.DrawRectangle(15, 708, 245, 13, new Color(55, 62, 67));
        Raylib.DrawRectangle(15, 708, (int)(245 * hp), 13, new Color(91, 217, 151));
        font.Draw($"HP {MathF.Ceiling(self.Health)}/{self.MaxHealth:0}", new Vector2(18, 725), 14, Color.White);
        if (self.CharacterId is "arthur" or "herman" || self.Rage > 0)
        {
            font.Draw(translate("Гнев") + $" {self.Rage:0}%", new Vector2(145, 725), 13, Color.Orange);
            Raylib.DrawRectangle(15, 744, 245, 5, new Color(68, 49, 45));
            Raylib.DrawRectangle(15, 744, (int)(245 * Math.Clamp(self.Rage / 100, 0, 1)), 5, Color.Orange);
        }
        string[] keys = ["ЛКМ", "ПКМ", "E", "Q"];
        float[] cooldowns = [self.PrimaryCooldown, self.SecondaryCooldown, self.AbilityCooldown, self.UltimateCooldown];
        float[] maxima = self.MaxCooldowns is { Length: 4 } ? self.MaxCooldowns : [1, 1, 1, 1];
        Color[] colors = [new(216, 167, 98), new(95, 174, 218), new(125, 202, 172), new(195, 120, 205)];
        for (int i = 0; i < 4; i++)
        {
            int x = 345 + i * 112;
            Raylib.DrawRectangle(x, 705, 102, 47, new Color(42, 52, 67));
            Raylib.DrawRectangle(x + 4, 709, 31, 31, colors[i]);
            font.Draw(keys[i], new Vector2(x + 5, 744), 11, Color.White);
            float ratio = maxima[i] > 0 ? Math.Clamp(cooldowns[i] / maxima[i], 0, 1) : 0;
            if (ratio > 0) Raylib.DrawRectangle(x + 4, 709, 31, (int)(31 * ratio), new Color(0, 0, 0, 170));
            font.Draw(cooldowns[i] > 0 ? cooldowns[i].ToString("0.0") : translate("Готов"), new Vector2(x + 39, 716), 13, Color.White);
        }
        font.Draw(translate("T — насмешка"), new Vector2(825, 709), 14, Color.LightGray);
        font.Draw(translate("Enter — чат  |  Tab — счёт"), new Vector2(825, 733), 13, Color.LightGray);
    }
    public static void DrawMinimap(ArenaDefinition map, IEnumerable<FighterState> fighters, FighterState self)
    {
        const float x = 18, y = 20, w = 200, h = 122;
        Raylib.DrawRectangle((int)x - 4, (int)y - 4, (int)w + 8, (int)h + 8, new Color(8, 15, 23, 210));
        Raylib.DrawRectangle((int)x, (int)y, (int)w, (int)h, new Color(42, 55, 61, 235));
        foreach (var wall in map.Walls)
            Raylib.DrawRectangle((int)(x + wall.Bounds.X / map.Width * w), (int)(y + wall.Bounds.Y / map.Height * h),
                Math.Max(1, (int)(wall.Bounds.Width / map.Width * w)), Math.Max(1, (int)(wall.Bounds.Height / map.Height * h)), Color.Gray);
        foreach (var f in fighters.Where(f => f.Alive))
        {
            Vector2 p = new(x + f.Position.X / map.Width * w, y + f.Position.Y / map.Height * h);
            Color color = f.Id == self.Id ? Color.Yellow : f.Team == self.Team ? Color.SkyBlue : Color.Red;
            Raylib.DrawCircleV(p, f.Id == self.Id ? 4 : 3, color);
        }
        Raylib.DrawRectangleLines((int)x, (int)y, (int)w, (int)h, Color.LightGray);
    }
    public static void DrawFeed(CyrillicFont font, IEnumerable<string> messages)
    {
        int y = 18;
        foreach (string message in messages.TakeLast(5))
        {
            float textWidth = font.Measure(message, 16).X;
            int x = Math.Max(240, 1180 - (int)textWidth - 12);
            Raylib.DrawRectangle(x - 6, y - 3, 1190 - x, 23, new Color(12, 19, 29, 190));
            font.Draw(message, new Vector2(x, y), 16, Color.White);
            y += 27;
        }
    }
}
