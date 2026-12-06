using System.Numerics;

namespace MellstroynostGame.Game.Characters;

public sealed class CharacterRegistry
{
    private readonly Dictionary<string, CharacterDefinition> _entries = new(StringComparer.OrdinalIgnoreCase);
    public IEnumerable<CharacterDefinition> All => _entries.Values;
    public void Register(CharacterDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        if (string.IsNullOrWhiteSpace(definition.Id) || !_entries.TryAdd(definition.Id, definition))
            throw new ArgumentException("Character ID must be non-empty and unique.", nameof(definition));
    }
    public Fighter Create(string id, string name, int team, Vector2 position) =>
        _entries.TryGetValue(id, out var entry) ? entry.Create(name, team, position) : throw new KeyNotFoundException($"Unknown character: {id}");

    public static CharacterRegistry CreateDefault()
    {
        var registry = new CharacterRegistry();
        registry.Register(new("arthur", "Артур", "Мытищи", CharacterStatus.Canon, (n, t, p) => new Arthur(n, t, p)));
        registry.Register(new("herman", "Герман", "Верхний Новгород", CharacterStatus.Canon, (n, t, p) => new Arthur(n, t, p, true)));
        registry.Register(new("fog", "Фог", "Мурино", CharacterStatus.Canon, (n, t, p) => new Fog(n, t, p)));
        registry.Register(new("mytya", "Мытя", "Мытищи", CharacterStatus.Canon, (n, t, p) => new Mytya(n, t, p)));
        registry.Register(new("spider", "Паучность", "Село Молочное", CharacterStatus.Canon, (n, t, p) => new Spider(n, t, p)));
        return registry;
    }
}
