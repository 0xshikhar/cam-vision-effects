namespace Vision.Desktop.Services;

public interface IFilePickerService
{
    Task<string?> PickFileAsync(string title, string filter);
}
