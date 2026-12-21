namespace Starlight.Game.Progression;

public readonly record struct GachaPull(uint ItemId, uint Rarity, bool RateUp, bool CapturedRadiance);

public sealed class GachaPity
{
    public uint TotalPulls { get; set; }
    public uint PityFiveStar { get; set; }
    public uint PityFourStar { get; set; }
    public uint FailedFeaturedFiveStar { get; set; }
    public uint FailedFeaturedFourStar { get; set; }
    public uint RadianceCounter { get; set; } = 1;
    public uint PityFiveStarPool1 { get; set; }
    public uint PityFiveStarPool2 { get; set; }
    public uint PityFourStarPool1 { get; set; }
    public uint PityFourStarPool2 { get; set; }

    public void Advance()
    {
        PityFiveStar++;
        PityFourStar++;
        PityFiveStarPool1++;
        PityFiveStarPool2++;
        PityFourStarPool1++;
        PityFourStarPool2++;
    }

    public uint FailedFeatured(uint rarity)
        => rarity == 4 ? FailedFeaturedFourStar : FailedFeaturedFiveStar;

    public void SetFailedFeatured(uint rarity, uint value)
    {
        if (rarity == 4)
            FailedFeaturedFourStar = value;
        else
            FailedFeaturedFiveStar = value;
    }

    public uint PoolPity(uint rarity, int pool) => (rarity, pool) switch {
        (4, 1) => PityFourStarPool1,
        (4, _) => PityFourStarPool2,
        (_, 1) => PityFiveStarPool1,
        _ => PityFiveStarPool2
    };

    public void SetPoolPity(uint rarity, int pool, uint value)
    {
        switch (rarity, pool)
        {
            case (4, 1):
                PityFourStarPool1 = value;
                break;
            case (4, _):
                PityFourStarPool2 = value;
                break;
            case (_, 1):
                PityFiveStarPool1 = value;
                break;
            default:
                PityFiveStarPool2 = value;
                break;
        }
    }

    public void ResolveFeatured(bool won, bool captured, int max)
    {
        if (captured)
            RadianceCounter = 1;
        else if (won)
            RadianceCounter = RadianceCounter == 1 ? 0u : 1u;
        else
            RadianceCounter = Math.Min(RadianceCounter + 1, (uint)Math.Max(max, 0));
    }
}

public sealed class GachaWish
{
    public uint ItemId { get; set; }
    public uint Progress { get; set; }
}

public static class GachaRoller
{
    private const int Denominator = 10000;

    public static GachaPull Roll(GachaBanner banner, GachaPity pity, GachaWish? wish, Random random)
    {
        pity.Advance();

        ReadOnlySpan<int> weights = [
            banner.WeightFor(5, pity.PityFiveStar),
            banner.WeightFor(4, pity.PityFourStar),
            Denominator
        ];

        switch (5 - DrawRoulette(weights, Denominator, random))
        {
            case 5:
                pity.PityFiveStar = 0;
                return RollRare(banner, pity, wish, 5, random);
            case 4:
                pity.PityFourStar = 0;
                return RollRare(banner, pity, wish, 4, random);
            default:
                return new GachaPull(Pick(banner.FallbackItems3, random), 3, RateUp: false, CapturedRadiance: false);
        }
    }

    private static GachaPull RollRare(GachaBanner banner, GachaPity pity, GachaWish? wish, uint rarity, Random random)
    {
        var featured = banner.RateUpFor(rarity);
        var wishItemId = rarity == 5 && banner.HasEpitomized && wish is not null ? wish.ItemId : 0;
        var pityFeatured = pity.FailedFeatured(rarity) >= 1;
        var rollFeatured = random.Next(1, 101) <= banner.EventChanceFor(rarity);
        var capturedRadiance = false;

        if (rarity == 5 && !pityFeatured)
        {
            var chance = banner.RadianceChanceAt(pity.RadianceCounter);

            if (chance >= 100)
                capturedRadiance = true;
            else if (!rollFeatured)
                capturedRadiance = chance > 0 && random.Next(1, 101) <= chance;
        }

        uint itemId;
        var rateUp = false;
        var captured = false;

        if (wishItemId != 0 && wish!.Progress >= banner.WishMaxProgress)
        {
            pity.SetFailedFeatured(rarity, 0);
            itemId = wishItemId;
            rateUp = featured.Contains(itemId);
        }
        else if ((pityFeatured || rollFeatured || capturedRadiance) && featured.Count > 0)
        {
            pity.SetFailedFeatured(rarity, 0);

            if (rarity == 5 && !pityFeatured)
                pity.ResolveFeatured(won: true, capturedRadiance, banner.RadianceCounterMax);

            itemId = Pick(featured, random);
            rateUp = true;
            captured = capturedRadiance;
        }
        else
        {
            pity.SetFailedFeatured(rarity, pity.FailedFeatured(rarity) + 1);

            if (rarity == 5 && !pityFeatured)
                pity.ResolveFeatured(won: false, captured: false, banner.RadianceCounterMax);

            itemId = RollFallback(banner, pity, rarity, random);
        }

        if (wishItemId != 0)
            wish!.Progress = itemId == wishItemId ? 0 : wish.Progress + 1;

        return new GachaPull(itemId, rarity, rateUp, captured);
    }

    private static uint RollFallback(GachaBanner banner, GachaPity pity, uint rarity, Random random)
    {
        var pool1 = banner.FallbackPool1For(rarity);
        var pool2 = banner.FallbackPool2For(rarity);

        if (pool1.Count == 0)
            return Pick(pool2, random);

        if (pool2.Count == 0)
            return Pick(pool1, random);

        var weight1 = banner.PoolBalanceWeightFor(rarity, pity.PoolPity(rarity, 1));
        var weight2 = banner.PoolBalanceWeightFor(rarity, pity.PoolPity(rarity, 2));

        var chosen = weight1 >= weight2
            ? 1 + DrawRoulette([weight1, weight2], Denominator, random)
            : 2 - DrawRoulette([weight2, weight1], Denominator, random);

        pity.SetPoolPity(rarity, chosen, 0);

        return Pick(chosen == 1 ? pool1 : pool2, random);
    }

    private static int DrawRoulette(ReadOnlySpan<int> weights, int cutoff, Random random)
    {
        var total = 0;

        foreach (var weight in weights)
            total += Math.Max(weight, 0);

        var bound = Math.Min(total, cutoff);

        if (bound <= 0)
            return 0;

        var roll = random.Next(bound);
        var subtotal = 0;

        for (var index = 0; index < weights.Length; index++)
        {
            subtotal += Math.Max(weights[index], 0);

            if (roll < subtotal)
                return index;
        }

        return 0;
    }

    private static uint Pick(IReadOnlyList<uint> pool, Random random)
        => pool.Count == 0 ? 0 : pool[random.Next(pool.Count)];
}
