using System.Numerics;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Language;
using MellstroynostGame.Network;
using Raylib_cs;

namespace MellstroynostGame.Rendering;

public static class Battle3D
{
    public const int ScreenWidth = 1200, ScreenHeight = 760;
    public static Camera3D Camera(ThirdPersonRig rig, Vector2 shake)
    {
        Vector3 offset = new(shake.X * .3f, shake.Y * .3f, 0);
        return new Camera3D(rig.Position + offset, rig.Position + offset + rig.Direction * 500, Vector3.UnitY, 60, CameraProjection.Perspective);
    }
    public static bool Project(Vector3 position, Camera3D camera, out Vector2 screen)
    {
        screen = default;
        if (Vector3.Dot(position - camera.Position, camera.Target - camera.Position) <= 0) return false;
        screen = Raylib.GetWorldToScreenEx(position, camera, ScreenWidth, ScreenHeight);
        return float.IsFinite(screen.X) && float.IsFinite(screen.Y) && screen.X >= 0 && screen.X < ScreenWidth && screen.Y >= 0 && screen.Y < 700;
    }
    public static void DrawLabels(CyrillicFont font, MatchSnapshot snapshot, Camera3D camera, ArenaDefinition map, int localId)
    {
        foreach (var f in snapshot.Fighters.Where(f => f.Alive && f.Id != localId))
        {
            Vector3 point = new(f.Position.X, FighterRenderer3D.Height(f) + 10, f.Position.Y);
            var cameraGround = new Vector2(camera.Position.X, camera.Position.Z);
            if (map.Walls.Any(w => MapGeometry.SegmentWallTime(cameraGround, f.Position, 0, w.Bounds).HasValue)) continue;
            if (!Project(point, camera, out var p)) continue;
            float width = font.Measure(f.DisplayName, 14).X;
            font.Draw(f.DisplayName, new Vector2(p.X - width / 2, p.Y - 20), 14, Color.White);
            float health = f.MaxHealth > 0 ? Math.Clamp(f.Health / f.MaxHealth, 0, 1) : 0;
            Raylib.DrawRectangle((int)p.X - 22, (int)p.Y, 44, 5, Color.DarkGray);
            Raylib.DrawRectangle((int)p.X - 22, (int)p.Y, (int)(44 * health), 5, Color.Lime);
        }
    }
    public static void DrawReticle()
    {
        int x = ScreenWidth / 2, y = ScreenHeight / 2;
        Raylib.DrawLine(x - 10, y, x - 3, y, Color.White);
        Raylib.DrawLine(x + 3, y, x + 10, y, Color.White);
        Raylib.DrawLine(x, y - 10, x, y - 3, Color.White);
        Raylib.DrawLine(x, y + 3, x, y + 10, Color.White);
    }
}
