namespace Starlight.Game.Progression;

public sealed class GachaBanner
{
    public required uint ScheduleId { get; init; }
    public required uint GachaType { get; init; }
    public required uint PityGroup { get; init; }
    public required uint SortId { get; init; }
    public required string TitlePath { get; init; }
    public required string PrefabPath { get; init; }
    public required string PreviewPrefabPath { get; init; }
    public required uint CostItemId { get; init; }
    public required uint CostItemAmount { get; init; }
    public required uint CostItemId10 { get; init; }
    public required uint CostItemAmount10 { get; init; }
    public required uint BeginTime { get; init; }
    public required uint EndTime { get; init; }
    public required uint GachaTimesLimit { get; init; }
    public required uint WishMaxProgress { get; init; }
    public required int EventChance4 { get; init; }
    public required int EventChance5 { get; init; }
    public required IReadOnlyList<uint> RateUpItems4 { get; init; }
    public required IReadOnlyList<uint> RateUpItems5 { get; init; }
    public required IReadOnlyList<uint> FallbackItems3 { get; init; }
    public required IReadOnlyList<uint> FallbackItems4Pool1 { get; init; }
    public required IReadOnlyList<uint> FallbackItems4Pool2 { get; init; }
    public required IReadOnlyList<uint> FallbackItems5Pool1 { get; init; }
    public required IReadOnlyList<uint> FallbackItems5Pool2 { get; init; }
    public required GachaCurve Weights4 { get; init; }
    public required GachaCurve Weights5 { get; init; }
    public required GachaCurve PoolBalanceWeights4 { get; init; }
    public required GachaCurve PoolBalanceWeights5 { get; init; }
    public required IReadOnlyList<int> CapturingRadiance { get; init; }

    public bool HasEpitomized => WishMaxProgress != 0;

    public int RadianceCounterMax => CapturingRadiance.Count == 0 ? 0 : CapturingRadiance.Count - 1;

    public uint CostItemFor(uint times) => times == 10 ? CostItemId10 : CostItemId;

    public uint CostFor(uint times) => times == 10 ? CostItemAmount10 : CostItemAmount * times;

    public int WeightFor(uint rarity, uint pity)
        => rarity == 4 ? Weights4.At(pity) : Weights5.At(pity);

    public int PoolBalanceWeightFor(uint rarity, uint pity)
        => rarity == 4 ? PoolBalanceWeights4.At(pity) : PoolBalanceWeights5.At(pity);

    public int EventChanceFor(uint rarity) => rarity == 4 ? EventChance4 : EventChance5;

    public int RadianceChanceAt(uint counter)
    {
        if (CapturingRadiance.Count == 0)
            return 0;

        return CapturingRadiance[(int)Math.Min(counter, (uint)CapturingRadiance.Count - 1)];
    }

    public IReadOnlyList<uint> RateUpFor(uint rarity) => rarity == 4 ? RateUpItems4 : RateUpItems5;

    public IReadOnlyList<uint> FallbackPool1For(uint rarity)
        => rarity == 4 ? FallbackItems4Pool1 : FallbackItems5Pool1;

    public IReadOnlyList<uint> FallbackPool2For(uint rarity)
        => rarity == 4 ? FallbackItems4Pool2 : FallbackItems5Pool2;
}

public sealed class GachaCurve
{
    private readonly (uint Pity, int Weight)[] _points;

    public GachaCurve(IEnumerable<(uint Pity, int Weight)> points)
    {
        _points = [.. points.OrderBy(point => point.Pity)];
    }

    public bool IsEmpty => _points.Length == 0;

    public int At(uint pity)
    {
        if (_points.Length == 0)
            return 0;

        if (pity <= _points[0].Pity)
            return _points[0].Weight;

        var last = _points[^1];

        if (pity >= last.Pity)
            return last.Weight;

        for (var index = 0; index < _points.Length - 1; index++)
        {
            var next = _points[index + 1];

            if (pity > next.Pity)
                continue;

            if (pity == next.Pity)
                return next.Weight;

            var current = _points[index];
            var travelled = (int)(pity - current.Pity);
            var span = (int)(next.Pity - current.Pity);

            return current.Weight + (travelled * (next.Weight - current.Weight) / span);
        }

        return last.Weight;
    }
}
