using Microsoft.Win32;

namespace Unravel.Tests;

/// <summary>
/// For tests that inspect the real PC and need what desktop Windows has (System Restore, inbox apps, an ordinary number of files).
/// They are skipped on Windows Server, which GitHub's hosted runners use.
/// </summary>
public sealed class DesktopWindowsFactAttribute : FactAttribute
{
    public DesktopWindowsFactAttribute()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        if ("Server".Equals(key?.GetValue("InstallationType") as string, StringComparison.OrdinalIgnoreCase))
            Skip = "Needs desktop Windows; this is Windows Server.";
    }
}
