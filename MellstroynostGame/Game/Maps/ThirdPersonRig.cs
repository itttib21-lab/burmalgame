using System.Numerics;

namespace MellstroynostGame.Game.Maps;

/// <summary>Ground-plane controls and collision-aware third-person camera. Independent of Raylib and networking.</summary>
public sealed class ThirdPersonRig
{
    private const float Distance = 160f, Height = 105f, Sensitivity = .003f;
    public float Yaw { get; private set; }
    public float Pitch { get; private set; } = -.36f;
    public Vector3 Position { get; private set; }
    public Vector3 Direction { get; private set; }
    public Vector2 Forward => new(MathF.Sin(Yaw), MathF.Cos(Yaw));
    // Camera screen-right is cross(look, up) in raylib's right-handed X/Z world.
    public Vector2 Right => new(-Forward.Y, Forward.X);

    public void Reset(Vector2 player, ArenaDefinition map)
    {
        Vector2 towardsCenter = new(map.Width / 2 - player.X, map.Height / 2 - player.Y);
        Yaw = towardsCenter.LengthSquared() > 1 ? MathF.Atan2(towardsCenter.X, towardsCenter.Y) : 0;
        Pitch = -.36f;
        UpdatePosition(player, map);
    }
    public void Look(Vector2 mouseDelta)
    {
        if (!float.IsFinite(mouseDelta.X) || !float.IsFinite(mouseDelta.Y)) return;
        Yaw = MathF.IEEERemainder(Yaw - Math.Clamp(mouseDelta.X, -500, 500) * Sensitivity, MathF.Tau);
        Pitch = Math.Clamp(Pitch - Math.Clamp(mouseDelta.Y, -500, 500) * Sensitivity, -1.05f, -.12f);
    }
    public Vector2 Movement(float strafe, float forward) => Math2D.ClampLength(Right * strafe + Forward * forward, 1);
    public void UpdatePosition(Vector2 player, ArenaDefinition map)
    {
        Vector2 desired = player - Forward * Distance + Right * 45;
        desired = new(Math.Clamp(desired.X, 3, map.Width - 3), Math.Clamp(desired.Y, 3, map.Height - 3));
        float fraction = 1;
        foreach (var wall in map.Walls)
        {
            float? hit = MapGeometry.SegmentWallTime(player, desired, 4, wall.Bounds);
            if (hit.HasValue) fraction = Math.Min(fraction, Math.Max(0, hit.Value - .04f));
        }
        Vector2 camera = Vector2.Lerp(player, desired, fraction);
        Position = new(camera.X, Height, camera.Y);
        // Keep the floor reticle at least a little ahead of the player even near a wall.
        float behind = Math.Max(0, Vector2.Dot(player - camera, Forward));
        // Collision may temporarily limit the view, but must not overwrite the player's requested angle.
        float effectivePitch = Math.Max(Pitch, -MathF.Atan2(Height, behind + 45));
        Vector2 f = Forward;
        Direction = Vector3.Normalize(new Vector3(f.X * MathF.Cos(effectivePitch), MathF.Sin(effectivePitch), f.Y * MathF.Cos(effectivePitch)));
    }
    /// <summary>Intersect the centre reticle with the floor; attacks are still resolved on the ground plane.</summary>
    public Vector2 Aim(ArenaDefinition map)
    {
        float t = Direction.Y < -.001f ? Math.Clamp(-Position.Y / Direction.Y, 0, 4000) : 4000;
        Vector3 hit = Position + Direction * t;
        return new Vector2(Math.Clamp(hit.X, 0, map.Width), Math.Clamp(hit.Z, 0, map.Height));
    }
}
