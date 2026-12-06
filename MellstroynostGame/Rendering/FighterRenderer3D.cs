using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Network;
using Raylib_cs;

namespace MellstroynostGame.Rendering;

/// <summary>Procedural 3D characters facing the same direction as their authoritative ground-plane state.</summary>
public static class FighterRenderer3D
{
    public static float Height(FighterState f) => f.Radius * (f.CharacterId == "spider" ? 2.0f : 3.2f);
    public static void Draw(FighterState f, float time)
    {
        Vector3 p = new(f.Position.X, 0, f.Position.Y);
        Vector2 facing = f.Facing.LengthSquared() > .001f ? Vector2.Normalize(f.Facing) : Vector2.UnitY;
        Vector3 forward = new(facing.X, 0, facing.Y), right = new(facing.Y, 0, -facing.X);
        float r = f.Radius;
        Color clothing = f.CharacterId switch
        {
            "arthur" => new Color(211, 65, 85), "herman" => new Color(137, 77, 183),
            "fog" => new Color(47, 47, 64), "mytya" => new Color(77, 163, 188),
            "spider" => new Color(91, 50, 78), _ => Color.Gray
        };
        Raylib.DrawCircle3D(p + Vector3.UnitY * 2, r, Vector3.UnitX, 90, f.Team % 2 == 0 ? Color.SkyBlue : Color.Orange);
        if (f.CharacterId == "spider")
        {
            Raylib.DrawSphere(p + Vector3.UnitY * (r * .8f), r * .8f, clothing);
            Raylib.DrawSphere(p + forward * (r * .55f) + Vector3.UnitY * r, r * .52f, clothing);
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < 4; i++)
            {
                float twitch = MathF.Sin(time * 8 + i * 2) * r * .1f;
                Vector3 start = p + right * (side * r * .55f) + forward * ((i - 1.5f) * r * .32f) + Vector3.UnitY * r;
                Vector3 knee = start + right * (side * r * .75f) + Vector3.UnitY * (r * .5f + twitch);
                Vector3 end = knee + right * (side * r * .4f) - Vector3.UnitY * (r * 1.3f + twitch);
                Raylib.DrawCylinderEx(start, knee, r * .1f, r * .08f, 6, clothing);
                Raylib.DrawCylinderEx(knee, end, r * .08f, r * .05f, 6, clothing);
            }
            Raylib.DrawSphere(p + forward * (r * 1.0f) + right * (r * .25f) + Vector3.UnitY * (r * 1.13f), r * .12f, Color.Red);
            Raylib.DrawSphere(p + forward * (r * 1.0f) - right * (r * .25f) + Vector3.UnitY * (r * 1.13f), r * .12f, Color.Red);
        }
        else
        {
            float sway = MathF.Sin(time * 7 + f.Id) * r * .08f;
            Raylib.DrawCylinderEx(p + right * (r * .35f) + Vector3.UnitY * (r * .18f), p + right * (r * .35f) + Vector3.UnitY * (r * 1.05f), r * .22f, r * .22f, 8, Color.DarkGray);
            Raylib.DrawCylinderEx(p - right * (r * .35f) + Vector3.UnitY * (r * .18f), p - right * (r * .35f) + Vector3.UnitY * (r * 1.05f), r * .22f, r * .22f, 8, Color.DarkGray);
            Raylib.DrawCylinder(p + Vector3.UnitY * (r * .75f), r * .62f, r * .65f, r * 1.1f, 12, clothing);
            Raylib.DrawCylinderEx(p + right * (r * .58f) + Vector3.UnitY * (r * 1.6f), p + right * (r * .95f) + Vector3.UnitY * (r * .85f + sway), r * .2f, r * .16f, 8, clothing);
            Raylib.DrawCylinderEx(p - right * (r * .58f) + Vector3.UnitY * (r * 1.6f), p - right * (r * .95f) + Vector3.UnitY * (r * .85f - sway), r * .2f, r * .16f, 8, clothing);
            Color face = f.CharacterId == "fog" ? new Color(31, 29, 45) : new Color(240, 190, 145);
            Vector3 head = p + Vector3.UnitY * (r * 2.32f);
            Raylib.DrawSphere(head, r * .58f, face);
            Color eyes = f.CharacterId == "fog" ? Color.SkyBlue : Color.Black;
            Raylib.DrawSphere(head + forward * (r * .52f) + right * (r * .22f) + Vector3.UnitY * (r * .08f), r * .075f, eyes);
            Raylib.DrawSphere(head + forward * (r * .52f) - right * (r * .22f) + Vector3.UnitY * (r * .08f), r * .075f, eyes);
            if (f.CharacterId is "arthur" or "herman")
            {
                Raylib.DrawCylinder(head + Vector3.UnitY * (r * .4f), r * .48f, r * .55f, r * .28f, 12, clothing);
                Vector3 top = head + Vector3.UnitY * (r * .78f);
                Raylib.DrawCylinder(top, r * .05f, r * .05f, r * .25f, 6, Color.Gray);
                Vector3 rotor = right * (MathF.Cos(time * 8) * r * .65f) + forward * (MathF.Sin(time * 8) * r * .65f);
                Raylib.DrawCylinderEx(top + Vector3.UnitY * (r * .28f) - rotor, top + Vector3.UnitY * (r * .28f) + rotor, r * .06f, r * .06f, 6, Color.Yellow);
            }
            if (f.CharacterId == "mytya")
                Raylib.DrawCylinder(p + Vector3.UnitY * (r * .55f), r * .9f, r * .7f, r * .45f, 12, new Color(104, 188, 208));
        }
        if (f.Effects is { Length: > 0 })
            Raylib.DrawCircle3D(p + Vector3.UnitY * 4, r + 7, Vector3.UnitX, 90,
                f.Effects.Contains(EffectKind.Stun) || f.Effects.Contains(EffectKind.Root) ? Color.Yellow : Color.SkyBlue);
    }
}
