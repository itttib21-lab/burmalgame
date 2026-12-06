using System.Text;
using Raylib_cs;
using MellstroynostGame.Assets;

namespace MellstroynostGame.UI;

/// <summary>Small procedural cues; the volume slider controls Raylib's real master volume.</summary>
public sealed class GameAudio : IDisposable
{
    private Sound _hit, _ultimate;
    private bool _hitReady, _ultimateReady, _ownHit, _ownUltimate;
    private readonly AssetManager _assets = new();
    public GameAudio(float volume)
    {
        Raylib.InitAudioDevice();
        if (!Raylib.IsAudioDeviceReady()) return;
        Raylib.SetMasterVolume(volume);
        if (!TryCue("hit", out _hit)) { _hit = CreateCue(440, .07f); _ownHit = true; }
        if (!TryCue("ultimate", out _ultimate)) { _ultimate = CreateCue(180, .22f); _ownUltimate = true; }
        _hitReady = Raylib.IsSoundValid(_hit); _ultimateReady = Raylib.IsSoundValid(_ultimate);
    }
    private bool TryCue(string name, out Sound sound) =>
        _assets.TrySound(name + ".wav", out sound, includeEmbedded: false) ||
        _assets.TrySound(name + ".mp3", out sound, includeEmbedded: false) ||
        _assets.TrySound(name + ".wav", out sound) || _assets.TrySound(name + ".mp3", out sound);
    private static Sound CreateCue(float frequency, float seconds)
    {
        const int rate = 22050; int samples = (int)(rate * seconds);
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.ASCII, true))
        {
            writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples * 2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)1);
            writer.Write(rate); writer.Write(rate * 2); writer.Write((short)2); writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(samples * 2);
            for (int i = 0; i < samples; i++)
            {
                float envelope = 1 - i / (float)samples;
                writer.Write((short)(MathF.Sin(i * MathF.Tau * frequency / rate) * envelope * 10000));
            }
        }
        Wave wave = Raylib.LoadWaveFromMemory(".wav", stream.ToArray());
        if (!Raylib.IsWaveValid(wave)) return default;
        try { return Raylib.LoadSoundFromWave(wave); }
        finally { Raylib.UnloadWave(wave); }
    }
    public void Hit() { if (_hitReady) Raylib.PlaySound(_hit); }
    public void Ultimate() { if (_ultimateReady) Raylib.PlaySound(_ultimate); }
    public void Dispose()
    {
        if (_hitReady && _ownHit) Raylib.UnloadSound(_hit);
        if (_ultimateReady && _ownUltimate) Raylib.UnloadSound(_ultimate);
        _assets.Dispose();
        if (Raylib.IsAudioDeviceReady()) Raylib.CloseAudioDevice();
    }
}
