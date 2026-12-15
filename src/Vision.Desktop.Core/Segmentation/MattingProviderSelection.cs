using Microsoft.ML.OnnxRuntime;

namespace Vision.Desktop.Segmentation;

/// <summary>Wybiera akcelerator RVM; przy braku GPU tworzy sesję na CPU.</summary>
public static class MattingProviderSelection
{
    public static (T Session, string Provider) Create<T>(
        bool useGpu,
        string gpuProviderName,
        Func<T> createGpu,
        Func<T> createCpu)
    {
        if (useGpu)
        {
            try
            {
                return (createGpu(), gpuProviderName);
            }
            catch (Exception ex) when (ex is OnnxRuntimeException or EntryPointNotFoundException or DllNotFoundException)
            {
                return (createCpu(), "CPU");
            }
        }

        return (createCpu(), "CPU");
    }
}
