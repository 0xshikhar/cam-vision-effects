using CommunityToolkit.Mvvm.ComponentModel;

using Vision.Desktop.Localization;

namespace Vision.Desktop.Backgrounds;

public sealed class BackgroundItem : ObservableObject
{
    public static BackgroundItem None { get; } = new() { Name = string.Empty };

    private string _name = string.Empty;

    static BackgroundItem()
    {
        Loc.LanguageChanged += () => None.OnPropertyChanged(nameof(Name));
    }

    public required string Name
    {
        get => IsNone ? Loc.T("Backgrounds.None") : _name;
        init => _name = value;
    }

    public string? FilePath { get; init; }
    public bool IsVideo { get; init; }
    public bool IsUserAdded { get; init; }

    /// <summary>Zakodowany PNG z miniaturą (UI hosta konwertuje go do własnego typu bitmapy).</summary>
    public byte[]? Thumbnail { get; init; }

    public bool IsNone => FilePath is null;
}
