using System.Net;
using System.Net.Sockets;
using System.Numerics;
using MellstroynostGame.Game;
using MellstroynostGame.Game.AI;
using MellstroynostGame.Game.Maps;
using MellstroynostGame.Language;
using MellstroynostGame.Network;
using MellstroynostGame.Rendering;
using MellstroynostGame.UI;
using Raylib_cs;

namespace MellstroynostGame;

internal static partial class Program
{
    private enum View { ModeSelect, Settings, Setup, CharacterMap, Lobby, Battle, ClientBattle }
    private static View _view = View.ModeSelect;
    private static bool _setupHost;
    private static LanguageMode _menuLanguage = LanguageMode.Hybrid;
    private static string _nickname = "Игрок", _ip = "127.0.0.1", _bindIp = "0.0.0.0", _port = "7777", _error = "";
    private static int _focus = -1;
    private static HostSession? _host;
    private static ClientSession? _client;
    private static ArenaDefinition? _remoteMap;
    private static ArenaRuntime? _remoteRuntime;
    private static readonly BotController _botController = new();
    private static readonly List<ChatLine> _chat = new();
    private static readonly Dictionary<int, (string Name, int Kills, int Deaths)> _trainingScores = new();
    private static bool _chatOpen;
    private static string _chatDraft = "";
    private static float _clientSendTimer;
    private static readonly Rectangle[] MainButtons = [new(68, 245, 500, 55), new(68, 315, 500, 55), new(68, 385, 500, 55), new(68, 455, 500, 55), new(68, 525, 500, 55), new(68, 595, 500, 55)];
    private static readonly Rectangle MainName = new(720, 180, 390, 48), MainLanguage = new(720, 255, 390, 48);
    private static bool _mainNameEditing;
    private static Rectangle InputRect(int index) => new(410, 220 + index * 70, 420, 48);
    private static Rectangle LobbyCard(int index) => new(42 + index * 224, 75, 208, 215);
    private static readonly Rectangle ReadyButton = new(795, 410, 300, 45), BotButton = new(795, 465, 300, 45),
        ModeButton = new(795, 520, 300, 45), StartButton = new(795, 575, 300, 45),
        PrevMapButton = new(795, 340, 50, 40), NextMapButton = new(1045, 340, 50, 40),
        RoomLanguageButton = new(42, 660, 500, 38);
    private static Rectangle LobbySeason(int i) => new(42 + i * 174, 530, 166, 30);
    private static Rectangle LobbyMap(int i) => new(42 + (i % 5) * 140, 565 + (i / 5) * 32, 134, 28);

    private static void UpdateScreen(float dt)
    {
        switch (_view)
        {
            case View.ModeSelect: UpdateModeSelect(); break;
            case View.Settings: UpdateSettings(); break;
            case View.Setup: UpdateSetup(); break;
            case View.CharacterMap: UpdateMenu(); break;
            case View.Lobby: UpdateLobby(); break;
            case View.Battle: UpdateGame(dt); break;
            case View.ClientBattle: UpdateClientBattle(dt); break;
        }
    }
    private static void DrawScreen(CyrillicFont font)
    {
        switch (_view)
        {
            case View.ModeSelect: DrawModeSelect(font); break;
            case View.Settings: DrawSettings(font); break;
            case View.Setup: DrawSetup(font); break;
            case View.CharacterMap: DrawMenu(font); break;
            case View.Lobby: DrawLobby(font); break;
            case View.Battle: DrawGame(font); break;
            case View.ClientBattle: DrawClientBattle(font); break;
        }
    }
    private static void Button(CyrillicFont font, Rectangle rect, string text, bool selected = false)
    {
        Raylib.DrawRectangleRec(rect, selected ? new Color(61, 126, 119) : new Color(42, 53, 70));
        Raylib.DrawRectangleLinesEx(rect, 1, Color.SkyBlue);
        float size = 18;
        float measured = font.Measure(text, size).X;
        if (measured > rect.Width - 24) size = Math.Max(10, size * (rect.Width - 24) / measured);
        font.Draw(text, new Vector2(rect.X + 12, rect.Y + 13), size, Color.White);
    }
    private static void UpdateModeSelect()
    {
        if (Raylib.IsMouseButtonPressed(MouseButton.Left)) _mainNameEditing = Raylib.CheckCollisionPointRec(MouseLogical(), MainName);
        if (_mainNameEditing)
        {
            _nickname = ReadTyped(_nickname, Protocol.MaxName);
            if (Raylib.IsKeyPressed(KeyboardKey.Enter) || Raylib.IsKeyPressed(KeyboardKey.Escape)) _mainNameEditing = false;
        }
        if (Click(MainLanguage) || (!_mainNameEditing && Raylib.IsKeyPressed(KeyboardKey.L))) Loc.SetFunnyLanguage(Loc.Mode == LanguageMode.Russian);
        if (Click(MainButtons[0])) { _setupHost = false; StartGame(Registry.All.ElementAt(_selected)); _view = View.Battle; }
        else if (Click(MainButtons[1])) { _setupHost = true; _focus = -1; _error = ""; _view = View.Setup; }
        else if (Click(MainButtons[2])) { _setupHost = false; _focus = -1; _error = ""; _view = View.Setup; }
        else if (Click(MainButtons[3])) { _view = View.Settings; }
        else if (Click(MainButtons[4])) { _setupHost = false; _view = View.CharacterMap; }
        else if (Click(MainButtons[5])) _exitRequested = true;
    }
    private static void DrawModeSelect(CyrillicFont font)
    {
        MenuBackground.Draw(font, L("МЕЛЛСТРОЙНОСТЬ: ARENA"), (float)Raylib.GetTime(), L);
        font.Draw(L("АРЕНА ВЫЗЫВАЕТ"), new Vector2(70, 160), 22, Color.SkyBlue);
        Button(font, MainButtons[0], L("Одиночная игра (боты)"), true);
        Button(font, MainButtons[1], Loc.Get(TextKey.CreateServer));
        Button(font, MainButtons[2], L("Подключиться"));
        Button(font, MainButtons[3], L("Настройки"));
        Button(font, MainButtons[4], L("Выбор бойца и карты"));
        Button(font, MainButtons[5], L("Выход"));
        Raylib.DrawRectangle(690, 145, 445, 235, new Color(24, 36, 50, 230));
        font.Draw(L("НИКНЕЙМ"), new Vector2(720, 155), 17, Color.LightGray);
        Raylib.DrawRectangleRec(MainName, new Color(39, 54, 67));
        Raylib.DrawRectangleLinesEx(MainName, 2, _mainNameEditing ? Color.Yellow : Color.SkyBlue);
        font.Draw(_nickname + (_mainNameEditing ? "_" : ""), new Vector2(735, 193), 19, Color.White);
        Button(font, MainLanguage, Loc.Mode == LanguageMode.Russian ? "Обычный русский [L]" : L("Бурмалда-Меллстройность [L]"));
        font.Draw(L("Выбирай свой город."), new Vector2(720, 320), 18, Color.LightGray);
        font.Draw(L("Не забывай про пропеллер."), new Vector2(720, 346), 18, Color.LightGray);
    }
    private static readonly Rectangle VolumeBar = new(440, 240, 360, 24), ResolutionPrev = new(440, 330, 60, 45),
        ResolutionNext = new(740, 330, 60, 45), FullscreenButton = new(440, 415, 360, 50), BackSettings = new(440, 535, 360, 50);
    private static void UpdateSettings()
    {
        if ((Raylib.IsMouseButtonDown(MouseButton.Left) || Raylib.IsMouseButtonPressed(MouseButton.Left)) && Raylib.CheckCollisionPointRec(MouseLogical(), VolumeBar))
            Settings.SetVolume((MouseLogical().X - VolumeBar.X) / VolumeBar.Width);
        if (Click(ResolutionPrev)) Settings.ChangeResolution(-1);
        if (Click(ResolutionNext)) Settings.ChangeResolution(1);
        if (Click(FullscreenButton)) Settings.ToggleFullscreen();
        if (Click(BackSettings) || Raylib.IsKeyPressed(KeyboardKey.Escape)) _view = View.ModeSelect;
    }
    private static void DrawSettings(CyrillicFont font)
    {
        MenuBackground.Draw(font, L("МЕЛЛСТРОЙНОСТЬ: ARENA"), (float)Raylib.GetTime(), L);
        font.Draw(L("Настройки"), new Vector2(440, 155), 29, Color.White);
        font.Draw(L("Громкость") + $"  {(int)(Settings.Volume * 100)}%", new Vector2(440, 205), 19, Color.White);
        Raylib.DrawRectangleRec(VolumeBar, new Color(53, 65, 77));
        Raylib.DrawRectangle((int)VolumeBar.X, (int)VolumeBar.Y, (int)(VolumeBar.Width * Settings.Volume), (int)VolumeBar.Height, new Color(96, 210, 177));
        font.Draw(L("Разрешение"), new Vector2(440, 290), 19, Color.White);
        Button(font, ResolutionPrev, "<"); Button(font, ResolutionNext, ">");
        font.Draw($"{Settings.Resolution.Width} × {Settings.Resolution.Height}", new Vector2(535, 342), 20, Color.White);
        Button(font, FullscreenButton, L(Settings.Fullscreen ? "Полный экран: да" : "Полный экран: нет"), Settings.Fullscreen);
        Button(font, BackSettings, L("Назад"));
    }
    private static void UpdateSetup()
    {
        if (Raylib.IsKeyPressed(KeyboardKey.Escape)) { _view = View.ModeSelect; return; }
        for (int i = 0; i < 3; i++) if (Click(InputRect(i))) _focus = i;
        if (_focus >= 0)
        {
            string value = _focus == 0 ? _nickname : _focus == 1 ? (_setupHost ? _bindIp : _ip) : _port;
            value = ReadTyped(value, _focus == 0 ? Protocol.MaxName : _focus == 1 ? 45 : 5, _focus == 2, _focus == 1);
            if (_focus == 0) _nickname = value; else if (_focus == 1) { if (_setupHost) _bindIp = value; else _ip = value; } else _port = value;
        }
        if (Click(new Rectangle(470, 490, 280, 52)))
        {
            _focus = -1;
            if (!int.TryParse(_port, out int port) || port is < 1 or > 65535 || Protocol.CleanText(_nickname, Protocol.MaxName).Length == 0)
            { _error = "Введите ник и порт от 1 до 65535"; return; }
            string addressText = _setupHost ? _bindIp : _ip;
            if (!IPAddress.TryParse(addressText, out var address) || address.AddressFamily != AddressFamily.InterNetwork || (!_setupHost && address.Equals(IPAddress.Any)))
            { _error = "Введите корректный IPv4-адрес"; return; }
            if (_setupHost) { _view = View.CharacterMap; return; }
            try
            {
                _menuLanguage = Loc.Mode;
                _client = new ClientSession(_ip, port, _nickname, Registry.All.ElementAt(_selected).Id);
                _client.ChatReceived += OnChat; _client.KillReceived += OnRemoteKill;
                _client.DamageReceived += OnDamage; _client.AbilityReceived += OnAbility; _client.TauntReceived += OnTaunt;
                _chat.Clear(); Feed.Clear(); _error = ""; _view = View.Lobby;
            }
            catch (Exception e) when (e is ArgumentException or System.Net.Sockets.SocketException) { _error = e.Message; }
        }
    }
    private static string ReadTyped(string value, int limit, bool digitsOnly = false, bool ipOnly = false)
    {
        int code;
        while ((code = Raylib.GetCharPressed()) > 0)
        {
            if (code < 32 || code > 0xFFFF || value.Length >= limit) continue;
            char c = (char)code;
            if (digitsOnly && !char.IsAsciiDigit(c)) continue;
            if (ipOnly && !(char.IsAsciiDigit(c) || c == '.')) continue;
            if (!char.IsControl(c) && !char.IsSurrogate(c)) value += c;
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Backspace) && value.Length > 0) value = value[..^1];
        return value;
    }
    private static void DrawSetup(CyrillicFont font)
    {
        font.Draw(_setupHost ? L("Создать сервер") : L("Подключиться"), new Vector2(410, 115), 30, Color.White);
        string[] labels = [L("Никнейм"), _setupHost ? L("IP сервера") : "IP", L("Порт TCP")];
        string[] values = [_nickname, _setupHost ? _bindIp : _ip, _port];
        for (int i = 0; i < 3; i++)
        {
            var r = InputRect(i); font.Draw(labels[i], new Vector2(250, r.Y + 12), 19, Color.LightGray);
            Raylib.DrawRectangleRec(r, new Color(36, 45, 59)); Raylib.DrawRectangleLinesEx(r, 2, _focus == i ? Color.SkyBlue : Color.Gray);
            font.Draw(values[i], new Vector2(r.X + 10, r.Y + 12), 20, Color.White);
        }
        Button(font, new Rectangle(470, 490, 280, 52), _setupHost ? L("Далее: выбор карты") : L("Подключиться"));
        font.Draw(L("Нажмите на поле для ввода. Esc — назад."), new Vector2(345, 570), 17, Color.LightGray);
        if (_setupHost) font.Draw(L("0.0.0.0 — все сетевые интерфейсы; либо введите свой локальный IPv4."), new Vector2(225, 600), 15, Color.LightGray);
        if (_error.Length > 0) font.Draw(_error, new Vector2(250, 620), 17, Color.Red);
    }
    private static void CreateHost(MellstroynostGame.Game.CharacterDefinition character)
    {
        try
        {
            _menuLanguage = Loc.Mode;
            _host = new HostSession(int.Parse(_port), _nickname, character.Id, _selectedMap, Loc.Mode == LanguageMode.Hybrid, Registry, Maps, bindAddress: IPAddress.Parse(_bindIp));
            _host.ChatReceived += OnChat; _host.KillReceived += OnRemoteKill;
            _host.DamageReceived += OnDamage; _host.AbilityReceived += OnAbility; _host.TauntReceived += OnTaunt;
            _chat.Clear(); Feed.Clear(); _error = ""; _view = View.Lobby;
        }
        catch (Exception e) when (e is ArgumentException or System.Net.Sockets.SocketException or FormatException or OverflowException)
        { _error = e.Message; _view = View.Setup; }
    }
    private static void UpdateLobby()
    {
        _host?.Pump(); _client?.Pump();
        if (Raylib.IsKeyPressed(KeyboardKey.Escape)) { LeaveSession(); return; }
        LobbyPacket? lobby = _host?.Lobby ?? _client?.Lobby;
        if (lobby != null) Loc.SetFunnyLanguage(lobby.FunnyLanguage);
        if (_client != null && lobby?.Started == true)
        {
            try { _remoteMap = Maps.Get(lobby.MapId); _remoteRuntime = new ArenaRuntime(_remoteMap); }
            catch (KeyNotFoundException) { _error = "Неизвестная карта сервера"; return; }
            Camera.Reset(_remoteMap.Spawns[0], _remoteMap);
            _clientSendTimer = 0; _view = View.ClientBattle; return;
        }
        if (lobby == null) return;
        var characters = Registry.All.ToArray(); int selected = _selected;
        for (int i = 0; i < Math.Min(5, characters.Length); i++) if (Click(LobbyCard(i))) selected = i;
        if (Raylib.IsKeyPressed(KeyboardKey.Left)) selected = (selected + characters.Length - 1) % characters.Length;
        if (Raylib.IsKeyPressed(KeyboardKey.Right)) selected = (selected + 1) % characters.Length;
        if (selected != _selected)
        {
            _selected = selected;
            if (_host != null) _host.SelectCharacter(characters[selected].Id); else _client?.Select(characters[selected].Id);
        }
        int localId = _host?.LocalPlayerId ?? _client?.PlayerId ?? 0;
        var local = lobby.Players.FirstOrDefault(p => p.Id == localId);
        if (Click(ReadyButton) && local != null)
        { if (_host != null) _host.ToggleReady(); else _client?.Ready(!local.Ready); }
        if (_host == null) return;
        var seasons = Enum.GetValues<ArenaSeason>();
        for (int i = 0; i < seasons.Length; i++)
            if (Click(LobbySeason(i))) { _season = seasons[i]; _host.SelectMap(SeasonMaps()[0].Id); }
        var seasonMaps = SeasonMaps();
        for (int i = 0; i < seasonMaps.Length; i++) if (Click(LobbyMap(i))) _host.SelectMap(seasonMaps[i].Id);
        if (Click(BotButton)) _host.AddBot();
        if (Click(RoomLanguageButton)) _host.ToggleLanguage();
        if (Click(ModeButton)) _host.ToggleMode();
        if (Click(PrevMapButton) || Click(NextMapButton))
        {
            var maps = Maps.All.ToArray(); int current = Array.FindIndex(maps, m => m.Id == lobby.MapId);
            int direction = Click(PrevMapButton) ? -1 : 1;
            _host.SelectMap(maps[(current + direction + maps.Length) % maps.Length].Id);
        }
        if (Click(StartButton) && _host.Start())
        {
            ResetHostRound(); _view = View.Battle;
        }
    }
    private static void DrawLobby(CyrillicFont font)
    {
        LobbyPacket? lobby = _host?.Lobby ?? _client?.Lobby;
        font.Draw(L("Лобби — выбор персонажа"), new Vector2(42, 35), 27, Color.White);
        if (lobby == null) { font.Draw(_client?.Status ?? "", new Vector2(42, 90), 20, Color.LightGray); return; }
        var characters = Registry.All.ToArray();
        for (int i = 0; i < Math.Min(5, characters.Length); i++)
        {
            var r = LobbyCard(i); var c = characters[i];
            CharacterCards.Draw(font, c, r, i == _selected, (float)Raylib.GetTime(), L, compact: true);
        }
        font.Draw(L("Игроки и готовность"), new Vector2(42, 290), 21, Color.SkyBlue);
        int localId = _host?.LocalPlayerId ?? _client?.PlayerId ?? 0; int y = 330;
        foreach (var p in lobby.Players)
        {
            var hero = characters.FirstOrDefault(c => c.Id == p.CharacterId);
            string team = lobby.Mode == MatchMode.Teams ? $"  [{(p.Team == 0 ? "A" : "B")}]" : "";
            font.Draw($"{(p.Id == localId ? "> " : "  ")}{p.Name}  {hero?.Tag} {hero?.Name}{team}  {(p.Ready ? L("ГОТОВ") : "...")}{(p.Bot ? " [" + L("бот") + "]" : "")}", new Vector2(42, y), 18, Color.White);
            y += 34;
        }
        var map = Maps.All.FirstOrDefault(m => m.Id == lobby.MapId);
        if (map != null) _season = map.Season;
        var seasons = Enum.GetValues<ArenaSeason>();
        for (int i = 0; i < seasons.Length; i++)
        {
            var r = LobbySeason(i); Raylib.DrawRectangleRec(r, seasons[i] == _season ? new Color(61, 126, 119) : new Color(42, 53, 70));
            string label = L(Maps.All.First(m => m.Season == seasons[i]).SeasonLabel);
            float size = Math.Min(12, 12 * (r.Width - 12) / Math.Max(1, font.Measure(label, 12).X));
            font.Draw(label, new Vector2(r.X + 6, r.Y + 8), size, Color.White);
        }
        var seasonMaps = SeasonMaps();
        for (int i = 0; i < seasonMaps.Length; i++)
        {
            var r = LobbyMap(i); var item = seasonMaps[i];
            Raylib.DrawRectangleRec(r, item.Id == lobby.MapId ? new Color(61, 126, 119) : new Color(35, 45, 59));
            string label = item.Tag + " " + item.Name;
            float size = Math.Min(11, 11 * (r.Width - 10) / Math.Max(1, font.Measure(label, 11).X));
            font.Draw(label, new Vector2(r.X + 5, r.Y + 8), size, Color.White);
        }
        string mapName = map?.Name ?? lobby.MapId;
        font.Draw(L("Карта: ") + mapName, new Vector2(795, 295), 18, Color.White);
        if (map != null) font.Draw(L(map.SeasonLabel), new Vector2(795, 320), 14, Color.LightGray);
        if (_host != null) { Button(font, PrevMapButton, "<"); Button(font, NextMapButton, ">"); }
        font.Draw(lobby.FunnyLanguage ? L("Язык комнаты: гибрид") : L("Язык комнаты: русский"), new Vector2(795, 390), 15, Color.LightGray);
        var local = lobby.Players.FirstOrDefault(p => p.Id == localId);
        Button(font, ReadyButton, local?.Ready == true ? L("Не готов") : L("Готов"), local?.Ready == true);
        if (_host != null)
        {
            Button(font, RoomLanguageButton, L(lobby.FunnyLanguage ? "Язык комнаты: гибрид [переключить]" : "Язык комнаты: русский [переключить]"));
            Button(font, BotButton, L("Добавить бота"));
            Button(font, ModeButton, lobby.Mode == MatchMode.Teams ? L("Режим: команды") : L("Режим: каждый сам за себя"));
            Button(font, StartButton, L("Начать матч"), true);
            if (_host.Notice.Length > 0) font.Draw(_host.Notice, new Vector2(42, 706), 16, Color.Red);
        }
        else font.Draw(_client?.Status ?? "", new Vector2(795, 485), 16, Color.LightGray);
        font.Draw(L("Стрелки — персонаж. Esc — выйти."), new Vector2(42, 735), 15, Color.LightGray);
    }
    private static void UpdateClientBattle(float dt)
    {
        _client!.Pump();
        if (_client.Lobby != null) Loc.SetFunnyLanguage(_client.Lobby.FunnyLanguage);
        _client.Interpolator.Update(dt);
        bool chatActive = UpdateChat();
        if (!chatActive && Raylib.IsKeyPressed(KeyboardKey.Escape)) { LeaveSession(); return; }
        var snapshot = _client.Interpolator.Sample();
        if (snapshot != null && snapshot.Round != _clientRound)
        {
            _clientRound = snapshot.Round; _clientCameraReady = false; Juice.Clear(); Feed.Clear();
            _secondary = _ability = _ultimate = _taunt = false;
        }
        var local = snapshot?.Scores.FirstOrDefault(p => p.Id == _client.PlayerId);
        var player = snapshot?.Fighters.FirstOrDefault(f => f.Id == local?.FighterId);
        if (player != null && _remoteMap != null)
        {
            if (!_clientCameraReady) { Camera.Reset(player.Position, _remoteMap); _clientCameraReady = true; }
            UpdateCameraInput(!chatActive && snapshot?.Finished != true, player.Position, _remoteMap);
        }
        else SetBattleCursor(false);
        if (snapshot?.Finished == true && !chatActive && Click(RematchButton)) _client.RequestRematch();
        if (!chatActive && player != null && snapshot?.Finished != true)
        {
            _secondary |= Raylib.IsMouseButtonPressed(MouseButton.Right);
            _ability |= Raylib.IsKeyPressed(KeyboardKey.E);
            _ultimate |= Raylib.IsKeyPressed(KeyboardKey.Q);
            _taunt |= Raylib.IsKeyPressed(KeyboardKey.T);
        }
        else _secondary = _ability = _ultimate = _taunt = false;
        _clientSendTimer += dt;
        if (_clientSendTimer >= 1f / 20)
        {
            _clientSendTimer = 0;
            bool playing = !chatActive && player != null && _remoteMap != null && snapshot?.Finished != true;
            Vector2 aim = _remoteMap != null ? Camera.Aim(_remoteMap) : Vector2.Zero;
            _client.Input(new FighterInput(playing ? BattleMove() : Vector2.Zero, aim,
                playing && Raylib.IsMouseButtonDown(MouseButton.Left), _secondary, _ability, _ultimate, _taunt));
            _secondary = _ability = _ultimate = _taunt = false;
        }
        if (snapshot != null) { Feed.RemoveAll(e => e.Until < snapshot.Time); Juice.Update(dt, SnapshotVisuals(snapshot)); }
    }
    private static bool _clientCameraReady;
    private static int _clientRound;
    private static void DrawBattleScene(CyrillicFont font, ArenaDefinition map, ArenaRuntime runtime, MatchSnapshot snapshot, FighterState self)
    {
        Raylib.DrawRectangleGradientV(0, 0, Width, 700, new Color(74, 132, 199), new Color(220, 218, 185));
        Raylib.DrawCircle(920, 95, 46, new Color(255, 238, 190, 100));
        Raylib.DrawCircle(920, 95, 27, new Color(255, 243, 206, 210));
        Camera3D camera = Battle3D.Camera(Camera, Juice.ShakeOffset);
        Raylib.BeginMode3D(camera);
        ArenaRenderer3D.Draw(map, runtime, snapshot, snapshot.Time, camera);
        Juice.DrawWorld3D();
        Raylib.EndMode3D();
        Battle3D.DrawLabels(font, snapshot, camera, map, self.Id);
        Juice.DrawOverlay3D(font, SnapshotVisuals(snapshot), L, camera);
        if (self.Blind) { Raylib.DrawRectangle(0, 0, Width, 700, new Color(13, 16, 25, 205)); font.Draw(L("Обзор ограничен!"), new Vector2(460, 300), 30, Color.White); }
        Battle3D.DrawReticle();
        Hud.DrawFeed(font, Feed.Select(m => m.Text));
        Hud.Draw(font, self, L); Hud.DrawMinimap(map, snapshot.Fighters, self);
    }
    private static void DrawClientBattle(CyrillicFont font)
    {
        var snapshot = _client?.Interpolator.Sample(); var lobby = _client?.Lobby;
        if (snapshot == null || lobby == null || _remoteMap == null || _remoteRuntime == null)
        { font.Draw(L("Ожидание снимка мира..."), new Vector2(400, 330), 22, Color.White); return; }
        _remoteRuntime.ApplyPickupState(snapshot.PickupsAvailable, snapshot.Time);
        var local = snapshot.Scores.FirstOrDefault(p => p.Id == _client!.PlayerId);
        var self = snapshot.Fighters.FirstOrDefault(f => f.Id == local?.FighterId);
        if (self == null) { font.Draw(L("Ожидание игрока..."), new Vector2(400, 330), 22, Color.White); return; }
        DrawBattleScene(font, _remoteMap, _remoteRuntime, snapshot, self);
        if (snapshot.Finished) DrawRoundEnd(font, snapshot.WinnerTeam, self.Team, lobby.Players);
        if (!_client!.Connected) font.Draw(_client.Status, new Vector2(300, 290), 20, Color.Red);
        DrawBattleOverlay(font, snapshot.Scores);
    }
    private static bool UpdateChat()
    {
        if (!_chatOpen)
        {
            if (!Raylib.IsKeyPressed(KeyboardKey.Enter)) return false;
            _chatOpen = true; _chatDraft = ""; return true;
        }
        if (Raylib.IsKeyPressed(KeyboardKey.Escape)) { _chatOpen = false; _chatDraft = ""; return true; }
        if (Raylib.IsKeyPressed(KeyboardKey.Enter))
        {
            if (_host != null) _host.SendChat(_chatDraft);
            else if (_client != null) _client.Chat(_chatDraft);
            else if (!string.IsNullOrWhiteSpace(_chatDraft)) OnChat(new ChatLine(_player?.Name ?? "Игрок", Loc.TranslateText(_chatDraft)));
            _chatOpen = false; _chatDraft = ""; return true;
        }
        _chatDraft = ReadTyped(_chatDraft, Protocol.MaxChat);
        return true;
    }
    private static readonly Rectangle RematchButton = new(450, 410, 300, 50);
    private static IEnumerable<VisualFighter> WorldVisuals(World world) => world.Fighters.Select(f => new VisualFighter(f.Id, f.Position, f.CharacterId, f.IsAlive));
    private static IEnumerable<VisualFighter> SnapshotVisuals(MatchSnapshot snapshot) => snapshot.Fighters.Select(f => new VisualFighter(f.Id, f.Position, f.CharacterId, f.Alive));
    private static void OnDamage(DamageEvent e) { Juice.Damage(e); _audio?.Hit(); }
    private static void OnAbility(AbilityEvent e) { Juice.Ability(e); if (e.Slot == AbilitySlot.Ultimate) _audio?.Ultimate(); }
    private static void OnTaunt(TauntEvent e) => Juice.Taunt(e);
    private static void ResetHostRound()
    {
        _world = _host!.World; _player = _host.LocalFighter;
        Camera.Reset(_player!.Position, _world!.Arena!); _accumulator = 0;
        _secondary = _ability = _ultimate = _taunt = false; Feed.Clear(); Juice.Clear();
    }
    private static void DrawRoundEnd(CyrillicFont font, int winner, int localTeam, LobbyPlayer[] players)
    {
        Raylib.DrawRectangle(365, 235, 470, 250, new Color(13, 23, 33, 235));
        Raylib.DrawRectangleLinesEx(new Rectangle(365, 235, 470, 250), 2, Color.SkyBlue);
        font.Draw(L(winner < 0 ? "Ничья!" : winner == localTeam ? "Победа!" : "Поражение"), new Vector2(460, 260), 32, Color.White);
        if (_host != null)
        {
            int requested = players.Count(p => !p.Bot && p.Id != _host.LocalPlayerId && p.WantsRematch);
            int others = players.Count(p => !p.Bot && p.Id != _host.LocalPlayerId);
            font.Draw(L("Запросы игроков: ") + $"{requested}/{others}", new Vector2(415, 320), 17, Color.LightGray);
            font.Draw(L(_host.Notice.Length > 0 ? _host.Notice : "Хост решает, когда начать"), new Vector2(415, 350), 16, Color.LightGray);
        }
        else if (_client != null)
        {
            bool requested = players.Any(p => p.Id == _client.PlayerId && p.WantsRematch);
            font.Draw(L(requested ? "Запрос отправлен. Ждём хоста." : "Запросите реванш у хоста."), new Vector2(405, 330), 17, Color.LightGray);
        }
        Button(font, RematchButton, L(_client != null ? "Попросить реванш" : "Реванш"), true);
        font.Draw(L("Esc — выход"), new Vector2(515, 465), 14, Color.LightGray);
    }
    private static void OnChat(ChatLine line)
    {
        _chat.Add(line); if (_chat.Count > 50) _chat.RemoveAt(0);
    }
    private static void OnRemoteKill(KillEvent kill)
    {
        float time = _host?.World?.Time ?? _client?.Interpolator.Latest?.Time ?? 0;
        var room = _host?.Lobby ?? _client?.Lobby;
        if (room != null) Loc.SetFunnyLanguage(room.FunnyLanguage);
        Feed.Add((Loc.FormatKillFeed(kill.Killer, kill.Victim), time + 5));
    }
    private static void RecordTrainingKill(KillEvent e)
    {
        if (_trainingScores.TryGetValue(e.KillerId, out var killer) && e.VictimId != 0 && e.KillerId != e.VictimId)
            _trainingScores[e.KillerId] = (killer.Name, killer.Kills + 1, killer.Deaths);
        if (_trainingScores.TryGetValue(e.VictimId, out var victim))
            _trainingScores[e.VictimId] = (victim.Name, victim.Kills, victim.Deaths + 1);
    }
    private static LobbyPlayer[] TrainingScores() => _trainingScores.Select(kv => new LobbyPlayer(kv.Key, kv.Value.Name, "", true, false, kv.Key, kv.Key, kv.Value.Kills, kv.Value.Deaths)).ToArray();
    private static void DrawBattleOverlay(CyrillicFont font, LobbyPlayer[] scores)
    {
        int y = 480;
        foreach (var line in _chat.TakeLast(5))
        {
            Raylib.DrawRectangle(10, y - 2, 550, 22, new Color(0, 0, 0, 145));
            font.Draw(line.Sender + ": " + line.Text, new Vector2(16, y), 15, Color.White); y += 24;
        }
        if (_chatOpen)
        {
            Raylib.DrawRectangle(10, 630, 750, 42, new Color(0, 0, 0, 200));
            font.Draw("> " + _chatDraft + "_", new Vector2(18, 641), 18, Color.White);
        }
        if (Raylib.IsKeyDown(KeyboardKey.Tab))
        {
            Raylib.DrawRectangle(340, 130, 520, 420, new Color(12, 18, 29, 230));
            font.Draw(L("Таблица: убийства / смерти"), new Vector2(370, 155), 22, Color.White);
            int row = 200;
            foreach (var p in scores.OrderByDescending(p => p.Kills).ThenBy(p => p.Deaths))
            {
                font.Draw($"{p.Name}    {p.Kills} / {p.Deaths}", new Vector2(380, row), 19, Color.White); row += 35;
            }
        }
    }
    private static void CloseSessions() { _host?.Dispose(); _client?.Dispose(); _host = null; _client = null; }
    private static void LeaveSession()
    {
        bool networked = _host != null || _client != null;
        SetBattleCursor(false);
        CloseSessions(); if (networked) Loc.Mode = _menuLanguage; _world = null; _player = null; _remoteMap = null; _remoteRuntime = null;
        _clientCameraReady = false; _clientRound = 0; Juice.Clear(); _chatOpen = false; _chatDraft = ""; _chat.Clear(); Feed.Clear(); _view = View.ModeSelect;
    }
}
