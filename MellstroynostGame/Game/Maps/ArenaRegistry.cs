namespace MellstroynostGame.Game.Maps;

public sealed class ArenaRegistry
{
    private readonly Dictionary<string, ArenaDefinition> _maps = new(StringComparer.OrdinalIgnoreCase);
    public IEnumerable<ArenaDefinition> All => _maps.Values;
    public void Register(ArenaDefinition map)
    {
        ArgumentNullException.ThrowIfNull(map);
        if (string.IsNullOrWhiteSpace(map.Id) || map.Width <= 0 || map.Height <= 0 || map.Spawns.Count == 0 || !_maps.TryAdd(map.Id, map))
            throw new ArgumentException("Map ID must be unique; dimensions and spawn list must be valid.", nameof(map));
    }
    public ArenaDefinition Get(string id) => _maps.TryGetValue(id, out var map) ? map : throw new KeyNotFoundException(id);

    private static ArenaPalette P(uint ground, uint grid, uint wall, uint accent) => new(C(ground), C(grid), C(wall), C(accent));
    private static Rgb C(uint rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
    private static ArenaBuilder Base(string id, string name, ArenaSeason season, ArenaPalette palette, string feature, bool small = false)
    {
        var b = new ArenaBuilder(id, name, season, palette, feature, small ? 1000 : 1800, small ? 700 : 1100);
        return b.Spawn(.10f, .50f).Spawn(.90f, .20f).Spawn(.90f, .80f).Spawn(.65f, .08f).Spawn(.65f, .92f);
    }
    public static ArenaRegistry CreateDefault()
    {
        var r = new ArenaRegistry();
        void Add(ArenaBuilder b) => r.Register(b.Build());
        const ArenaSeason early = ArenaSeason.Years2022To2024, s25 = ArenaSeason.Year2025,
            s26 = ArenaSeason.Year2026, nc = ArenaSeason.NonCanon;

        Add(Base("temshchiki", "Темщики", early, P(0x363339, 0x4b4448, 0x6a5c5d, 0xe4c55a), "Пачки денег ускоряют")
            .Wall(.23f,.16f,.18f,.055f,"офис").Wall(.23f,.16f,.035f,.21f,"офис").Wall(.62f,.59f,.22f,.055f,"переулок").Wall(.80f,.38f,.035f,.25f)
            .Decor(DecorationKind.Office,.3f,.3f).Decor(DecorationKind.Office,.73f,.73f)
            .Hazard(HazardKind.Money,.38f,.48f,35).Hazard(HazardKind.Money,.70f,.30f,35).Hazard(HazardKind.Money,.50f,.78f,35));
        Add(Base("army", "Армия", early, P(0x474b36, 0x5d6149, 0x817865, 0xcfab68), "Колючая проволока наносит урон")
            .Wall(.20f,.20f,.23f,.06f,"казарма").Wall(.58f,.68f,.23f,.06f,"казарма").Wall(.43f,.40f,.03f,.20f,"окоп")
            .Decor(DecorationKind.Barracks,.28f,.32f).Decor(DecorationKind.Barracks,.70f,.58f)
            .Hazard(HazardKind.BarbedWire,.48f,.30f,65).Hazard(HazardKind.BarbedWire,.53f,.70f,65));
        Add(Base("dorm", "Общага", s25, P(0x5b4e44, 0x756357, 0xa59583, 0xefaa60), "Плиты обжигают")
            .Wall(.22f,.12f,.035f,.52f,"коридор").Wall(.42f,.35f,.035f,.53f,"коридор").Wall(.62f,.12f,.035f,.52f,"комната").Wall(.79f,.38f,.035f,.42f,"комната")
            .Decor(DecorationKind.Cockroach,.34f,.3f).Decor(DecorationKind.Cockroach,.72f,.70f)
            .Hazard(HazardKind.HotPlate,.34f,.68f,55).Hazard(HazardKind.HotPlate,.72f,.26f,55));
        Add(Base("murino", "Мурино", s25, P(0x40454b, 0x515860, 0x7d848a, 0xa8cbd2), "Туман по краям ослепляет")
            .Wall(.22f,.22f,.12f,.19f,"человейник").Wall(.58f,.17f,.14f,.16f,"человейник").Wall(.42f,.60f,.15f,.18f,"человейник")
            .Decor(DecorationKind.Apartment,.28f,.48f,40).Decor(DecorationKind.Apartment,.72f,.52f,40)
            .Hazard(HazardKind.EdgeFog,.5f,.5f,110));
        Add(Base("milk", "Село Молочное", s25, P(0x4d5942, 0x667054, 0x806650, 0xd6d3a3), "Коконы замедляют всех, кроме Паучностей")
            .Wall(.22f,.20f,.14f,.12f,"изба").Wall(.65f,.63f,.15f,.13f,"изба").Wall(.47f,.30f,.04f,.18f,"поле")
            .Decor(DecorationKind.Hut,.31f,.42f).Decor(DecorationKind.Hut,.72f,.52f)
            .Hazard(HazardKind.Web,.40f,.55f,70).Hazard(HazardKind.Web,.62f,.40f,70).Hazard(HazardKind.Web,.50f,.82f,65));
        Add(Base("mytishchi", "Мытищи", s25, P(0x70a8aa, 0x9cc7bf, 0x77b6ca, 0xf5e7a1), "Мыльные лужи вызывают скольжение")
            .Wall(.23f,.22f,.12f,.08f,"павильон").Wall(.65f,.70f,.13f,.08f,"павильон").Wall(.47f,.45f,.06f,.10f,"статуя")
            .Decor(DecorationKind.Statue,.50f,.50f,48).Decor(DecorationKind.Statue,.25f,.72f,22)
            .Hazard(HazardKind.Soap,.36f,.58f,85).Hazard(HazardKind.Soap,.68f,.32f,85));
        Add(Base("eldzheevka", "Элджеевка", s25, P(0x18182c, 0x343055, 0x654984, 0xf0eaff), "Белые неоновые импульсы ускоряют")
            .Wall(.25f,.22f,.16f,.04f,"неон").Wall(.59f,.70f,.16f,.04f,"неон").Wall(.48f,.35f,.04f,.27f,"неон")
            .Decor(DecorationKind.NeonLight,.33f,.48f).Decor(DecorationKind.NeonLight,.71f,.45f)
            .Hazard(HazardKind.Neon,.33f,.65f,80).Hazard(HazardKind.Neon,.68f,.30f,80,2));
        Add(Base("banka", "Банька", s25, P(0x725b4b, 0x907769, 0xa07759, 0xf5c49a), "Пар периодически скрывает обзор", true)
            .Wall(.28f,.24f,.17f,.06f,"лавка").Wall(.57f,.70f,.17f,.06f,"лавка").Wall(.48f,.42f,.05f,.12f,"печь")
            .Decor(DecorationKind.Steam,.30f,.65f).Decor(DecorationKind.Steam,.70f,.34f)
            .Hazard(HazardKind.Steam,.33f,.62f,125).Hazard(HazardKind.Steam,.72f,.32f,125,2));
        Add(Base("kotost", "Котость", s25, P(0xb97b86, 0xdb9eaa, 0xb88c68, 0xffd88c), "Когтеточки царапают")
            .Wall(.25f,.20f,.09f,.16f,"коробка").Wall(.62f,.64f,.12f,.12f,"коробка").Wall(.50f,.27f,.035f,.19f,"когтеточка")
            .Decor(DecorationKind.Cat,.32f,.54f).Decor(DecorationKind.Cat,.70f,.40f)
            .Hazard(HazardKind.Claws,.43f,.65f,65).Hazard(HazardKind.Claws,.67f,.32f,65));
        Add(Base("city-village", "Городские против деревенских", s25, P(0x60656c, 0x777b7d, 0x82694d, 0xe3c879), "Асфальт ускоряет, заборы ранят")
            .Wall(.50f,.10f,.02f,.22f,"забор").Wall(.50f,.43f,.02f,.16f,"забор").Wall(.50f,.70f,.02f,.20f,"забор").Wall(.24f,.32f,.10f,.06f,"город")
            .Decor(DecorationKind.Road,.25f,.50f).Decor(DecorationKind.Hut,.75f,.50f)
            .Hazard(HazardKind.Asphalt,.26f,.64f,100).Hazard(HazardKind.Fence,.70f,.35f,70));
        Add(Base("zhrun", "Великий Жрун", s25, P(0x786344, 0x927b57, 0xa58b65, 0xf0cd72), "Еда лечит; центр засасывает")
            .Wall(.20f,.18f,.15f,.06f,"стол").Wall(.65f,.76f,.15f,.06f,"стол").Wall(.23f,.72f,.12f,.06f,"стол")
            .Decor(DecorationKind.Food,.25f,.45f).Decor(DecorationKind.Food,.75f,.55f)
            .Hazard(HazardKind.Heal,.32f,.52f,34).Hazard(HazardKind.Heal,.72f,.48f,34).Hazard(HazardKind.Vortex,.50f,.50f,155));
        Add(Base("zachekushye", "Зачекушье", s26, P(0x343440, 0x494650, 0x5c5359, 0xcf9d66), "Тёмные дворы ухудшают обзор")
            .Wall(.18f,.23f,.14f,.10f,"ларёк").Wall(.63f,.62f,.15f,.10f,"ларёк").Wall(.43f,.35f,.05f,.25f,"двор")
            .Decor(DecorationKind.Kiosk,.28f,.60f).Decor(DecorationKind.Kiosk,.73f,.30f)
            .Hazard(HazardKind.Shadow,.38f,.72f,95).Hazard(HazardKind.Shadow,.70f,.25f,95,2));
        Add(Base("pytalovo", "Пыталово", s26, P(0x463034, 0x68464a, 0x8b5854, 0xff8e77), "Периодически выдвигаются шипы", true)
            .Wall(.24f,.22f,.14f,.06f,"камень").Wall(.62f,.72f,.14f,.06f,"камень").Wall(.48f,.40f,.04f,.20f,"колонна")
            .Decor(DecorationKind.Spike,.34f,.65f).Decor(DecorationKind.Spike,.69f,.30f)
            .Hazard(HazardKind.Spikes,.30f,.60f,80).Hazard(HazardKind.Spikes,.70f,.35f,80,2));
        Add(Base("novgorod", "Верхний Новгород", s26, P(0x60616c, 0x777986, 0xa49a90, 0xc8a574), "Возвышенность усиливает урон")
            .Wall(.20f,.24f,.20f,.06f,"кремль").Wall(.60f,.70f,.20f,.06f,"кремль").Wall(.47f,.26f,.06f,.12f,"башня")
            .Decor(DecorationKind.Kremlin,.31f,.48f).Decor(DecorationKind.Kremlin,.70f,.53f)
            .Hazard(HazardKind.HighGround,.50f,.60f,95));
        Add(Base("moggadan", "МOGGадан", s26, P(0x607887, 0x8399a7, 0xb0c3ca, 0xe5f9ff), "Лёд скользит, зеркала ослепляют")
            .Wall(.22f,.19f,.14f,.07f,"снежный вал").Wall(.64f,.71f,.14f,.07f,"снежный вал").Wall(.48f,.35f,.04f,.20f,"зеркало")
            .Decor(DecorationKind.Snow,.30f,.60f).Decor(DecorationKind.Mirror,.70f,.35f)
            .Hazard(HazardKind.Ice,.35f,.62f,100).Hazard(HazardKind.Mirror,.69f,.32f,85,1));
        Add(Base("bird", "Мама птица в опасности", s26, P(0x8b8d71, 0xa8aa8b, 0x8b745c, 0xf6d994), "Тени предупреждают о падающих объектах")
            .Wall(.20f,.23f,.10f,.07f,"камень").Wall(.72f,.69f,.10f,.07f,"камень").Wall(.30f,.70f,.08f,.06f,"камень")
            .Decor(DecorationKind.Nest,.50f,.50f,75).Decor(DecorationKind.Nest,.23f,.45f,25)
            .Hazard(HazardKind.FallingObject,.50f,.50f,100).Hazard(HazardKind.FallingObject,.70f,.30f,75,2));
        Add(Base("hats", "Шляпы", nc, P(0x635178, 0x7e6791, 0x9f78ad, 0xf2c2df), "Порывы ветра отбрасывают")
            .Wall(.25f,.22f,.14f,.06f,"витрина").Wall(.62f,.70f,.14f,.06f,"витрина").Wall(.48f,.32f,.04f,.22f,"шкаф")
            .Decor(DecorationKind.Hat,.32f,.62f).Decor(DecorationKind.Hat,.70f,.30f)
            .Hazard(HazardKind.Gust,.40f,.58f,105).Hazard(HazardKind.Gust,.68f,.30f,105,2));
        Add(Base("shifts", "Смены", nc, P(0x476463, 0x5d7f7c, 0x8da7a0, 0xf0d979), "Смены чередуют ускорение и замедление")
            .Wall(.23f,.20f,.05f,.22f,"цех").Wall(.70f,.58f,.05f,.22f,"цех").Wall(.42f,.44f,.16f,.05f,"конвейер")
            .Decor(DecorationKind.Clock,.33f,.52f).Decor(DecorationKind.Clock,.69f,.43f)
            .Hazard(HazardKind.Shift,.35f,.70f,90).Hazard(HazardKind.Shift,.68f,.30f,90,2));
        Add(Base("maniacs", "Маньяки", nc, P(0x50343e, 0x69454f, 0x875e62, 0xe68174), "Опасные тёмные пятна ранят")
            .Wall(.20f,.22f,.15f,.08f,"заброшка").Wall(.66f,.70f,.15f,.08f,"заброшка").Wall(.48f,.35f,.05f,.23f,"стена")
            .Decor(DecorationKind.Knife,.32f,.65f).Decor(DecorationKind.Knife,.70f,.32f)
            .Hazard(HazardKind.Mania,.36f,.60f,90).Hazard(HazardKind.Mania,.67f,.35f,90,2));
        Add(Base("dvizhuha", "Движуха", nc, P(0x513a6f, 0x6e508e, 0x9968ad, 0xf8aeef), "Танцпол усиливает скорость и урон")
            .Wall(.24f,.20f,.13f,.06f,"колонка").Wall(.65f,.72f,.13f,.06f,"колонка").Wall(.48f,.36f,.04f,.16f,"сцена")
            .Decor(DecorationKind.Disco,.32f,.62f).Decor(DecorationKind.Disco,.70f,.30f)
            .Hazard(HazardKind.Dance,.36f,.63f,90).Hazard(HazardKind.Dance,.67f,.32f,90,2));
        return r;
    }
}
