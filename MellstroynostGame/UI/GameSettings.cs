using Raylib_cs;

namespace MellstroynostGame.UI;

public sealed class GameSettings
{
    public static readonly (int Width, int Height)[] Resolutions = [(960, 608), (1200, 760), (1440, 912), (1600, 900)];
    public int ResolutionIndex { get; private set; } = 1;
    public float Volume { get; private set; } = .7f;
    public bool Fullscreen { get; private set; }
    public (int Width, int Height) Resolution => Resolutions[ResolutionIndex];
    public void ChangeResolution(int delta)
    {
        ResolutionIndex = (ResolutionIndex + delta + Resolutions.Length) % Resolutions.Length;
        if (!Fullscreen) Raylib.SetWindowSize(Resolution.Width, Resolution.Height);
    }
    public void ToggleFullscreen()
    {
        Raylib.ToggleFullscreen(); Fullscreen = !Fullscreen;
        if (!Fullscreen) Raylib.SetWindowSize(Resolution.Width, Resolution.Height);
    }
    public void SetVolume(float value)
    {
        Volume = Math.Clamp(value, 0, 1);
        if (Raylib.IsAudioDeviceReady()) Raylib.SetMasterVolume(Volume);
    }
}
