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
        DrawLandscape(map, time);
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
        foreach (var wall in map.Walls) DrawWall(wall, map);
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
    // The landscape is decorative: all collidable geometry still comes from map.Walls.
    // Integer hashing makes the same map look identical for every player, without per-frame allocations.
    private static float Noise(int n) { unchecked { uint x = (uint)n * 747796405u + 2891336453u; x = ((x >> (int)((x >> 28) + 4)) ^ x) * 277803737u; return ((x >> 22) ^ x) / (float)uint.MaxValue; } }
    private static Color Shade(Color c, float factor) => new((byte)Math.Clamp(c.R * factor, 0, 255), (byte)Math.Clamp(c.G * factor, 0, 255), (byte)Math.Clamp(c.B * factor, 0, 255), (byte)255);
    private static void DrawLandscape(ArenaDefinition map, float time)
    {
        bool canyon = map.Id is "bird" or "pytalovo";
        bool forest = map.Id is "milk" or "city-village" or "bird";
        bool snow = map.Id == "moggadan";
        Color ground = canyon ? new Color(143, 128, 97) : C(map.Palette.Ground);
        Color rock = canyon ? new Color(105, 119, 126) : snow ? new Color(140, 162, 174) : Shade(C(map.Palette.Wall), .84f);
        Raylib.DrawCube(new Vector3(map.Width / 2, -9, map.Height / 2), map.Width, 18, map.Height, ground);
        // Broad, irregular earth patches instead of the old conspicuous grid.
        for (int i = 0; i < 100; i++)
        {
            float x = Noise(i * 7 + 13) * map.Width, z = Noise(i * 7 + 14) * map.Height;
            float radius = 13 + Noise(i * 7 + 15) * 55;
            Raylib.DrawCircle3D(new(x, .3f, z), radius, Vector3.UnitX, 90, Shade(ground, .88f + Noise(i + 900) * .24f));
        }
        // Large faceted cliffs stand outside the playable rectangle so they never block combat.
        for (int side = 0; side < 4; side++)
        {
            float length = side < 2 ? map.Width : map.Height;
            int count = (int)(length / 180) + 2;
            for (int i = 0; i < count; i++)
            {
                int seed = side * 173 + i * 11 + map.Id.Length * 13;
                float along = (i + .25f + Noise(seed) * .5f) * length / count;
                float offset = 115 + Noise(seed + 1) * 65;
                Vector3 pos = side switch { 0 => new(along, 0, -offset), 1 => new(along, 0, map.Height + offset), 2 => new(-offset, 0, along), _ => new(map.Width + offset, 0, along) };
                float height = (canyon ? 360 : 250) + Noise(seed + 2) * (canyon ? 300 : 200);
                DrawRock(pos, 110 + Noise(seed + 3) * 55, height, rock, seed);
                if (forest && i % 2 == 0) DrawTree(pos + (side switch { 0 => new Vector3(0, 0, 85), 1 => new Vector3(0, 0, -85), 2 => new Vector3(85, 0, 0), _ => new Vector3(-85, 0, 0) }), 65 + Noise(seed + 4) * 45, seed);
            }
        }
        if (canyon)
        {
            // A distant lava cascade, outside the playable arena, is scenery rather than a damage zone.
            Vector3 fall = new(map.Width * .55f, 0, -22);
            Raylib.DrawCube(fall + new Vector3(0, 170, 0), 45, 340, 12, new Color(231, 76, 26));
            Raylib.DrawCube(fall + new Vector3(0, 170, 8), 25 + MathF.Sin(time * 2) * 3, 340, 7, new Color(255, 190, 48));
            Raylib.DrawCube(fall + new Vector3(0, 10, 12), 140, 20, 70, new Color(240, 105, 26));
        }
    }
    private static void DrawRock(Vector3 center, float radius, float height, Color color, int seed)
    {
        const int sides = 7;
        Vector3 Point(int i, float level)
        {
            int k = (i + sides) % sides;
            float a = k * MathF.Tau / sides;
            float jitter = .78f + Noise(seed + k * 17 + (int)(level * 31)) * .4f;
            float r = radius * (level == 0 ? 1 : level < 1 ? .9f : .48f) * jitter;
            return center + new Vector3(MathF.Cos(a) * r, height * level * (.88f + Noise(seed + k + 50) * .18f), MathF.Sin(a) * r);
        }
        for (int i = 0; i < sides; i++)
        {
            Vector3 a = Point(i, 0), b = Point(i + 1, 0), c = Point(i, .55f), d = Point(i + 1, .55f), e = Point(i, 1), f = Point(i + 1, 1);
            Color side = Shade(color, .68f + Noise(seed + i * 3) * .35f);
            Face(a, c, b, side); Face(b, c, d, side);
            Face(c, e, d, Shade(side, 1.08f)); Face(d, e, f, Shade(side, 1.08f));
            Face(e, center + new Vector3(0, height * 1.05f, 0), f, Shade(color, 1.18f));
        }
    }
    private static void Face(Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        // Both sides are visible, including when the camera moves close to a cliff.
        Raylib.DrawTriangle3D(a, b, c, color); Raylib.DrawTriangle3D(c, b, a, color);
    }
    private static void DrawTree(Vector3 p, float size, int seed)
    {
        Color trunk = new(104, 76, 56); Color leaves = Noise(seed) > .7f ? new Color(160, 106, 62) : new Color(92, 121, 74);
        Raylib.DrawCylinder(p, size * .055f, size * .095f, size * 1.25f, 7, trunk);
        Raylib.DrawSphereEx(p + new Vector3(0, size * 1.35f, 0), size * .4f, 5, 7, leaves);
        Raylib.DrawSphereEx(p + new Vector3(size * .22f, size * 1.2f, 0), size * .3f, 5, 7, Shade(leaves, 1.12f));
    }
    private static void DrawWall(ArenaWall wall, ArenaDefinition map)
    {
        var b = wall.Bounds; Color stone = C(map.Palette.Wall);
        Vector3 center = new(b.X + b.Width / 2, WallHeight / 2, b.Y + b.Height / 2);
        Raylib.DrawCube(center, b.Width, WallHeight, b.Height, stone);
        // Capped masonry and subtle courses stay within the collision footprint.
        Raylib.DrawCube(new(center.X, WallHeight - 5, center.Z), b.Width, 10, b.Height, Shade(stone, 1.2f));
        for (int y = 35; y < WallHeight - 10; y += 40)
        {
            Raylib.DrawLine3D(new(b.X, y, b.Y - .2f), new(b.Right, y, b.Y - .2f), Shade(stone, .72f));
            Raylib.DrawLine3D(new(b.X, y, b.Bottom + .2f), new(b.Right, y, b.Bottom + .2f), Shade(stone, .72f));
            Raylib.DrawLine3D(new(b.X - .2f, y, b.Y), new(b.X - .2f, y, b.Bottom), Shade(stone, .72f));
            Raylib.DrawLine3D(new(b.Right + .2f, y, b.Y), new(b.Right + .2f, y, b.Bottom), Shade(stone, .72f));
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
            case DecorationKind.Hut or DecorationKind.Office or DecorationKind.Apartment or DecorationKind.Barracks or DecorationKind.Kiosk or DecorationKind.Kremlin:
                Color building = decor.Kind == DecorationKind.Hut ? new Color(133, 99, 69) : Shade(c, .75f);
                float h = s * (decor.Kind == DecorationKind.Apartment ? 2.1f : 1.1f);
                Raylib.DrawCube(p + Vector3.UnitY * h / 2, s * 1.2f, h, s, building);
                Raylib.DrawCylinder(p + Vector3.UnitY * h, 0, s * .85f, s * .45f, 4, Shade(building, .7f));
                Raylib.DrawCube(p + new Vector3(0, h * .38f, s * .51f), s * .25f, h * .65f, 2, new Color(65, 54, 48));
                Raylib.DrawCube(p + new Vector3(-s * .38f, h * .62f, s * .51f), s * .20f, s * .2f, 2, new Color(230, 201, 136));
                Raylib.DrawCube(p + new Vector3(s * .38f, h * .62f, s * .51f), s * .20f, s * .2f, 2, new Color(230, 201, 136)); break;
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
