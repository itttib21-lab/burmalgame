using System.Numerics;

namespace MellstroynostGame.Game.Maps;

public enum ArenaSeason { Years2022To2024, Year2025, Year2026, NonCanon }
public enum HazardKind
{
    Money, BarbedWire, HotPlate, EdgeFog, Web, Soap, Neon, Steam, Claws,
    Asphalt, Fence, Heal, Vortex, Shadow, Spikes, HighGround, Ice, Mirror,
    FallingObject, Gust, Shift, Mania, Dance
}
public enum DecorationKind { Office, Barracks, Cockroach, Apartment, Hut, Statue, NeonLight, Steam, Cat, Road, Food, Kiosk, Spike, Kremlin, Snow, Mirror, Nest, Hat, Clock, Knife, Disco }

public readonly record struct Rgb(byte R, byte G, byte B);
public readonly record struct ArenaPalette(Rgb Ground, Rgb Grid, Rgb Wall, Rgb Accent);
public readonly record struct MapRect(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;
    public Vector2 Center => new(X + Width / 2, Y + Height / 2);
}
public sealed record ArenaWall(MapRect Bounds, string Label);
public sealed record ArenaDecoration(DecorationKind Kind, Vector2 Position, float Size);
public sealed record ArenaHazard(HazardKind Kind, Vector2 Center, float Radius, float Phase = 0);

/// <summary>Immutable authored map data. Runtime pickup timers belong to an ArenaRuntime, not this record.</summary>
public sealed record ArenaDefinition(string Id, string Name, ArenaSeason Season, bool Canon,
    float Width, float Height, ArenaPalette Palette, IReadOnlyList<ArenaWall> Walls,
    IReadOnlyList<ArenaDecoration> Decorations, IReadOnlyList<ArenaHazard> Hazards,
    IReadOnlyList<Vector2> Spawns, string Feature)
{
    public string Tag => Canon ? "(!)" : "(?)";
    public string SeasonLabel => Season switch
    {
        ArenaSeason.Years2022To2024 => "Сезоны 2022–2024",
        ArenaSeason.Year2025 => "Сезоны 2025",
        ArenaSeason.Year2026 => "Сезоны 2026",
        _ => "Не канон (?)"
    };
}

/// <summary>Coordinates in builder calls are normalized to map size, making authored layouts easy to resize.</summary>
public sealed class ArenaBuilder(string id, string name, ArenaSeason season, ArenaPalette palette, string feature,
    float width = 1800, float height = 1100)
{
    private readonly List<ArenaWall> _walls = new();
    private readonly List<ArenaDecoration> _decorations = new();
    private readonly List<ArenaHazard> _hazards = new();
    private readonly List<Vector2> _spawns = new();
    public ArenaBuilder Wall(float x, float y, float w, float h, string label = "укрытие")
    {
        _walls.Add(new(new(x * width, y * height, w * width, h * height), label)); return this;
    }
    public ArenaBuilder Decor(DecorationKind kind, float x, float y, float size = 28)
    {
        _decorations.Add(new(kind, new(x * width, y * height), size)); return this;
    }
    public ArenaBuilder Hazard(HazardKind kind, float x, float y, float radius, float phase = 0)
    {
        _hazards.Add(new(kind, new(x * width, y * height), radius, phase)); return this;
    }
    public ArenaBuilder Spawn(float x, float y) { _spawns.Add(new(x * width, y * height)); return this; }
    public ArenaDefinition Build() => new(id, name, season, season != ArenaSeason.NonCanon, width, height, palette,
        Array.AsReadOnly(_walls.ToArray()), Array.AsReadOnly(_decorations.ToArray()),
        Array.AsReadOnly(_hazards.ToArray()), Array.AsReadOnly(_spawns.ToArray()), feature);
}
