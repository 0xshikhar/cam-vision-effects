namespace Vision.Desktop.Segmentation;

/// <summary>
/// Wybiera akcelerator wnioskowania modelu RVM. Jeśli akcelerator GPU jest niedostępny,
/// sesja jest tworzona na CPU, a raportowany jest faktycznie aktywny provider.
/// </summary>
public static class MattingProviderSelection
{
    public static (T Session, string Provider, Exception? GpuError) Create<T>(
        bool useGpu,
        string gpuProviderName,
        Func<T> createGpu,
        Func<T> createCpu)
    {
        if (useGpu)
        {
            try
            {
                return (createGpu(), gpuProviderName, null);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return (createCpu(), "CPU", ex);
            }
        }

        return (createCpu(), "CPU", null);
    }
}
