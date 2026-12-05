using Microsoft.Win32;
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.ApplicationModel;

namespace Maqloub.Services;

public enum StartupResult
{
    Enabled,
    Disabled,

    // The user turned Maqloub off in Task Manager > Startup apps / Settings.
    // Only the user can turn it back on from there.
    BlockedByUser,

    // Disabled by group policy.
    BlockedByPolicy,

    Failed
}

/// <summary>
/// Turns "Start with Windows" on or off.
/// - Installed from MSIX (Microsoft Store): uses the StartupTask declared in Package.appxmanifest.
/// - Installed any other way: uses the HKCU Run registry key.
/// </summary>
public sealed class StartupService
{
    private const string AppName = "Maqloub";
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";

    // Must match <uap5:StartupTask TaskId="..."> in packaging/Package.appxmanifest.
    private const string StartupTaskId = "MaqloubStartup";

    private const int AppModelErrorNoPackage = 15700;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, char[]? packageFullName);

    public static bool IsPackaged { get; } = DetectPackaged();

    private static bool DetectPackaged()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(8))
            return false;

        var length = 0;
        return GetCurrentPackageFullName(ref length, null) != AppModelErrorNoPackage;
    }

    /// <summary>
    /// True when this is the Store (MSIX) version but an older, separately installed Maqloub
    /// is still set to start with Windows. The old copy would start first and keep this one from running.
    /// </summary>
    public static bool HasLegacyInstallStartup()
    {
        if (!IsPackaged || !OperatingSystem.IsWindows())
            return false;

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath);
            if (key?.GetValue(AppName) is not string command || string.IsNullOrWhiteSpace(command))
                return false;

            var path = command.Trim().Trim('"');
            return !path.StartsWith(AppContext.BaseDirectory, StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Checking for an old Maqloub install failed: {exception.Message}");
            return false;
        }
    }

    public async Task<StartupResult> SetEnabledAsync(bool enable)
    {
        if (!OperatingSystem.IsWindows())
            return StartupResult.Failed;

        try
        {
            var result = IsPackaged
                ? await SetPackagedStartupAsync(enable)
                : SetRegistryStartup(enable);

            Trace.WriteLine($"Windows startup ({(IsPackaged ? "MSIX" : "registry")}): {result}");
            return result;
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Updating Windows startup failed: {exception}");
            return StartupResult.Failed;
        }
    }

    private static async Task<StartupResult> SetPackagedStartupAsync(bool enable)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 14393))
            return StartupResult.Failed;

        var startupTask = await StartupTask.GetAsync(StartupTaskId);

        if (!enable)
        {
            if (startupTask.State is StartupTaskState.Enabled)
                startupTask.Disable();

            return StartupResult.Disabled;
        }

        var state = startupTask.State;

        if (state is StartupTaskState.Disabled)
            state = await startupTask.RequestEnableAsync();

        return state switch
        {
            StartupTaskState.Enabled => StartupResult.Enabled,
            StartupTaskState.EnabledByPolicy => StartupResult.Enabled,
            StartupTaskState.DisabledByUser => StartupResult.BlockedByUser,
            StartupTaskState.DisabledByPolicy => StartupResult.BlockedByPolicy,
            _ => StartupResult.Failed
        };
    }

    private static StartupResult SetRegistryStartup(bool enable)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);

        if (key is null)
            return StartupResult.Failed;

        if (!enable)
        {
            key.DeleteValue(AppName, throwOnMissingValue: false);
            return StartupResult.Disabled;
        }

        var executablePath = Environment.ProcessPath;

        if (string.IsNullOrWhiteSpace(executablePath))
            return StartupResult.Failed;

        key.SetValue(AppName, $"\"{executablePath}\"");
        return StartupResult.Enabled;
    }
}
