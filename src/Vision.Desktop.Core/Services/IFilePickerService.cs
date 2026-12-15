namespace Vision.Desktop.Core.Services;

public interface IFilePickerService
{
    Task<string?> PickFileAsync(string title, string filter);
}