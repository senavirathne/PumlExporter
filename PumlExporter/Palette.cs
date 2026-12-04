namespace PumlExporter;

/// <summary>The colours that mark changes, shared by every output.</summary>
internal static class Palette
{
    public const string Added = "#1A7F37";
    public const string AddedFill = "#DAFBE1";
    public const string Changed = "#9A6700";
    public const string ChangedFill = "#FFF8C5";
    public const string Removed = "#D1242F";
    public const string RemovedFill = "#FFEBE9";

    /// <summary>Unchanged text is drawn in this grey, and PlantUML's default 14px text drops to 12px.</summary>
    public const string Muted = "#383838";
    public const string DefaultFontSize = "14";
    public const string MutedFontSize = "12";
}
