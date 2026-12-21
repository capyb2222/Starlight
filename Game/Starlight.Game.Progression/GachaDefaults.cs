namespace Starlight.Game.Progression;

public static class GachaDefaults
{
    public const uint BeginnerType = 100;
    public const uint StandardType = 200;
    public const uint CharacterType = 301;
    public const uint WeaponType = 302;
    public const uint SecondCharacterType = 400;
    public const uint ChronicledType = 500;

    public static readonly uint[] FiveStarCharacters = [1003, 1016, 1035, 1041, 1042, 1069, 1079];

    public static readonly uint[] FiveStarWeapons = [
        11501, 11502, 12501, 12502, 13502, 13505, 14501, 14502, 15501, 15502
    ];

    public static readonly uint[] FourStarCharacters = [
        1006, 1014, 1015, 1020, 1021, 1023, 1024, 1025, 1027, 1031, 1032, 1034, 1036, 1039, 1043,
        1044, 1045, 1048, 1050, 1053, 1055, 1056, 1059, 1061, 1064, 1065, 1067, 1068, 1072, 1074,
        1076, 1077, 1080, 1081, 1083, 1085, 1088, 1090, 1092, 1097, 4100, 4105, 4108, 4110, 4113,
        4115, 4121
    ];

    public static readonly uint[] FourStarWeapons = [
        11401, 11402, 11403, 11405, 12401, 12402, 12403, 12405, 13401, 13407, 14401, 14402, 14403,
        14409, 15401, 15402, 15403, 15405
    ];

    public static readonly uint[] ThreeStarWeapons = [
        11301, 11302, 11306, 12301, 12302, 12305, 13303, 14301, 14302, 14304, 15301, 15302, 15304
    ];

    private static readonly int[][] Weights4Standard = [[1, 510], [8, 510], [10, 10000]];
    private static readonly int[][] Weights4Weapon = [[1, 600], [7, 600], [8, 6600], [10, 12600]];
    private static readonly int[][] Weights5Standard = [[1, 75], [73, 150], [90, 10000]];
    private static readonly int[][] Weights5Character = [[1, 80], [73, 80], [90, 10000]];
    private static readonly int[][] Weights5Weapon = [[1, 100], [62, 100], [73, 7800], [80, 10000]];
    private static readonly int[][] PoolBalance4 = [[1, 255], [17, 255], [21, 10455]];
    private static readonly int[][] PoolBalance5 = [[1, 30], [147, 150], [181, 10230]];

    private static readonly int[] RadianceLadder = [0, 0, 50, 100];

    public static uint PityGroup(uint gachaType)
        => gachaType == SecondCharacterType ? CharacterType : gachaType;

    public static bool HasEpitomized(uint gachaType)
        => gachaType is WeaponType or ChronicledType;

    public static uint CostItem(uint gachaType)
        => gachaType is BeginnerType or StandardType ?
            GachaCatalog.AcquaintFateItemId :
            GachaCatalog.IntertwinedFateItemId;

    public static int[][] Weights4(uint gachaType)
        => gachaType is WeaponType or ChronicledType ? Weights4Weapon : Weights4Standard;

    public static int[][] Weights5(uint gachaType) => gachaType switch {
        WeaponType or ChronicledType => Weights5Weapon,
        CharacterType or SecondCharacterType => Weights5Character,
        _ => Weights5Standard
    };

    public static int[][] PoolBalanceWeights4() => PoolBalance4;

    public static int[][] PoolBalanceWeights5() => PoolBalance5;

    public static int EventChance(uint gachaType)
        => gachaType == WeaponType ? 75 : 50;

    public static int[] CapturingRadiance(uint gachaType)
        => gachaType is CharacterType or SecondCharacterType ? RadianceLadder : [];

    public static uint[] FiveStarPool1(uint gachaType)
        => gachaType is WeaponType or ChronicledType ? [] : FiveStarCharacters;

    public static uint[] FiveStarPool2(uint gachaType)
        => gachaType is CharacterType or SecondCharacterType ? [] : FiveStarWeapons;

    public static List<GachaBannerConfig> Banners() => [
        new() {
            Comment = "Novice Wishes",
            GachaType = BeginnerType,
            ScheduleId = 803,
            SortId = 9999,
            PrefabPath = "GachaShowPanel_A016",
            TitlePath = "UI_GACHA_SHOW_PANEL_A016_TITLE",
            CostItemAmount10 = 8,
            GachaTimesLimit = 20,
            RateUpItems4 = [1034]
        },
        new() {
            Comment = "Wanderlust Invocation",
            GachaType = StandardType,
            ScheduleId = 3603,
            SortId = 1000,
            PrefabPath = "GachaShowPanel_A022",
            TitlePath = "UI_GACHA_SHOW_PANEL_A022_TITLE"
        },
        new() {
            Comment = "Character Event Wish",
            GachaType = CharacterType,
            ScheduleId = 4294,
            SortId = 10005,
            PrefabPath = "GachaShowPanel_A319",
            TitlePath = "UI_GACHA_SHOW_PANEL_A0253_TITLE",
            RateUpItems5 = [4149],
            RateUpItems4 = [1074, 1043, 4148]
        },
        new() {
            Comment = "Character Event Wish-2",
            GachaType = SecondCharacterType,
            ScheduleId = 4295,
            SortId = 10004,
            PrefabPath = "GachaShowPanel_A320",
            TitlePath = "UI_GACHA_SHOW_PANEL_A0254_TITLE",
            RateUpItems5 = [4147],
            RateUpItems4 = [1074, 1043, 4148]
        },
        new() {
            Comment = "Epitome Invocation",
            GachaType = WeaponType,
            ScheduleId = 4296,
            SortId = 10003,
            PrefabPath = "GachaShowPanel_A321",
            TitlePath = "UI_GACHA_SHOW_PANEL_A021_TITLE",
            RateUpItems5 = [12517, 15517],
            RateUpItems4 = [11430, 12403, 13407, 14402, 15403]
        }
    ];
}
