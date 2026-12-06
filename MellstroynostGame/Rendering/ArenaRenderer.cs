using System.Numerics;
using MellstroynostGame.Game.Maps;
using Raylib_cs;

namespace MellstroynostGame.Rendering;

public static class ArenaRenderer
{
    private static Color C(Rgb rgb, byte alpha = 255) => new(rgb.R, rgb.G, rgb.B, alpha);
    public static void Draw(ArenaDefinition map, ArenaRuntime runtime, float time)
    {
        Raylib.DrawRectangle(0, 0, (int)map.Width, (int)map.Height, C(map.Palette.Ground));
        if (map.Id == "city-village")
            Raylib.DrawRectangle((int)(map.Width / 2), 0, (int)(map.Width / 2), (int)map.Height, new Color(119, 99, 68));
        for (int x = 0; x <= map.Width; x += 80) Raylib.DrawLine(x, 0, x, (int)map.Height, C(map.Palette.Grid, 130));
        for (int y = 0; y <= map.Height; y += 80) Raylib.DrawLine(0, y, (int)map.Width, y, C(map.Palette.Grid, 130));
        for (int i = 0; i < map.Hazards.Count; i++) DrawHazard(map, runtime, map.Hazards[i], i, time);
        foreach (var wall in map.Walls)
        {
            var b = wall.Bounds;
            var rect = new Rectangle(b.X, b.Y, b.Width, b.Height);
            Raylib.DrawRectangle((int)b.X + 5, (int)b.Y + 6, (int)b.Width, (int)b.Height, new Color(0, 0, 0, 65));
            Raylib.DrawRectangleRec(rect, C(map.Palette.Wall));
            Raylib.DrawRectangleLinesEx(rect, 2, C(map.Palette.Accent, 200));
            if (wall.Label == "человейник")
                for (float y = b.Y + 10; y < b.Bottom - 6; y += 25)
                    for (float x = b.X + 10; x < b.Right - 6; x += 22)
                        Raylib.DrawRectangle((int)x, (int)y, 8, 10, new Color(221, 230, 216, 140));
        }
        foreach (var decor in map.Decorations) DrawDecoration(decor, map.Palette.Accent, time);
        Raylib.DrawRectangleLinesEx(new Rectangle(0, 0, map.Width, map.Height), 4, C(map.Palette.Accent));
    }
    private static void DrawHazard(ArenaDefinition map, ArenaRuntime runtime, ArenaHazard h, int index, float time)
    {
        if (h.Kind == HazardKind.EdgeFog)
        {
            for (int i = 0; i < 4; i++)
            {
                int band = (int)(h.Radius / 4), inset = i * band;
                Color fog = new(194, 204, 209, 48 - i * 9);
                Raylib.DrawRectangle(inset, inset, (int)map.Width - 2 * inset, band, fog);
                Raylib.DrawRectangle(inset, (int)map.Height - inset - band, (int)map.Width - 2 * inset, band, fog);
                Raylib.DrawRectangle(inset, inset, band, (int)map.Height - 2 * inset, fog);
                Raylib.DrawRectangle((int)map.Width - inset - band, inset, band, (int)map.Height - 2 * inset, fog);
            }
            return;
        }
        if ((h.Kind == HazardKind.Money || h.Kind == HazardKind.Heal) && !runtime.IsPickupAvailable(index, time)) return;
        bool active = ArenaRuntime.IsActive(h, time), warning = ArenaRuntime.IsWarning(h, time);
        Color color = h.Kind switch
        {
            HazardKind.Money or HazardKind.Heal => new Color(239, 220, 105, 110),
            HazardKind.Web => new Color(238, 238, 218, 90),
            HazardKind.Soap or HazardKind.Ice => new Color(135, 226, 241, 95),
            HazardKind.Steam or HazardKind.Shadow or HazardKind.Mirror => new Color(220, 230, 239, active ? 120 : 35),
            HazardKind.Spikes or HazardKind.Claws or HazardKind.BarbedWire or HazardKind.HotPlate or HazardKind.Fence or HazardKind.Mania => new Color(241, 89, 66, active ? 100 : 35),
            HazardKind.FallingObject => new Color(32, 27, 37, active ? 170 : warning ? 115 : 35),
            HazardKind.Vortex => new Color(95, 36, 82, 125),
            _ => new Color(245, 227, 125, active ? 85 : 30)
        };
        Raylib.DrawCircleV(h.Center, h.Radius, color);
        Raylib.DrawCircleLinesV(h.Center, h.Radius, new Color(color.R, color.G, color.B, (byte)200));
        if (h.Kind == HazardKind.Money)
        {
            Raylib.DrawRectangle((int)h.Center.X - 16, (int)h.Center.Y - 10, 32, 20, new Color(76, 157, 99));
            Raylib.DrawCircleV(h.Center, 5, Color.Yellow);
        }
        else if (h.Kind == HazardKind.Heal)
        {
            Raylib.DrawRectangle((int)h.Center.X - 5, (int)h.Center.Y - 18, 10, 36, Color.White);
            Raylib.DrawRectangle((int)h.Center.X - 18, (int)h.Center.Y - 5, 36, 10, Color.White);
        }
        else if (h.Kind == HazardKind.Web)
        {
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.PI / 3;
                Raylib.DrawLineEx(h.Center, h.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * h.Radius, 2, Color.RayWhite);
            }
            Raylib.DrawCircleLinesV(h.Center, h.Radius * .5f, Color.RayWhite);
        }
        else if (h.Kind == HazardKind.Vortex)
        {
            Raylib.DrawCircleLinesV(h.Center, h.Radius * .6f, Color.Purple);
            Raylib.DrawCircleLinesV(h.Center, 45, Color.Red);
        }
        else if (h.Kind == HazardKind.Spikes && active)
            for (int i = -2; i <= 2; i++) Raylib.DrawLineEx(h.Center + new Vector2(i * 20, 12), h.Center + new Vector2(i * 20, -12), 5, Color.RayWhite);
        else if (h.Kind == HazardKind.FallingObject && (warning || active))
            Raylib.DrawCircleLinesV(h.Center, h.Radius * (warning ? .7f + .2f * MathF.Sin(time * 8) : .7f), Color.Red);
    }
    private static void DrawDecoration(ArenaDecoration d, Rgb accent, float time)
    {
        Vector2 p = d.Position; float s = d.Size; Color c = C(accent, 210);
        switch (d.Kind)
        {
            case DecorationKind.Statue:
                Raylib.DrawCircleV(p + new Vector2(0, -s * .45f), s * .3f, c);
                Raylib.DrawRectangle((int)(p.X - s * .3f), (int)(p.Y - s * .15f), (int)(s * .6f), (int)(s * .8f), c); break;
            case DecorationKind.Cockroach:
                Raylib.DrawEllipse((int)p.X, (int)p.Y, s * .5f, s * .25f, c);
                for (int i = -1; i <= 1; i++) Raylib.DrawLineEx(p + new Vector2(i * 7, -10), p + new Vector2(i * 12, 10), 2, c); break;
            case DecorationKind.Nest:
                for (int i = 0; i < 4; i++) Raylib.DrawEllipseLines((int)p.X, (int)p.Y, s * (1 - i * .16f), s * (.55f - i * .08f), c); break;
            case DecorationKind.Hat:
                Raylib.DrawRectangle((int)(p.X - s * .35f), (int)(p.Y - s * .6f), (int)(s * .7f), (int)(s * .6f), c);
                Raylib.DrawLineEx(p + new Vector2(-s * .6f, 0), p + new Vector2(s * .6f, 0), 5, c); break;
            case DecorationKind.Steam:
                for (int i = 0; i < 3; i++) Raylib.DrawCircleLinesV(p + new Vector2((i - 1) * s * .5f, MathF.Sin(time * 2 + i) * 5), s * .45f, c); break;
            case DecorationKind.NeonLight or DecorationKind.Disco or DecorationKind.Mirror:
                Raylib.DrawCircleV(p, s * .55f, C(accent, 60)); Raylib.DrawCircleV(p, s * .16f, Color.White);
                Raylib.DrawLineEx(p - new Vector2(s, 0), p + new Vector2(s, 0), 2, c); break;
            case DecorationKind.Snow:
                Raylib.DrawLineEx(p - new Vector2(s, 0), p + new Vector2(s, 0), 3, c);
                Raylib.DrawLineEx(p - new Vector2(0, s), p + new Vector2(0, s), 3, c); break;
            case DecorationKind.Cat:
                Raylib.DrawCircleV(p, s * .4f, c); Raylib.DrawCircleV(p + new Vector2(-s * .3f, -s * .35f), s * .18f, c);
                Raylib.DrawCircleV(p + new Vector2(s * .3f, -s * .35f), s * .18f, c); break;
            case DecorationKind.Clock:
                Raylib.DrawCircleLinesV(p, s * .55f, c); Raylib.DrawLineEx(p, p + new Vector2(0, -s * .4f), 3, c); Raylib.DrawLineEx(p, p + new Vector2(s * .3f, 0), 3, c); break;
            case DecorationKind.Knife or DecorationKind.Spike:
                Raylib.DrawLineEx(p + new Vector2(-s * .4f, s * .4f), p + new Vector2(s * .4f, -s * .4f), 5, c); break;
            case DecorationKind.Food:
                Raylib.DrawCircleV(p, s * .55f, c); Raylib.DrawCircleV(p, s * .25f, new Color(180, 76, 47)); break;
            case DecorationKind.Road:
                for (int i = -2; i <= 2; i++) Raylib.DrawRectangle((int)p.X - 4, (int)p.Y + i * 28, 8, 15, c); break;
            default:
                Raylib.DrawRectangle((int)(p.X - s * .5f), (int)(p.Y - s * .4f), (int)s, (int)(s * .8f), c);
                Raylib.DrawRectangleLines((int)(p.X - s * .5f), (int)(p.Y - s * .4f), (int)s, (int)(s * .8f), Color.White); break;
        }
    }
}
