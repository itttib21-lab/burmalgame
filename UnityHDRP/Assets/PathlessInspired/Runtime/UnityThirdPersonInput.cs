using System.Numerics;
using MellstroynostGame.Game.Maps;

namespace Canyon
{
    /// <summary>Converts Unity's +Z-forward camera conventions to the shared Raylib rig.</summary>
    public static class UnityThirdPersonInput
    {
        public static void Look(ThirdPersonRig rig, float mouseX, float mouseY)
        {
            // Unity mouse Y increases upwards; the shared rig expects a down-positive delta.
            // The shared raylib rig has the opposite handedness on the horizontal axis.
            rig.Look(new Vector2(-mouseX * 45f, -mouseY * 45f));
        }
        public static Vector2 Movement(ThirdPersonRig rig, float horizontal, float vertical)
        {
            // With Unity's +Z camera forward, screen-right is (forward.Z, -forward.X).
            return rig.Movement(-horizontal, vertical);
        }
    }
}
