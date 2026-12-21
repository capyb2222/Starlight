namespace Starlight.Game;

public sealed class GachaConfig
{
    public bool Enabled { get; set; } = true;
    public string RecordUrl { get; set; } = string.Empty;
    public string ProbabilityUrl { get; set; } = string.Empty;
    public uint PrimogemsPerPull { get; set; } = 160;
    public List<GachaBannerConfig> Banners { get; set; } = [];
}

public sealed class GachaBannerConfig
{
    public string Comment { get; set; } = string.Empty;
    public bool Disabled { get; set; }
    public uint ScheduleId { get; set; }
    public uint GachaType { get; set; }
    public uint SortId { get; set; }
    public string PrefabPath { get; set; } = string.Empty;
    public string PreviewPrefabPath { get; set; } = string.Empty;
    public string TitlePath { get; set; } = string.Empty;
    public uint CostItemId { get; set; }
    public uint CostItemAmount { get; set; } = 1;
    public uint CostItemId10 { get; set; }
    public uint CostItemAmount10 { get; set; } = 10;
    public long BeginTime { get; set; }
    public long EndTime { get; set; }
    public uint GachaTimesLimit { get; set; }
    public uint WishMaxProgress { get; set; }
    public int EventChance4 { get; set; } = -1;
    public int EventChance5 { get; set; } = -1;
    public List<uint> RateUpItems4 { get; set; } = [];
    public List<uint> RateUpItems5 { get; set; } = [];
    public List<uint> FallbackItems3 { get; set; } = [];
    public List<uint> FallbackItems4Pool1 { get; set; } = [];
    public List<uint> FallbackItems4Pool2 { get; set; } = [];
    public List<uint> FallbackItems5Pool1 { get; set; } = [];
    public List<uint> FallbackItems5Pool2 { get; set; } = [];
    public List<List<int>> Weights4 { get; set; } = [];
    public List<List<int>> Weights5 { get; set; } = [];
    public List<List<int>> PoolBalanceWeights4 { get; set; } = [];
    public List<List<int>> PoolBalanceWeights5 { get; set; } = [];
    public List<int> CapturingRadiance { get; set; } = [];
}
