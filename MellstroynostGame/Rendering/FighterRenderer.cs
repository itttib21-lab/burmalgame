using System.Numerics;
using Raylib_cs;
using MellstroynostGame.Assets;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Language;
using MellstroynostGame.Network;

namespace MellstroynostGame.Rendering;

public static class FighterRenderer
{
    private static readonly Dictionary<string, Action<Vector2, float, float>> Portraits = new(StringComparer.OrdinalIgnoreCase)
    {
        ["arthur"] = (p, r, t) => DrawArthur(p, r, t, false),
        ["herman"] = (p, r, t) => DrawArthur(p, r, t, true),
        ["fog"] = DrawFog, ["mytya"] = DrawMytya, ["spider"] = DrawSpider
    };
    private static readonly Dictionary<string, Texture2D> Sprites = new(StringComparer.OrdinalIgnoreCase);
    public static void LoadSprites(AssetManager assets)
    {
        Sprites.Clear();
        foreach (string id in Portraits.Keys)
            if (assets.TryTexture(id + ".png", out var texture)) Sprites[id] = texture;
    }
    public static void ClearSprites() => Sprites.Clear();
    public static bool TryGetSprite(string characterId, out Texture2D texture) => Sprites.TryGetValue(characterId, out texture);
    public static void RegisterPortrait(string characterId, Action<Vector2, float, float> draw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId);
        ArgumentNullException.ThrowIfNull(draw);
        Portraits.Add(characterId, draw);
    }
    public static void DrawPortrait(string characterId, Vector2 position, float radius, float time)
    {
        if (Sprites.TryGetValue(characterId, out var sprite) && sprite.Width > 0 && sprite.Height > 0)
        {
            float scale = Math.Min(radius * 2 / sprite.Width, radius * 2 / sprite.Height);
            float width = sprite.Width * scale, height = sprite.Height * scale;
            Raylib.DrawTexturePro(sprite, new Rectangle(0, 0, sprite.Width, sprite.Height),
                new Rectangle(position.X - width / 2, position.Y - height / 2, width, height), Vector2.Zero, 0, Color.White);
        }
        else if (Portraits.TryGetValue(characterId, out var draw)) draw(position, radius, time);
        else Raylib.DrawCircleV(position, radius, Color.Gray);
    }
    public static void Draw(Fighter fighter, CyrillicFont font, float time)
    {
        if (!fighter.IsAlive) return;
        Vector2 p = fighter.Position;
        DrawPortrait(fighter.DisplayCharacterId, p, fighter.DisplayRadius, time);
        DrawEffectRing(p, fighter.DisplayRadius, fighter.Effects.Select(e => e.Kind));
        Raylib.DrawLineEx(p, p + fighter.Facing * (fighter.DisplayRadius + 9), 2, Color.White);
        // A disguised Fog deliberately uses the target's displayed nickname, not its own.
        font.Draw(fighter.DisplayName, p + new Vector2(-fighter.DisplayRadius, -fighter.DisplayRadius - 24), 15, Color.White);
        int bar = (int)(fighter.DisplayRadius * 2);
        Raylib.DrawRectangle((int)(p.X - fighter.DisplayRadius), (int)(p.Y + fighter.DisplayRadius + 6), bar, 5, Color.DarkGray);
        Raylib.DrawRectangle((int)(p.X - fighter.DisplayRadius), (int)(p.Y + fighter.DisplayRadius + 6), (int)(bar * fighter.Health / fighter.MaxHealth), 5, Color.Lime);
        if (fighter is Arthur arthur && arthur.Rage > 0)
            Raylib.DrawRectangle((int)(p.X - fighter.DisplayRadius), (int)(p.Y + fighter.DisplayRadius + 13), (int)(bar * arthur.Rage / 100), 3, Color.Orange);
    }
    public static void DrawRemote(FighterState fighter, CyrillicFont font, float time)
    {
        if (!fighter.Alive) return;
        Vector2 p = fighter.Position;
        DrawPortrait(fighter.CharacterId, p, fighter.Radius, time);
        DrawEffectRing(p, fighter.Radius, fighter.Effects ?? Array.Empty<EffectKind>());
        Raylib.DrawLineEx(p, p + fighter.Facing * (fighter.Radius + 9), 2, Color.White);
        font.Draw(fighter.DisplayName, p + new Vector2(-fighter.Radius, -fighter.Radius - 24), 15, Color.White);
        int bar = (int)(fighter.Radius * 2);
        Raylib.DrawRectangle((int)(p.X - fighter.Radius), (int)(p.Y + fighter.Radius + 6), bar, 5, Color.DarkGray);
        float ratio = fighter.MaxHealth > 0 ? Math.Clamp(fighter.Health / fighter.MaxHealth, 0, 1) : 0;
        Raylib.DrawRectangle((int)(p.X - fighter.Radius), (int)(p.Y + fighter.Radius + 6), (int)(bar * ratio), 5, Color.Lime);
    }
    private static void DrawEffectRing(Vector2 position, float radius, IEnumerable<EffectKind> effects)
    {
        var kinds = effects.ToArray();
        if (kinds.Length == 0) return;
        Color color = kinds.Contains(EffectKind.Stun) || kinds.Contains(EffectKind.Root) ? Color.Yellow :
            kinds.Contains(EffectKind.DamageBoost) ? Color.Red : Color.SkyBlue;
        Raylib.DrawCircleLinesV(position, radius + 5, color);
    }
    private static void DrawArthur(Vector2 p, float r, float t, bool herman)
    {
        Color cap = herman ? new Color(154, 91, 207) : new Color(232, 71, 91);
        Raylib.DrawCircleV(p, r, new Color(247, 197, 145));
        Raylib.DrawCircleV(p + new Vector2(-r * .32f, -r * .1f), r * .09f, Color.Black);
        Raylib.DrawCircleV(p + new Vector2(r * .32f, -r * .1f), r * .09f, Color.Black);
        Raylib.DrawLineEx(p + new Vector2(-r * .35f, r * .35f), p + new Vector2(0, r * .5f), 2, Color.Black);
        Raylib.DrawLineEx(p + new Vector2(0, r * .5f), p + new Vector2(r * .35f, r * .35f), 2, Color.Black);
        Raylib.DrawCircleV(p + new Vector2(0, -r * .72f), r * .64f, cap);
        Vector2 top = p + new Vector2(0, -r * 1.35f);
        Raylib.DrawLineEx(top + new Vector2(0, 5), top, 2, Color.Gray);
        Vector2 blade = new(MathF.Cos(t * 9), MathF.Sin(t * 9) * .35f);
        Raylib.DrawLineEx(top - blade * r * .8f, top + blade * r * .8f, 4, herman ? Color.SkyBlue : Color.Yellow);
    }
    private static void DrawFog(Vector2 p, float r, float t)
    {
        Raylib.DrawCircleV(p + new Vector2(-r * .35f, r * .1f), r * .8f, new Color(38, 40, 58, 110));
        Raylib.DrawCircleV(p + new Vector2(r * .4f, r * .15f), r * .9f, new Color(55, 52, 72, 130));
        Raylib.DrawEllipse((int)p.X, (int)(p.Y - r * .12f), r * .78f, r * 1.24f, new Color(32, 30, 44));
        float glow = 2 + MathF.Sin(t * 5) * .6f;
        Raylib.DrawCircleV(p + new Vector2(-r * .28f, -r * .35f), glow + r * .09f, Color.SkyBlue);
        Raylib.DrawCircleV(p + new Vector2(r * .28f, -r * .35f), glow + r * .09f, Color.SkyBlue);
    }
    private static void DrawMytya(Vector2 p, float r, float t)
    {
        Raylib.DrawEllipse((int)p.X, (int)(p.Y + r * .32f), r * 1.15f, r * .68f, new Color(101, 163, 192));
        Raylib.DrawCircleV(p + new Vector2(0, -r * .2f), r * .68f, new Color(248, 196, 148));
        for (int i = 0; i < 4; i++)
        {
            float a = t * 1.5f + i * MathF.PI / 2;
            Vector2 bubble = p + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r * 1.35f;
            Raylib.DrawCircleLines((int)bubble.X, (int)bubble.Y, r * .18f, Color.SkyBlue);
        }
    }
    private static void DrawSpider(Vector2 p, float r, float t)
    {
        for (int side = -1; side <= 1; side += 2)
        for (int i = 0; i < 4; i++)
        {
            float twitch = MathF.Sin(t * 11 + i * 2 + side) * r * .12f;
            Vector2 start = p + new Vector2(side * r * .5f, (i - 1.5f) * r * .35f);
            Vector2 knee = p + new Vector2(side * r * 1.05f, (i - 1.5f) * r * .65f + twitch);
            Vector2 end = knee + new Vector2(side * r * .4f, r * .45f);
            Raylib.DrawLineEx(start, knee, Math.Max(2, r * .12f), new Color(95, 61, 94));
            Raylib.DrawLineEx(knee, end, Math.Max(2, r * .12f), new Color(95, 61, 94));
        }
        Raylib.DrawCircleV(p, r, new Color(92, 52, 80));
        Raylib.DrawCircleV(p + new Vector2(-r * .3f, -r * .25f), r * .13f, Color.Red);
        Raylib.DrawCircleV(p + new Vector2(r * .3f, -r * .25f), r * .13f, Color.Red);
    }
}
