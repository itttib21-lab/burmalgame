using Raylib_cs;

namespace MellstroynostGame.Assets;

/// <summary>Optional external or embedded PNG and WAV/MP3 assets. Owns cached Raylib resources.</summary>
public sealed class AssetManager : IDisposable
{
    private readonly string _root = Path.Combine(AppContext.BaseDirectory, "Assets");
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, Sound> _sounds = new(StringComparer.OrdinalIgnoreCase);
    private bool _disposed;

    private byte[]? ReadAsset(string folder, string name, bool includeEmbedded, params string[] extensions)
    {
        if (string.IsNullOrWhiteSpace(name) || Path.GetFileName(name) != name || !extensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase)) return null;
        try
        {
            string path = Path.Combine(_root, folder, name);
            if (File.Exists(path)) return File.ReadAllBytes(path);
            if (!includeEmbedded) return null;
            using var resource = typeof(AssetManager).Assembly.GetManifestResourceStream($"MellstroynostGame.Assets.{folder}.{name}");
            if (resource == null) return null;
            using var memory = new MemoryStream(); resource.CopyTo(memory); return memory.ToArray();
        }
        catch (IOException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
    }
    public bool TryTexture(string name, out Texture2D texture)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_textures.TryGetValue(name, out texture)) return true;
        if (!Raylib.IsWindowReady()) return false;
        byte[]? bytes = ReadAsset("Textures", name, true, ".png");
        if (bytes == null) return false;
        Image image = Raylib.LoadImageFromMemory(".png", bytes);
        if (!Raylib.IsImageValid(image)) return false;
        try { texture = Raylib.LoadTextureFromImage(image); }
        finally { Raylib.UnloadImage(image); }
        if (!Raylib.IsTextureValid(texture)) return false;
        Raylib.SetTextureFilter(texture, TextureFilter.Bilinear);
        _textures.Add(name, texture); return true;
    }
    public bool TrySound(string name, out Sound sound, bool includeEmbedded = true)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_sounds.TryGetValue(name, out sound)) return true;
        if (!Raylib.IsAudioDeviceReady()) return false;
        byte[]? bytes = ReadAsset("Audio", name, includeEmbedded, ".wav", ".mp3");
        if (bytes == null) return false;
        Wave wave = Raylib.LoadWaveFromMemory(Path.GetExtension(name), bytes);
        if (!Raylib.IsWaveValid(wave)) return false;
        try { sound = Raylib.LoadSoundFromWave(wave); }
        finally { Raylib.UnloadWave(wave); }
        if (!Raylib.IsSoundValid(sound)) return false;
        _sounds.Add(name, sound); return true;
    }
    public void Dispose()
    {
        if (_disposed) return;
        foreach (var sound in _sounds.Values) Raylib.UnloadSound(sound);
        foreach (var texture in _textures.Values) Raylib.UnloadTexture(texture);
        _sounds.Clear(); _textures.Clear(); _disposed = true;
    }
}
