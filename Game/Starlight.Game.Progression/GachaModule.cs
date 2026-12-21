using Starlight.Game.Modules;
using Starlight.Game.Player;
using Starlight.Game.Resources;
using Starlight.Game.Resources.Excel;
using Starlight.Protocol;
using Starlight.Rpc.Proto;

namespace Starlight.Game.Progression;

public sealed class GachaModule(
    IPlayer player,
    GachaService gacha,
    GachaCatalog catalog,
    GameData data
) : IModule
{
    private const uint Unlimited = int.MaxValue;
    private const uint MaxPullsPerRequest = 10;

    [Opcode]
    public GetGachaInfoRsp OnGetGachaInfo(GetGachaInfoReq msg)
    {
        if (!gacha.Config.Enabled)
            return new GetGachaInfoRsp { Retcode = (int)Retcode.RETCODE_GACHA_INAVAILABLE };

        var response = new GetGachaInfoRsp {
            DailyGachaTimes = Unlimited,
            GachaRandom = NextRandomToken()
        };

        foreach (var banner in gacha.Banners)
        {
            response.GachaInfoList.Add(Describe(banner));
        }

        return response;
    }

    [Opcode]
    public async Task<DoGachaRsp> OnDoGacha(DoGachaReq msg)
    {
        if (!gacha.Config.Enabled)
            return Failed(Retcode.RETCODE_GACHA_INAVAILABLE, msg);

        if (!gacha.TryGet(msg.GachaScheduleId, out var banner) || banner.GachaType != msg.GachaType)
            return Failed(Retcode.RETCODE_GACHA_SCHEDULE_NOT_MATCH, msg);

        if (msg.GachaTimes is 0 or > MaxPullsPerRequest)
            return Failed(Retcode.RETCODE_GACHA_INVALID_TIMES, msg);

        var now = (uint)DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        if (now < banner.BeginTime || now > banner.EndTime)
            return Failed(Retcode.RETCODE_GACHA_INAVAILABLE, msg);

        GachaPity pity;
        GachaWish? wish;

        lock (player.StateLock)
        {
            (pity, wish) = Read(banner);
        }

        if (banner.GachaTimesLimit != 0 && pity.TotalPulls + msg.GachaTimes > banner.GachaTimesLimit)
            return Failed(Retcode.RETCODE_GACHA_TIMES_LIMIT, msg, banner, pity, wish);

        if (!await Charge(banner, msg.GachaTimes))
            return Failed(Retcode.RETCODE_GACHA_COST_ITEM_NOT_ENOUGH, msg, banner, pity, wish);

        pity.TotalPulls += msg.GachaTimes;

        var pulls = new GachaPull[msg.GachaTimes];

        for (var index = 0; index < pulls.Length; index++)
        {
            pulls[index] = GachaRoller.Roll(banner, pity, wish, Random.Shared);
        }

        lock (player.StateLock)
        {
            Write(banner, pity, wish);
        }

        var response = new DoGachaRsp {
            GachaType = banner.GachaType,
            GachaScheduleId = banner.ScheduleId,
            GachaTimes = msg.GachaTimes,
            NewGachaRandom = NextRandomToken(),
            CostItemId = banner.CostItemId,
            CostItemNum = banner.CostItemAmount,
            TenCostItemId = banner.CostItemId10,
            TenCostItemNum = banner.CostItemAmount10,
            GachaTimesLimit = banner.GachaTimesLimit != 0 ? banner.GachaTimesLimit : Unlimited,
            LeftGachaTimes = LeftTimes(banner, pity.TotalPulls),
            DailyGachaTimes = Unlimited
        };

        if (banner.HasEpitomized)
        {
            response.WishItemId = wish?.ItemId ?? 0;
            response.WishProgress = wish?.Progress ?? 0;
            response.WishMaxProgress = banner.WishMaxProgress;
        }

        await Grant(pulls, response);
        return response;
    }

    [Opcode]
    public GachaWishRsp OnGachaWish(GachaWishReq msg)
    {
        if (!gacha.TryGet(msg.GachaScheduleId, out var banner) || banner.GachaType != msg.GachaType)
            return new GachaWishRsp { Retcode = (int)Retcode.RETCODE_GACHA_SCHEDULE_NOT_MATCH };

        if (!banner.HasEpitomized)
            return new GachaWishRsp { Retcode = (int)Retcode.RETCODE_GACHA_SCHEDULE_NOT_MATCH };

        if (msg.ItemId != 0 && !banner.RateUpItems5.Contains(msg.ItemId))
            return new GachaWishRsp { Retcode = (int)Retcode.RETCODE_GACHA_WISH_INVALID_ITEM };

        uint progress;

        lock (player.StateLock)
        {
            var state = State();
            var stored = Find(state.Wishes, entry => entry.ScheduleId == banner.ScheduleId);

            if (msg.ItemId == 0)
            {
                if (stored is not null)
                    state.Wishes.Remove(stored);

                progress = 0;
            } else if (stored?.ItemId == msg.ItemId)
                progress = stored.Progress;
            else
            {
                var wish = WishRecord(state, banner.ScheduleId);
                wish.ItemId = msg.ItemId;
                wish.Progress = 0;
                progress = 0;
            }
        }

        return new GachaWishRsp {
            GachaType = banner.GachaType,
            GachaScheduleId = banner.ScheduleId,
            WishItemId = msg.ItemId,
            WishProgress = progress,
            WishMaxProgress = banner.WishMaxProgress
        };
    }

    private GachaInfo Describe(GachaBanner banner)
    {
        GachaPity pity;
        GachaWish? wish;

        lock (player.StateLock)
        {
            (pity, wish) = Read(banner);
        }

        var info = new GachaInfo {
            ScheduleId = banner.ScheduleId,
            GachaType = banner.GachaType,
            GachaSortId = banner.SortId,
            BeginTime = banner.BeginTime,
            EndTime = banner.EndTime,
            CostItemId = banner.CostItemId,
            CostItemNum = banner.CostItemAmount,
            TenCostItemId = banner.CostItemId10,
            TenCostItemNum = banner.CostItemAmount10,
            TitleTextmap = banner.TitlePath,
            GachaPrefabPath = banner.PrefabPath,
            GachaPreviewPrefabPath = banner.PreviewPrefabPath,
            GachaProbUrl = gacha.Config.ProbabilityUrl,
            GachaProbUrlOversea = gacha.Config.ProbabilityUrl,
            GachaRecordUrl = gacha.Config.RecordUrl,
            GachaRecordUrlOversea = gacha.Config.RecordUrl,
            GachaTimesLimit = banner.GachaTimesLimit != 0 ? banner.GachaTimesLimit : Unlimited,
            LeftGachaTimes = LeftTimes(banner, pity.TotalPulls),
            CurScheduleDailyGachaTimes = 0,
            IsNewWish = true
        };

        if (banner.HasEpitomized)
        {
            info.WishItemId = wish?.ItemId ?? 0;
            info.WishProgress = wish?.Progress ?? 0;
            info.WishMaxProgress = banner.WishMaxProgress;
        }

        if (banner.RateUpItems5.Count > 0)
        {
            var upFive = new GachaUpInfo { ItemParentType = 1 };
            upFive.ItemIdList.AddRange(banner.RateUpItems5);
            info.GachaUpInfoList.Add(upFive);
            info.DisplayUp5ItemList.AddRange(banner.RateUpItems5);

            if (banner.HasEpitomized)
                info.DisplayChronicle5ItemList.AddRange(banner.RateUpItems5);
        }

        if (banner.RateUpItems4.Count > 0)
        {
            var upFour = new GachaUpInfo { ItemParentType = 2 };
            upFour.ItemIdList.AddRange(banner.RateUpItems4);
            info.GachaUpInfoList.Add(upFour);
            info.DisplayUp4ItemList.Add(banner.RateUpItems4[0]);
        }

        return info;
    }

    private async Task Grant(IReadOnlyList<GachaPull> pulls, DoGachaRsp response)
    {
        var inventory = player.Module<InventoryModule>();
        var avatars = player.Module<AvatarModule>();
        var ownedWeapons = inventory.Weapons.Select(weapon => weapon.ItemId).ToHashSet();
        var granted = new List<WeaponData>();
        var tokens = new Dictionary<uint, uint>();
        var transfers = new Dictionary<uint, uint>();

        foreach (var pull in pulls)
        {
            if (!catalog.TryGet(pull.ItemId, out var entry))
                continue;

            var item = new GachaItem {
                GachaItem_ = new ItemParam { ItemId = entry.ItemId, Count = 1 },
                IsFlashCard = pull.CapturedRadiance
            };

            if (entry.IsAvatar)
                await GrantAvatar(inventory, avatars, entry, item, transfers, tokens);
            else if (data.WeaponData.TryGetValue(entry.WeaponId, out var weapon))
            {
                var (tokenItemId, tokenCount) = WeaponToken(entry.Rarity);
                item.IsGachaItemNew = ownedWeapons.Add(entry.WeaponId);
                granted.Add(weapon);
                Reward(item, tokens, tokenItemId, tokenCount);
            } else
                continue;

            response.GachaItemList.Add(item);
        }

        if (granted.Count > 0)
            await inventory.AddWeapons(granted, showHint: false);

        foreach (var (itemId, count) in transfers.Concat(tokens))
        {
            await inventory.AddMaterial(itemId, count, showHint: false);
        }
    }

    private async Task GrantAvatar(
        InventoryModule inventory,
        AvatarModule avatars,
        GachaEntry entry,
        GachaItem item,
        Dictionary<uint, uint> transfers,
        Dictionary<uint, uint> tokens
    )
    {
        if (!avatars.OwnsAvatar(entry.AvatarId))
        {
            var (created, added) = await avatars.AddAvatar(entry.AvatarId);

            if (added)
            {
                item.IsGachaItemNew = true;
                return;
            }

            if (created is null)
                return;
        }

        var maxed = avatars.Avatars.TryGetValue(entry.AvatarId, out var avatar) && avatar.Constellation >= 6;
        var constellationItem = maxed ? 0 : catalog.ConstellationItemFor(entry.ItemId);

        if (constellationItem != 0 && data.MaterialData.ContainsKey(constellationItem))
        {
            item.TransferItems.Add(new GachaTransferItem {
                Item = new ItemParam { ItemId = constellationItem, Count = 1 },
                IsTransferItemNew = !transfers.ContainsKey(constellationItem)
                                    && !inventory.TryGetMaterial(constellationItem, out _)
            });

            Accumulate(transfers, constellationItem, count: 1);
        }

        Reward(
            item,
            tokens,
            GachaCatalog.StarglitterItemId,
            entry.Rarity == 5 ? maxed ? 25u : 10u : maxed ? 5u : 2u);
    }

    private static (uint ItemId, uint Count) WeaponToken(uint rarity) => rarity switch {
        5 => (GachaCatalog.StarglitterItemId, 10u),
        4 => (GachaCatalog.StarglitterItemId, 2u),
        _ => (GachaCatalog.StardustItemId, 15u)
    };

    private void Reward(GachaItem item, Dictionary<uint, uint> tokens, uint itemId, uint count)
    {
        if (!data.MaterialData.ContainsKey(itemId))
            return;

        item.TokenItemList.Add(new ItemParam { ItemId = itemId, Count = count });
        Accumulate(tokens, itemId, count);
    }

    private async Task<bool> Charge(GachaBanner banner, uint times)
    {
        var inventory = player.Module<InventoryModule>();
        var props = player.Module<PropsModule>();
        var costItem = banner.CostItemFor(times);
        var cost = banner.CostFor(times);

        var available = inventory.TryGetMaterial(costItem, out var material) ? material.Count : 0;
        var fromItems = Math.Min(available, cost);
        var shortfall = cost - fromItems;
        var primogems = shortfall * gacha.Config.PrimogemsPerPull;

        long balance;

        lock (player.StateLock)
        {
            balance = props.Props.Get(PlayerProperty.PlayerHcoin);
        }

        if (balance < primogems)
            return false;

        if (fromItems > 0 && !await inventory.RemoveMaterial(costItem, fromItems))
            return false;

        if (primogems > 0)
            await props.SetPropAsync(PlayerProperty.PlayerHcoin, balance - primogems);

        return true;
    }

    private static uint LeftTimes(GachaBanner banner, uint used)
        => banner.GachaTimesLimit == 0 ?
            Unlimited :
            banner.GachaTimesLimit > used ? banner.GachaTimesLimit - used : 0;

    private DoGachaRsp Failed(Retcode retcode, DoGachaReq request)
        => new() {
            Retcode = (int)retcode,
            GachaType = request.GachaType,
            GachaScheduleId = request.GachaScheduleId,
            GachaTimes = request.GachaTimes,
            NewGachaRandom = NextRandomToken()
        };

    private DoGachaRsp Failed(
        Retcode retcode,
        DoGachaReq request,
        GachaBanner banner,
        GachaPity pity,
        GachaWish? wish
    )
    {
        var response = Failed(retcode, request);
        response.CostItemId = banner.CostItemId;
        response.CostItemNum = banner.CostItemAmount;
        response.TenCostItemId = banner.CostItemId10;
        response.TenCostItemNum = banner.CostItemAmount10;
        response.GachaTimesLimit = banner.GachaTimesLimit != 0 ? banner.GachaTimesLimit : Unlimited;
        response.LeftGachaTimes = LeftTimes(banner, pity.TotalPulls);
        response.DailyGachaTimes = Unlimited;

        if (banner.HasEpitomized)
        {
            response.WishItemId = wish?.ItemId ?? 0;
            response.WishProgress = wish?.Progress ?? 0;
            response.WishMaxProgress = banner.WishMaxProgress;
        }

        return response;
    }

    private uint NextRandomToken()
    {
        var token = (uint)Random.Shared.Next(minValue: 1, int.MaxValue);

        lock (player.StateLock)
        {
            State().RandomToken = token;
        }

        return token;
    }

    private NetGachaState State() => player.State.Gacha ??= new NetGachaState();

    private (GachaPity Pity, GachaWish? Wish) Read(GachaBanner banner)
    {
        var state = State();
        var record = Find(state.Pity, entry => entry.GroupId == banner.PityGroup);
        var stored = Find(state.Wishes, entry => entry.ScheduleId == banner.ScheduleId);

        var pity = new GachaPity {
            TotalPulls = record?.TotalPulls ?? 0,
            PityFiveStar = record?.PityFiveStar ?? 0,
            PityFourStar = record?.PityFourStar ?? 0,
            FailedFeaturedFiveStar = record?.FailedFeaturedFiveStar ?? 0,
            FailedFeaturedFourStar = record?.FailedFeaturedFourStar ?? 0,
            RadianceCounter = Math.Max(record?.RadianceCounter ?? 1, val2: 1u),
            PityFiveStarPool1 = record?.PityFiveStarPool1 ?? 0,
            PityFiveStarPool2 = record?.PityFiveStarPool2 ?? 0,
            PityFourStarPool1 = record?.PityFourStarPool1 ?? 0,
            PityFourStarPool2 = record?.PityFourStarPool2 ?? 0
        };

        var wish = banner.HasEpitomized ?
            new GachaWish { ItemId = stored?.ItemId ?? 0, Progress = stored?.Progress ?? 0 } :
            null;

        return (pity, wish);
    }

    private void Write(GachaBanner banner, GachaPity pity, GachaWish? wish)
    {
        var state = State();
        var record = PityRecord(state, banner.PityGroup);

        record.TotalPulls = pity.TotalPulls;
        record.PityFiveStar = pity.PityFiveStar;
        record.PityFourStar = pity.PityFourStar;
        record.FailedFeaturedFiveStar = pity.FailedFeaturedFiveStar;
        record.FailedFeaturedFourStar = pity.FailedFeaturedFourStar;
        record.RadianceCounter = pity.RadianceCounter;
        record.PityFiveStarPool1 = pity.PityFiveStarPool1;
        record.PityFiveStarPool2 = pity.PityFiveStarPool2;
        record.PityFourStarPool1 = pity.PityFourStarPool1;
        record.PityFourStarPool2 = pity.PityFourStarPool2;

        if (wish is null || wish.ItemId == 0)
            return;

        var stored = WishRecord(state, banner.ScheduleId);
        stored.ItemId = wish.ItemId;
        stored.Progress = wish.Progress;
    }

    private static TEntry? Find<TEntry>(IEnumerable<TEntry> entries, Func<TEntry, bool> predicate)
        where TEntry : class
    {
        foreach (var entry in entries)
        {
            if (predicate(entry))
                return entry;
        }

        return null;
    }

    private static NetGachaPity PityRecord(NetGachaState state, uint groupId)
    {
        if (Find(state.Pity, entry => entry.GroupId == groupId) is {} existing)
            return existing;

        var created = new NetGachaPity { GroupId = groupId, RadianceCounter = 1 };
        state.Pity.Add(created);
        return created;
    }

    private static NetGachaWish WishRecord(NetGachaState state, uint scheduleId)
    {
        if (Find(state.Wishes, entry => entry.ScheduleId == scheduleId) is {} existing)
            return existing;

        var created = new NetGachaWish { ScheduleId = scheduleId };
        state.Wishes.Add(created);
        return created;
    }

    private static void Accumulate(Dictionary<uint, uint> totals, uint itemId, uint count)
        => totals[itemId] = totals.GetValueOrDefault(itemId) + count;
}
