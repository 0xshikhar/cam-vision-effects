using Microsoft.Win32;

namespace Vision.Desktop.Services;

public sealed class FilePickerService : IFilePickerService
{
    public Task<string?> PickFileAsync(string title, string filter)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter };
        return Task.FromResult(dialog.ShowDialog() == true ? dialog.FileName : null);
    }
}
