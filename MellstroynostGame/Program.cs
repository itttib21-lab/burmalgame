using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.Characters;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Language;
using MellstroynostGame.Rendering;
using MellstroynostGame.UI;
using MellstroynostGame.Network;
using MellstroynostGame.Assets;
using Raylib_cs;

namespace MellstroynostGame;

internal static partial class Program
{
    private const int Width = 1200, Height = 760;
    private const float Step = 1f / 60f;
    private static readonly CharacterRegistry Registry = CharacterRegistry.CreateDefault();
    private static readonly LocalizationService Loc = new();
    private static readonly ArenaRegistry Maps = ArenaRegistry.CreateDefault();
    private static readonly ArenaCamera Camera = new(Width, 700);
    private static ArenaSeason _season = ArenaSeason.Years2022To2024;
    private static ArenaDefinition _selectedMap = Maps.All.First();
    private static readonly List<(string Text, float Until)> Feed = new();
    private static World? _world;
    private static Fighter? _player;
    private static int _selected;
    private static float _accumulator;
    private static bool _secondary, _ability, _ultimate, _taunt, _exitRequested;
    private static readonly GameSettings Settings = new();
    private static readonly JuiceSystem Juice = new();
    private static GameAudio? _audio;

    [STAThread]
    private static void Main()
    {
        Raylib.InitWindow(Width, Height, "MellstroynostGame");
        Raylib.SetExitKey(KeyboardKey.Null);
        Raylib.SetTargetFPS(60);
        Raylib.SetWindowMinSize(640, 405);
        var render = Raylib.LoadRenderTexture(Width, Height);
        try
        {
            if (!Raylib.IsRenderTextureValid(render)) throw new InvalidOperationException("Не удалось создать экранный буфер");
            using var graphicsAssets = new AssetManager();
            FighterRenderer.LoadSprites(graphicsAssets);
            using var font = CyrillicFont.Load();
            using var audio = new GameAudio(Settings.Volume);
            _audio = audio;
            while (!Raylib.WindowShouldClose() && !_exitRequested)
            {
                float dt = Math.Min(Raylib.GetFrameTime(), .1f);
                UpdateScreen(dt);
                Raylib.BeginTextureMode(render);
                Raylib.ClearBackground(new Color(18, 22, 36));
                DrawScreen(font);
                Raylib.EndTextureMode();
                Raylib.BeginDrawing();
                Raylib.ClearBackground(Color.Black);
                Rectangle destination = ScreenDestination();
                Raylib.DrawTexturePro(render.Texture, new Rectangle(0, 0, Width, -Height), destination, Vector2.Zero, 0, Color.White);
                Raylib.EndDrawing();
            }
        }
        finally { _audio = null; FighterRenderer.ClearSprites(); CloseSessions(); Raylib.UnloadRenderTexture(render); Raylib.CloseWindow(); }
    }

    private static Rectangle ScreenDestination()
    {
        float scale = Math.Min(Raylib.GetScreenWidth() / (float)Width, Raylib.GetScreenHeight() / (float)Height);
        return new Rectangle((Raylib.GetScreenWidth() - Width * scale) / 2, (Raylib.GetScreenHeight() - Height * scale) / 2, Width * scale, Height * scale);
    }
    private static Vector2 MouseLogical()
    {
        Rectangle destination = ScreenDestination(); Vector2 mouse = Raylib.GetMousePosition();
        if (destination.Width <= 0 || destination.Height <= 0) return new Vector2(-10000);
        return new Vector2((mouse.X - destination.X) * Width / destination.Width, (mouse.Y - destination.Y) * Height / destination.Height);
    }

    private static string L(string text) => Loc.TranslateText(text);
    private static Rectangle Card(int index) => new(42 + index * 224, 145, 208, 245);
    private static readonly Rectangle PlayButton = new(435, 625, 330, 52);
    private static readonly Rectangle LanguageButton = new(780, 30, 380, 48);
    private static Rectangle SeasonButton(int index) => new(42 + index * 280, 415, 268, 34);
    private static Rectangle MapButton(int index) => new(42 + index % 5 * 224, 460 + index / 5 * 39, 214, 34);
    private static ArenaDefinition[] SeasonMaps() => Maps.All.Where(m => m.Season == _season).ToArray();
    private static void SelectSeason(ArenaSeason season)
    {
        _season = season; _selectedMap = SeasonMaps()[0];
    }
    private static bool Click(Rectangle rect) => Raylib.IsMouseButtonPressed(MouseButton.Left) && Raylib.CheckCollisionPointRec(MouseLogical(), rect);

    private static void UpdateMenu()
    {
        var entries = Registry.All.ToArray();
        int start = _selected / 5 * 5;
        for (int i = start; i < Math.Min(start + 5, entries.Length); i++)
            if (Click(Card(i - start))) _selected = i;
        if (Raylib.IsKeyPressed(KeyboardKey.Left)) _selected = (_selected + entries.Length - 1) % entries.Length;
        if (Raylib.IsKeyPressed(KeyboardKey.Right)) _selected = (_selected + 1) % entries.Length;
        if (Click(LanguageButton) || Raylib.IsKeyPressed(KeyboardKey.L)) Loc.SetFunnyLanguage(Loc.Mode == LanguageMode.Russian);
        var seasons = Enum.GetValues<ArenaSeason>();
        for (int i = 0; i < seasons.Length; i++) if (Click(SeasonButton(i))) SelectSeason(seasons[i]);
        var maps = SeasonMaps();
        for (int i = 0; i < maps.Length; i++) if (Click(MapButton(i))) _selectedMap = maps[i];
        int mapIndex = Array.IndexOf(maps, _selectedMap);
        if (Raylib.IsKeyPressed(KeyboardKey.Up)) _selectedMap = maps[(mapIndex + maps.Length - 1) % maps.Length];
        if (Raylib.IsKeyPressed(KeyboardKey.Down)) _selectedMap = maps[(mapIndex + 1) % maps.Length];
        if (Raylib.IsKeyPressed(KeyboardKey.Escape)) { _view = View.ModeSelect; return; }
        if (Click(PlayButton) || Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            if (_setupHost) CreateHost(entries[_selected]);
            else { StartGame(entries[_selected]); _view = View.Battle; }
        }
    }

    private static void StartGame(CharacterDefinition selected)
    {
        var world = new World(_selectedMap);
        _player = Registry.Create(selected.Id, Protocol.CleanText(_nickname, Protocol.MaxName) is { Length: > 0 } name ? name : selected.Name, 0, _selectedMap.Spawns[0]);
        world.Add(_player);
        string[] enemies = ["arthur", "fog", "mytya", "spider"];
        for (int i = 0; i < enemies.Length; i++)
        {
            string id = enemies[i];
            var definition = Registry.All.First(c => c.Id == id);
            world.Add(Registry.Create(id, definition.Name + "-бот", i + 1, _selectedMap.Spawns[(i + 1) % _selectedMap.Spawns.Count]));
        }
        Juice.Clear();
        world.Damaged += OnDamage; world.AbilityUsed += OnAbility; world.Taunted += OnTaunt;
        _trainingScores.Clear();
        foreach (var fighter in world.Fighters) _trainingScores[fighter.Id] = (fighter.Name, 0, 0);
        world.Killed += e =>
        {
            Feed.Add((Loc.FormatKillFeed(e.Killer, e.Victim), world.Time + 5));
            RecordTrainingKill(e);
        };
        _world = world; Feed.Clear(); _accumulator = 0;
        Camera.Reset(_player.Position, world.Width, world.Height);
        _secondary = _ability = _ultimate = _taunt = false;
    }

    private static void UpdateGame(float dt)
    {
        _host?.Pump();
        bool chatActive = UpdateChat();
        if (!chatActive && Raylib.IsKeyPressed(KeyboardKey.Escape)) { LeaveSession(); return; }
        var world = _world!; var player = _player!;
        bool finished = _host?.MatchFinished ?? TrainingFinished(world);
        if (finished && !chatActive && Click(RematchButton))
        {
            if (_host != null) { if (_host.Rematch()) ResetHostRound(); }
            else StartGame(Registry.All.ElementAt(_selected));
            return;
        }
        if (!chatActive && !finished)
        {
            _secondary |= Raylib.IsMouseButtonPressed(MouseButton.Right);
            _ability |= Raylib.IsKeyPressed(KeyboardKey.E);
            _ultimate |= Raylib.IsKeyPressed(KeyboardKey.Q);
            _taunt |= Raylib.IsKeyPressed(KeyboardKey.T);
        }
        else _secondary = _ability = _ultimate = _taunt = false;
        _accumulator += dt;
        while (_accumulator >= Step)
        {
            var inputs = new Dictionary<int, FighterInput>();
            Vector2 move = new((Raylib.IsKeyDown(KeyboardKey.D) ? 1 : 0) - (Raylib.IsKeyDown(KeyboardKey.A) ? 1 : 0),
                (Raylib.IsKeyDown(KeyboardKey.S) ? 1 : 0) - (Raylib.IsKeyDown(KeyboardKey.W) ? 1 : 0));
            if (chatActive) move = Vector2.Zero;
            inputs[player.Id] = new FighterInput(move, Camera.ScreenToWorld(MouseLogical() - Juice.ShakeOffset), !chatActive && Raylib.IsMouseButtonDown(MouseButton.Left), _secondary, _ability, _ultimate, _taunt);
            if (_host != null) _host.Step(Step, inputs[player.Id]);
            else
            {
                foreach (var bot in world.Fighters.Where(f => f != player && f.IsAlive)) inputs[bot.Id] = _botController.Decide(world, bot);
                if (!finished) world.Update(Step, inputs);
            }
            _secondary = _ability = _ultimate = _taunt = false;
            _accumulator -= Step;
        }
        Feed.RemoveAll(e => e.Until < world.Time);
        Camera.Update(player.Position, world.Width, world.Height, dt);
        Juice.Update(dt, WorldVisuals(world));
    }

    private static void DrawMenu(CyrillicFont font)
    {
        float time = (float)Raylib.GetTime();
        MenuBackground.Draw(font, L("МЕЛЛСТРОЙНОСТЬ: ARENA"), time, L);
        font.Draw(Loc.Get(TextKey.SelectCharacter), new Vector2(42, 108), 27, Color.SkyBlue);
        Raylib.DrawRectangleRec(LanguageButton, new Color(42, 52, 73));
        string language = Loc.Mode == LanguageMode.Russian ? Loc.Get(TextKey.RussianLanguage) : Loc.Get(TextKey.HybridLanguage);
        font.Draw(language + "  [L]", new Vector2(792, 42), 19, Color.White);
        var entries = Registry.All.ToArray();
        int start = _selected / 5 * 5;
        for (int i = start; i < Math.Min(start + 5, entries.Length); i++)
        {
            var rect = Card(i - start); var c = entries[i];
            CharacterCards.Draw(font, c, rect, i == _selected, time, L);
        }
        var seasons = Enum.GetValues<ArenaSeason>();
        for (int i = 0; i < seasons.Length; i++)
        {
            var button = SeasonButton(i);
            Raylib.DrawRectangleRec(button, seasons[i] == _season ? new Color(61, 92, 100) : new Color(39, 47, 61));
            string label = Maps.All.First(m => m.Season == seasons[i]).SeasonLabel;
            font.Draw(L(label), new Vector2(button.X + 8, button.Y + 8), 16, Color.White);
        }
        var maps = SeasonMaps();
        for (int i = 0; i < maps.Length; i++)
        {
            var button = MapButton(i); var map = maps[i];
            Raylib.DrawRectangleRec(button, map.Id == _selectedMap.Id ? new Color(69, 117, 116) : new Color(40, 50, 65));
            font.Draw(map.Tag + " " + map.Name, new Vector2(button.X + 7, button.Y + 9), 14, Color.White);
        }
        font.Draw(L("Карта: ") + _selectedMap.Name + " — " + L(_selectedMap.Feature), new Vector2(42, 552), 17, Color.LightGray);
        font.Draw(L("Бойцы: стрелки влево/вправо. Карты: вверх/вниз или мышь."), new Vector2(42, 582), 16, Color.LightGray);
        Raylib.DrawRectangleRec(PlayButton, new Color(60, 151, 135));
        font.Draw(Loc.Get(TextKey.Play) + "  [Enter]", new Vector2(PlayButton.X + 16, PlayButton.Y + 15), 20, Color.White);
        font.Draw(L(_setupHost ? "Выберите карту и бойца для комнаты. Esc — назад." : "Выберите карту и бойца для тренировки. Esc — назад."), new Vector2(42, 707), 17, Color.LightGray);
    }

    private static bool TrainingFinished(World world) => world.Fighters.Where(f => f.IsAlive).Select(f => f.Team).Distinct().Take(2).Count() <= 1;

    private static void DrawGame(CyrillicFont font)
    {
        var world = _world!; var player = _player!;
        Raylib.BeginMode2D(new Camera2D(Juice.ShakeOffset, Camera.TopLeft, 0, 1));
        ArenaRenderer.Draw(world.Arena!, world.MapRuntime!, world.Time);
        foreach (var pulse in world.Pulses)
        {
            Raylib.DrawCircleV(pulse.Position, pulse.Radius, pulse.Area ? new Color(105, 197, 224, 55) : new Color(255, 185, 100, 70));
            Raylib.DrawCircleLinesV(pulse.Position, pulse.Radius, pulse.Area ? Color.SkyBlue : Color.Orange);
        }
        foreach (var projectile in world.Projectiles)
            Raylib.DrawCircleV(projectile.Position, projectile.Radius, projectile.Owner.CharacterId == "spider" ? Color.RayWhite : Color.SkyBlue);
        foreach (var fighter in world.Fighters) FighterRenderer.Draw(fighter, font, world.Time);
        Juice.Draw(font, WorldVisuals(world), L);
        Raylib.EndMode2D();
        if (player.HasEffect(EffectKind.Blind))
        {
            Raylib.DrawRectangle(0, 0, Width, 700, new Color(13, 16, 25, 205));
            font.Draw(L("Обзор ограничен!"), new Vector2(460, 300), 30, Color.White);
        }
        var snapshot = SnapshotBuilder.Create(world, 0, _host?.Lobby.Players ?? TrainingScores());
        var self = snapshot.Fighters.First(f => f.Id == player.Id);
        Hud.DrawFeed(font, Feed.Select(m => m.Text));
        Hud.Draw(font, self, L); Hud.DrawMinimap(world.Arena!, snapshot.Fighters, self);
        bool finished = _host?.MatchFinished ?? TrainingFinished(world);
        if (finished)
        {
            int winner = _host?.WinnerTeam ?? world.Fighters.Where(f => f.IsAlive).Select(f => f.Team).Distinct().DefaultIfEmpty(-1).First();
            DrawRoundEnd(font, winner, player.Team, _host?.Lobby.Players ?? TrainingScores());
        }
        DrawBattleOverlay(font, _host?.Lobby.Players ?? TrainingScores());
    }
}
