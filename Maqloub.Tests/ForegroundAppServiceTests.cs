using System.Diagnostics;
using Maqloub.Services;
using Xunit;

namespace Maqloub.Tests;

public class ForegroundAppServiceTests
{
    private static bool TestsRunElevated => ForegroundAppService.IsProcessElevated((uint)Environment.ProcessId);

    [Fact]
    public void SystemProcessCountsAsElevated()
    {
        // PID 4 is the Windows "System" process; a normal app can't read its token (treated as elevated).
        Assert.True(ForegroundAppService.IsProcessElevated(4));
    }

    [Fact]
    public void NormalChildProcessIsNotElevated()
    {
        if (TestsRunElevated)
            return; // a child of an elevated test run is elevated too

        using var child = Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 5 >nul")
        {
            CreateNoWindow = true,
            UseShellExecute = false
        })!;

        try
        {
            Assert.False(ForegroundAppService.IsProcessElevated((uint)child.Id));
        }
        finally
        {
            child.Kill();
        }
    }

    [Fact]
    public void RunningAppsHaveExeNames()
    {
        foreach (var (processName, _) in ForegroundAppService.GetRunningApps())
            Assert.EndsWith(".exe", processName, StringComparison.OrdinalIgnoreCase);
    }
}
