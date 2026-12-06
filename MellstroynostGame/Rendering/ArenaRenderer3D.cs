using System.Numerics;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Network;
using Raylib_cs;

namespace MellstroynostGame.Rendering;

/// <summary>Projects the authoritative X/Y arena onto the X/Z floor, with actual volume for obstacles and characters.</summary>
public static class ArenaRenderer3D
{
    public const float WallHeight = 150;
    private static Color C(Rgb rgb) => new(rgb.R, rgb.G, rgb.B, (byte)255);
    private static Vector3 P(Vector2 p, float y = 0) => new(p.X, y, p.Y);
    public static void Draw(ArenaDefinition map, ArenaRuntime runtime, MatchSnapshot snapshot, float time, Camera3D camera)
    {
        Raylib.DrawCube(new Vector3(map.Width / 2, -6, map.Height / 2), map.Width, 12, map.Height, C(map.Palette.Ground));
        Color grid = C(map.Palette.Grid);
        for (int x = 0; x <= map.Width; x += 80) Raylib.DrawLine3D(new(x, 1, 0), new(x, 1, map.Height), grid);
        for (int z = 0; z <= map.Height; z += 80) Raylib.DrawLine3D(new(0, 1, z), new(map.Width, 1, z), grid);
        for (int i = 0; i < map.Hazards.Count; i++)
        {
            var hazard = map.Hazards[i];
            if (hazard.Kind == HazardKind.EdgeFog)
            {
                float r = Math.Min(hazard.Radius, Math.Min(map.Width, map.Height) / 2);
                Color mist = new(100, 115, 125);
                Raylib.DrawCube(new(map.Width / 2, 1, r / 2), map.Width, 1, r, mist);
                Raylib.DrawCube(new(map.Width / 2, 1, map.Height - r / 2), map.Width, 1, r, mist);
                Raylib.DrawCube(new(r / 2, 1, map.Height / 2), r, 1, map.Height, mist);
                Raylib.DrawCube(new(map.Width - r / 2, 1, map.Height / 2), r, 1, map.Height, mist);
            }
            else DrawHazard(hazard, runtime, i, time);
        }
        foreach (var wall in map.Walls)
        {
            var b = wall.Bounds; Vector3 center = new(b.X + b.Width / 2, WallHeight / 2, b.Y + b.Height / 2);
            Raylib.DrawCube(center, b.Width, WallHeight, b.Height, C(map.Palette.Wall));
            Raylib.DrawCubeWires(center, b.Width, WallHeight, b.Height, C(map.Palette.Accent));
        }
        Color edge = C(map.Palette.Accent);
        Raylib.DrawCube(new(map.Width / 2, 20, -5), map.Width + 10, 40, 10, edge);
        Raylib.DrawCube(new(map.Width / 2, 20, map.Height + 5), map.Width + 10, 40, 10, edge);
        Raylib.DrawCube(new(-5, 20, map.Height / 2), 10, 40, map.Height, edge);
        Raylib.DrawCube(new(map.Width + 5, 20, map.Height / 2), 10, 40, map.Height, edge);
        foreach (var decor in map.Decorations) DrawDecoration(decor, map.Palette.Accent, time);
        foreach (var pulse in snapshot.Pulses)
            Raylib.DrawCircle3D(P(pulse.Position, 3), pulse.Radius, Vector3.UnitX, 90, pulse.Area ? Color.SkyBlue : Color.Orange);
        foreach (var projectile in snapshot.Projectiles)
            Raylib.DrawSphere(P(projectile.Position, 28), Math.Max(4, projectile.Radius), projectile.CharacterId == "spider" ? Color.White : Color.SkyBlue);
        foreach (var fighter in snapshot.Fighters.Where(f => f.Alive))
        {
            FighterRenderer3D.Draw(fighter, time);
            DrawCustomEmblem(fighter, camera);
        }
    }
    private static void DrawCustomEmblem(FighterState fighter, Camera3D camera)
    {
        if (!FighterRenderer.TryGetSprite(fighter.CharacterId, out var texture) || texture.Width <= 0 || texture.Height <= 0) return;
        Vector3 body = P(fighter.Position, fighter.Radius * (fighter.CharacterId == "spider" ? 1.2f : 1.45f));
        Vector3 towardCamera = camera.Position - body;
        if (towardCamera.LengthSquared() < .01f) return;
        body += Vector3.Normalize(towardCamera) * (fighter.Radius * .9f);
        float width = fighter.Radius * 1.15f;
        float height = width * texture.Height / texture.Width;
        if (height > fighter.Radius * 1.5f) { width *= fighter.Radius * 1.5f / height; height = fighter.Radius * 1.5f; }
        Raylib.DrawBillboardRec(camera, texture, new Rectangle(0, 0, texture.Width, texture.Height), body, new Vector2(width, height), Color.White);
    }
    private static void DrawHazard(ArenaHazard hazard, ArenaRuntime runtime, int index, float time)
    {
        if (hazard.Kind == HazardKind.EdgeFog) return;
        if ((hazard.Kind is HazardKind.Money or HazardKind.Heal) && !runtime.IsPickupAvailable(index, time)) return;
        bool active = ArenaRuntime.IsActive(hazard, time), warning = ArenaRuntime.IsWarning(hazard, time);
        Color color = hazard.Kind switch
        {
            HazardKind.Money or HazardKind.Heal => new Color(220, 193, 75),
            HazardKind.Web => new Color(225, 225, 210),
            HazardKind.Soap or HazardKind.Ice => new Color(85, 178, 197),
            HazardKind.Steam or HazardKind.Shadow or HazardKind.Mirror => active ? new Color(137, 156, 170) : new Color(75, 83, 96),
            HazardKind.Spikes or HazardKind.Claws or HazardKind.BarbedWire or HazardKind.HotPlate or HazardKind.Fence or HazardKind.Mania => active ? new Color(205, 69, 45) : new Color(92, 70, 67),
            HazardKind.FallingObject => warning || active ? Color.Red : Color.Gray,
            HazardKind.Vortex => new Color(119, 65, 138),
            _ => new Color(160, 144, 69)
        };
        Raylib.DrawCircle3D(P(hazard.Center, 2), hazard.Radius, Vector3.UnitX, 90, color);
        if (hazard.Kind is HazardKind.Money or HazardKind.Heal)
            Raylib.DrawCube(P(hazard.Center, 8 + MathF.Sin(time * 3) * 3), 22, 12, 22, color);
        else if (hazard.Kind == HazardKind.Spikes && active)
            for (int i = -2; i <= 2; i++) Raylib.DrawCylinder(P(hazard.Center + new Vector2(i * 18, 0), 0), 0, 5, 30, 6, Color.LightGray);
        else if (hazard.Kind == HazardKind.Web)
            for (int i = 0; i < 6; i++)
            {
                float a = i * MathF.PI / 3; Vector2 end = hazard.Center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * hazard.Radius;
                Raylib.DrawLine3D(P(hazard.Center, 3), P(end, 3), color);
            }
    }
    private static void DrawDecoration(ArenaDecoration decor, Rgb accent, float time)
    {
        Vector3 p = P(decor.Position); float s = decor.Size; Color c = C(accent);
        switch (decor.Kind)
        {
            case DecorationKind.Statue:
                Raylib.DrawCylinder(p, s * .3f, s * .4f, s * 1.2f, 12, c);
                Raylib.DrawSphere(p + Vector3.UnitY * s * 1.5f, s * .28f, c); break;
            case DecorationKind.Hat:
                Raylib.DrawCylinder(p, s * .5f, s * .5f, s * .12f, 16, c);
                Raylib.DrawCylinder(p + Vector3.UnitY * s * .12f, s * .28f, s * .32f, s * .7f, 16, c); break;
            case DecorationKind.Nest:
                for (int i = 1; i <= 3; i++) Raylib.DrawCircle3D(p + Vector3.UnitY * (i * 4), s * (1 - .15f * i), Vector3.UnitX, 90, c); break;
            case DecorationKind.NeonLight or DecorationKind.Disco or DecorationKind.Mirror:
                Raylib.DrawCylinder(p, s * .1f, s * .1f, s * 1.5f, 8, c);
                Raylib.DrawSphere(p + Vector3.UnitY * (s * 1.5f), s * (.2f + .04f * MathF.Sin(time * 3)), Color.White); break;
            case DecorationKind.Steam:
                for (int i = 0; i < 3; i++) Raylib.DrawSphereWires(p + new Vector3((i - 1) * s * .3f, s * (i + 1) * .35f, 0), s * .25f, 5, 6, c); break;
            case DecorationKind.Cat or DecorationKind.Cockroach:
                Raylib.DrawSphere(p + Vector3.UnitY * (s * .3f), s * .4f, c);
                Raylib.DrawSphere(p + new Vector3(0, s * .65f, s * .25f), s * .25f, c); break;
            case DecorationKind.Food:
                Raylib.DrawCylinder(p, s * .5f, s * .5f, s * .3f, 12, c); break;
            default:
                Raylib.DrawCube(p + Vector3.UnitY * (s * .35f), s * .8f, s * .7f, s * .8f, c);
                Raylib.DrawCubeWires(p + Vector3.UnitY * (s * .35f), s * .8f, s * .7f, s * .8f, Color.LightGray); break;
        }
    }
}
