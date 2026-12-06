using System.Numerics;
using System.Text.Json;
using MellstroynostGame.Game;

namespace MellstroynostGame.Network;

public static class Protocol
{
    public const int Version = 2, MaxFrameBytes = 65536, MaxPlayers = 6, MaxName = 16, MaxChat = 200;
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true, MaxDepth = 16 };
    public static byte[] Encode<T>(string type, T payload) => JsonSerializer.SerializeToUtf8Bytes(new WireMessage(type, JsonSerializer.SerializeToElement(payload, Json)), Json);
    public static WireMessage Decode(byte[] bytes) => JsonSerializer.Deserialize<WireMessage>(bytes, Json) ?? throw new JsonException("Empty message");
    public static T Read<T>(WireMessage packet)
    {
        var result = packet.Data.Deserialize<T>(Json);
        return result is null ? throw new JsonException("Empty payload") : result;
    }
    public static string CleanText(string? text, int max)
    {
        if (string.IsNullOrWhiteSpace(text)) return "";
        return new string(text.Trim().Where(c => !char.IsControl(c) && !char.IsSurrogate(c)).Take(max).ToArray());
    }
}
public sealed record WireMessage(string Type, JsonElement Data);
public sealed record HelloPacket(int Version, string Name, string CharacterId);
public sealed record WelcomePacket(int PlayerId);
public sealed record SelectionPacket(string CharacterId);
public sealed record ReadyPacket(bool Ready);
public sealed record InputPacket(long Sequence, Vector2 Move, Vector2 Aim, bool Primary, bool Secondary, bool Ability, bool Ultimate, bool Taunt);
public sealed record ChatPacket(string Text);
public sealed record ChatLine(string Sender, string Text);
public sealed record ErrorPacket(string Message);
public enum MatchMode { FreeForAll, Teams }
public sealed record LobbyPlayer(int Id, string Name, string CharacterId, bool Ready, bool Bot, int Team, int FighterId, int Kills, int Deaths, bool WantsRematch = false);
public sealed record LobbyPacket(string MapId, MatchMode Mode, bool FunnyLanguage, bool Started, LobbyPlayer[] Players, int Round = 0);
public sealed record FighterState(int Id, Vector2 Position, Vector2 Facing, string CharacterId, string DisplayName,
    float Radius, float Health, float MaxHealth, bool Blind, float PrimaryCooldown, float SecondaryCooldown,
    float AbilityCooldown, float UltimateCooldown, bool Alive, int Team, EffectKind[] Effects, float Rage = 0, float[]? MaxCooldowns = null);
public sealed record ProjectileState(int Id, Vector2 Position, float Radius, string CharacterId);
public sealed record PulseState(Vector2 Position, float Radius, bool Area);
public sealed record MatchSnapshot(long Sequence, float Time, FighterState[] Fighters, ProjectileState[] Projectiles,
    PulseState[] Pulses, bool[] PickupsAvailable, LobbyPlayer[] Scores, int Round = 1, bool Finished = false, int WinnerTeam = -1);
