using System.Diagnostics.CodeAnalysis;

namespace Starlight.Game.Progression;

public sealed class GachaService(GachaConfig config, GachaCatalog catalog)
{
    private const uint DefaultEndTime = 1924992000;

    private readonly Lock _gate = new();
    private Dictionary<uint, GachaBanner>? _byScheduleId;
    private GachaBanner[] _banners = [];

    public GachaConfig Config => config;

    public IReadOnlyList<GachaBanner> Banners
    {
        get
        {
            Build();
            return _banners;
        }
    }

    public bool TryGet(uint scheduleId, [NotNullWhen(true)] out GachaBanner? banner)
    {
        Build();
        return _byScheduleId!.TryGetValue(scheduleId, out banner);
    }

    private void Build()
    {
        if (_byScheduleId is not null)
            return;

        lock (_gate)
        {
            if (_byScheduleId is not null)
                return;

            var sources = config.Banners.Count > 0 ? config.Banners : GachaDefaults.Banners();

            _banners = [
                .. sources
                    .Where(source => !source.Disabled)
                    .Select(Resolve)
                    .OfType<GachaBanner>()
                    .DistinctBy(banner => banner.ScheduleId)
                    .OrderByDescending(banner => banner.SortId)
            ];

            _byScheduleId = _banners.ToDictionary(banner => banner.ScheduleId);
        }
    }

    private GachaBanner? Resolve(GachaBannerConfig source)
    {
        if (source.ScheduleId == 0 || source.GachaType == 0 || source.PrefabPath.Length == 0)
            return null;

        var type = source.GachaType;

        var fallback3 = Pool(source.FallbackItems3, rarity: 3, GachaDefaults.ThreeStarWeapons);
        var fallback4Pool1 = Pool(source.FallbackItems4Pool1, rarity: 4, GachaDefaults.FourStarCharacters);
        var fallback4Pool2 = Pool(source.FallbackItems4Pool2, rarity: 4, GachaDefaults.FourStarWeapons);
        var fallback5Pool1 = Pool(source.FallbackItems5Pool1, rarity: 5, GachaDefaults.FiveStarPool1(type));
        var fallback5Pool2 = Pool(source.FallbackItems5Pool2, rarity: 5, GachaDefaults.FiveStarPool2(type));
        var rateUp5 = catalog.Filter(source.RateUpItems5, rarity: 5);

        if (fallback3.Count == 0
            || (fallback4Pool1.Count == 0 && fallback4Pool2.Count == 0)
            || (fallback5Pool1.Count == 0 && fallback5Pool2.Count == 0 && rateUp5.Count == 0))
            return null;

        var costItemId = source.CostItemId != 0 ? source.CostItemId : GachaDefaults.CostItem(type);
        var eventChance = GachaDefaults.EventChance(type);

        var wishMaxProgress = source.WishMaxProgress != 0 ?
            source.WishMaxProgress :
            GachaDefaults.HasEpitomized(type) ? 1u : 0u;

        return new GachaBanner {
            ScheduleId = source.ScheduleId,
            GachaType = type,
            PityGroup = GachaDefaults.PityGroup(type),
            SortId = source.SortId,
            TitlePath = source.TitlePath,
            PrefabPath = source.PrefabPath,
            PreviewPrefabPath = source.PreviewPrefabPath.Length > 0 ?
                source.PreviewPrefabPath :
                $"UI_Tab_{source.PrefabPath}",
            CostItemId = costItemId,
            CostItemAmount = Math.Max(source.CostItemAmount, val2: 1u),
            CostItemId10 = source.CostItemId10 != 0 ? source.CostItemId10 : costItemId,
            CostItemAmount10 = Math.Max(source.CostItemAmount10, val2: 1u),
            BeginTime = (uint)Math.Max(source.BeginTime, val2: 0),
            EndTime = source.EndTime > 0 ? (uint)source.EndTime : DefaultEndTime,
            GachaTimesLimit = source.GachaTimesLimit,
            WishMaxProgress = wishMaxProgress,
            EventChance4 = source.EventChance4 >= 0 ? source.EventChance4 : eventChance,
            EventChance5 = source.EventChance5 >= 0 ? source.EventChance5 : eventChance,
            RateUpItems4 = catalog.Filter(source.RateUpItems4, rarity: 4),
            RateUpItems5 = rateUp5,
            FallbackItems3 = fallback3,
            FallbackItems4Pool1 = fallback4Pool1,
            FallbackItems4Pool2 = fallback4Pool2,
            FallbackItems5Pool1 = fallback5Pool1,
            FallbackItems5Pool2 = fallback5Pool2,
            Weights4 = Curve(source.Weights4, GachaDefaults.Weights4(type)),
            Weights5 = Curve(source.Weights5, GachaDefaults.Weights5(type)),
            PoolBalanceWeights4 = Curve(source.PoolBalanceWeights4, GachaDefaults.PoolBalanceWeights4()),
            PoolBalanceWeights5 = Curve(source.PoolBalanceWeights5, GachaDefaults.PoolBalanceWeights5()),
            CapturingRadiance = source.CapturingRadiance.Count > 0 ?
                source.CapturingRadiance :
                GachaDefaults.CapturingRadiance(type)
        };
    }

    private IReadOnlyList<uint> Pool(List<uint> configured, uint rarity, IReadOnlyList<uint> fallback)
        => catalog.Filter(configured.Count > 0 ? configured : fallback, rarity);

    private static GachaCurve Curve(List<List<int>> configured, int[][] fallback)
    {
        var points = configured.Count > 0 ?
            configured.Where(point => point.Count >= 2).Select(point => (Pity: (uint)Math.Max(point[0], val2: 0), Weight: point[1])) :
            fallback.Select(point => (Pity: (uint)point[0], Weight: point[1]));

        var curve = new GachaCurve(points);

        return curve.IsEmpty ? new GachaCurve(fallback.Select(point => (Pity: (uint)point[0], Weight: point[1]))) : curve;
    }
}
