namespace Starlight.Game;

public sealed class GameConfig
{
    public string ResourcesPath { get; set; } = "./Resources";
    public WatermarkConfig Watermark { get; set; } = new();
    public GachaConfig Gacha { get; set; } = new();
}
