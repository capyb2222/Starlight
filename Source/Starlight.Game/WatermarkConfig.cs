namespace Starlight.Game;

public sealed class WatermarkConfig
{
    public bool Enabled { get; set; } = true;
    public string Text { get; set; } = "Starlight";
    public string Color { get; set; } = "#6D28D9";
    public string GradientTo { get; set; } = "#DB2777";
}
