using Vision.Desktop.Segmentation;

namespace Vision.Desktop.Core.Tests;

public class MattingProviderSelectionTests
{
    [Fact]
    public void GpuSuccess_ReportsGpuProvider()
    {
        var result = MattingProviderSelection.Create(
            useGpu: true,
            gpuProviderName: "CUDA",
            createGpu: () => "gpu-session",
            createCpu: () => "cpu-session");

        Assert.Equal("gpu-session", result.Session);
        Assert.Equal("CUDA", result.Provider);
        Assert.Null(result.GpuError);
    }

    [Fact]
    public void GpuFailure_FallsBackToCpuAndReportsReason()
    {
        var result = MattingProviderSelection.Create(
            useGpu: true,
            gpuProviderName: "CUDA",
            createGpu: () => throw new InvalidOperationException("no CUDA provider"),
            createCpu: () => "cpu-session");

        Assert.Equal("cpu-session", result.Session);
        Assert.Equal("CPU", result.Provider);
        Assert.IsType<InvalidOperationException>(result.GpuError);
    }

    [Fact]
    public void CpuSetting_DoesNotAttemptGpu()
    {
        bool gpuAttempted = false;
        var result = MattingProviderSelection.Create(
            useGpu: false,
            gpuProviderName: "CUDA",
            createGpu: () => { gpuAttempted = true; return "gpu-session"; },
            createCpu: () => "cpu-session");

        Assert.False(gpuAttempted);
        Assert.Equal("cpu-session", result.Session);
        Assert.Equal("CPU", result.Provider);
        Assert.Null(result.GpuError);
    }
}
