using System.Numerics;
using Raylib_cs;

namespace MellstroynostGame.Language;

/// <summary>Owned Raylib font: create after InitWindow, dispose before CloseWindow.</summary>
public sealed class CyrillicFont : IDisposable
{
    private Font _font;
    private bool _disposed;

    private CyrillicFont(Font font) => _font = font;

    public static CyrillicFont Load(int size = 32)
    {
        if (!Raylib.IsWindowReady()) throw new InvalidOperationException("Create a Raylib window before loading fonts.");
        if (size <= 0) throw new ArgumentOutOfRangeException(nameof(size));
        string assets = Path.Combine(AppContext.BaseDirectory, "Assets", "Fonts");
        int[] codepoints = Enumerable.Range(0x20, 0xE0)
            .Concat(Enumerable.Range(0x400, 0x100))
            .Concat(Enumerable.Range(0x2000, 0x70)).ToArray();

        CyrillicFont? TryLoad(byte[] data)
        {
            Font font = Raylib.LoadFontFromMemory(".ttf", data, size, codepoints, codepoints.Length);
            // Failed loads can return raylib's default font, which does not contain Cyrillic.
            if (Raylib.IsFontValid(font) && Raylib.IsTextureValid(font.Texture) &&
                font.Texture.Id != Raylib.GetFontDefault().Texture.Id)
            {
                Raylib.SetTextureFilter(font.Texture, TextureFilter.Bilinear);
                return new CyrillicFont(font);
            }
            if (Raylib.IsFontValid(font) && font.Texture.Id != Raylib.GetFontDefault().Texture.Id)
                Raylib.UnloadFont(font);
            return null;
        }
        CyrillicFont? TryFile(string path)
        {
            try { return File.Exists(path) ? TryLoad(File.ReadAllBytes(path)) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }
        // A user's external font is optional; the bundled font makes a single exe usable on its own.
        var custom = TryFile(Path.Combine(assets, "Custom.ttf"));
        if (custom != null) return custom;
        var external = TryFile(Path.Combine(assets, "DejaVuSans.ttf"));
        if (external != null) return external;
        using (var stream = typeof(CyrillicFont).Assembly.GetManifestResourceStream("MellstroynostGame.Assets.Fonts.DejaVuSans.ttf"))
        {
            if (stream != null)
            {
                using var memory = new MemoryStream(); stream.CopyTo(memory);
                var bundled = TryLoad(memory.ToArray());
                if (bundled != null) return bundled;
            }
        }
        if (OperatingSystem.IsWindows())
        {
            var system = TryFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"));
            if (system != null) return system;
        }
        throw new FileNotFoundException("Could not load the bundled Cyrillic font. Rebuild with DejaVuSans.ttf in Assets/Fonts, or provide Assets/Fonts/Custom.ttf.");
    }

    public void Draw(string text, Vector2 position, float size, Color color, float spacing = 1f)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(text);
        Raylib.DrawTextEx(_font, text, position, size, spacing, color);
    }

    public Vector2 Measure(string text, float size, float spacing = 1f)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(text);
        return Raylib.MeasureTextEx(_font, text, size, spacing);
    }

    public void Dispose()
    {
        if (_disposed) return;
        Raylib.UnloadFont(_font);
        _disposed = true;
    }
}
