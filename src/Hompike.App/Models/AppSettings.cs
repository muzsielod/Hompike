namespace Hompike.App.Models;

public sealed class AppSettings
{
    public string CompanionName { get; set; } = "Hompike";
    public bool MovementEnabled { get; set; } = true;
    public bool StartWithWindows { get; set; }
}
