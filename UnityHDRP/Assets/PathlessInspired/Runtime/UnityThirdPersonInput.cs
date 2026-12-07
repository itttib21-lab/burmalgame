using System.Numerics;
using MellstroynostGame.Game.Maps;

namespace Canyon
{
    /// <summary>Converts Unity's +Z-forward camera conventions to the shared Raylib rig.</summary>
    public static class UnityThirdPersonInput
    {
        public static void Look(ThirdPersonRig rig, float mouseX, float mouseY)
            => Look(rig, mouseX, mouseY, 1f, false, false);

        public static void Look(ThirdPersonRig rig, float mouseX, float mouseY, float sensitivity, bool invertX, bool invertY)
        {
            // Default directions retain Unity's +Z handedness; inversion is opt-in.
            float scale = MatchSettings.ClampSensitivity(sensitivity) * 45f;
            rig.Look(new Vector2(-mouseX * scale * (invertX ? -1 : 1), -mouseY * scale * (invertY ? -1 : 1)));
        }
        public static Vector2 Movement(ThirdPersonRig rig, float horizontal, float vertical)
        {
            // With Unity's +Z camera forward, screen-right is (forward.Z, -forward.X).
            return rig.Movement(-horizontal, vertical);
        }
    }
}
