using Starlight.Game.Resources;

namespace Starlight.Game.Progression;

public readonly record struct GachaEntry(uint ItemId, uint Rarity, uint AvatarId, uint WeaponId)
{
    public bool IsAvatar => AvatarId != 0;
}

public sealed class GachaCatalog(GameData data)
{
    public const uint StarglitterItemId = 221;
    public const uint StardustItemId = 222;
    public const uint IntertwinedFateItemId = 223;
    public const uint AcquaintFateItemId = 224;

    private readonly Lock _gate = new();
    private Dictionary<uint, GachaEntry>? _entries;
    private Dictionary<uint, uint> _constellationItems = [];

    public bool TryGet(uint itemId, out GachaEntry entry)
    {
        Build();
        return _entries!.TryGetValue(itemId, out entry);
    }

    public uint ConstellationItemFor(uint itemId)
    {
        Build();
        return _constellationItems.GetValueOrDefault(itemId);
    }

    public IReadOnlyList<uint> Filter(IEnumerable<uint> itemIds, uint rarity)
    {
        Build();

        return [
            .. itemIds
                .Where(id => _entries!.TryGetValue(id, out var entry) && entry.Rarity == rarity)
                .Distinct()
        ];
    }

    private void Build()
    {
        if (_entries is not null)
            return;

        lock (_gate)
        {
            if (_entries is not null)
                return;

            var entries = new Dictionary<uint, GachaEntry>();
            var constellations = new Dictionary<uint, uint>();

            foreach (var material in data.MaterialData.Values)
            {
                var avatarId = data.ResolveAvatarCard(material.Id);

                if (avatarId == 0 || !IsGachaAvatar(avatarId, out var rarity))
                    continue;

                entries[material.Id] = new GachaEntry(material.Id, rarity, avatarId, WeaponId: 0);

                if (ResolveConstellationItem(avatarId) is var constellationItem and not 0)
                    constellations[material.Id] = constellationItem;
            }

            foreach (var weapon in data.WeaponData.Values)
            {
                if (weapon.RankLevel is < 3 or > 5)
                    continue;

                entries[weapon.Id] = new GachaEntry(weapon.Id, weapon.RankLevel, AvatarId: 0, weapon.Id);
            }

            _constellationItems = constellations;
            _entries = entries;
        }
    }

    private uint ResolveConstellationItem(uint avatarId)
    {
        if (!data.AvatarData.TryGetValue(avatarId, out var avatar)
            || !data.AvatarSkillDepotData.TryGetValue(avatar.SkillDepotId, out var depot))
            return 0;

        foreach (var talentId in depot.Talents)
        {
            if (data.AvatarTalentData.TryGetValue(talentId, out var talent)
                && talent.MainCostItemId != 0
                && data.MaterialData.ContainsKey(talent.MainCostItemId))
                return talent.MainCostItemId;
        }

        return 0;
    }

    private bool IsGachaAvatar(uint avatarId, out uint rarity)
    {
        rarity = 0;

        if (!data.IsObtainableAvatar(avatarId) || !data.AvatarData.TryGetValue(avatarId, out var avatar))
            return false;

        rarity = avatar.QualityType switch {
            "QUALITY_ORANGE" => 5u,
            "QUALITY_PURPLE" => 4u,
            _ => 0u
        };

        return rarity != 0;
    }
}
