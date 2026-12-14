using System.ComponentModel;

namespace Vision.Desktop.Localization;

public sealed class LocSource : INotifyPropertyChanged
{
    private static readonly PropertyChangedEventArgs AllItems = new("Item[]");
    private static readonly PropertyChangedEventArgs Indexer = new("Item");
    private static readonly PropertyChangedEventArgs AllProperties = new(string.Empty);

    public static LocSource Instance { get; } = new();

    public string this[string key] => Loc.T(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void Refresh()
    {
        // WPF nasłuchuje "Item[]", Avalonia reflection indexer nasłuchuje "Item".
        PropertyChanged?.Invoke(this, AllItems);
        PropertyChanged?.Invoke(this, Indexer);
        PropertyChanged?.Invoke(this, AllProperties);
    }
}
