using System;
using System.Diagnostics;

namespace Maqloub.Services;

/// <summary>Web pages and files Maqloub opens: the Store review page, GitHub, the privacy policy, the log.</summary>
public static class AppLinks
{
    public const string Repository = "https://github.com/devSeyf/MaqloubDesktop";
    public const string Feedback = Repository + "/issues/new";
    public const string PrivacyPolicy = Repository + "/blob/main/docs/store/privacy-policy.md";

    // Partner Center > Maqloub > Product identity.
    public const string StoreProductId = "9N9MTCRVM8W6";
    public const string StorePage = "https://apps.microsoft.com/detail/" + StoreProductId;

    /// <summary>The Store's "rate and review" page for this app (Store version only).</summary>
    public static bool OpenStoreReview()
    {
        if (!StartupService.IsPackaged)
            return false;

        return Open($"ms-windows-store://review/?ProductId={StoreProductId}") || Open(StorePage);
    }

    public static bool Open(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
            return true;
        }
        catch (Exception exception)
        {
            Trace.WriteLine($"Opening {target} failed: {exception.Message}");
            return false;
        }
    }
}
