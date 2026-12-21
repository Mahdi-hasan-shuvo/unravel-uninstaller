using Unravel.Core.Programs;
using Unravel.Core.Util;

namespace Unravel.Core.Leftovers;

/// <summary>What a forced uninstall works on: a listed program, or a scan target for one Windows no longer lists. Error says why neither is possible.</summary>
public sealed record ForcedUninstallRequest(InstalledProgram? Program = null, ScanTarget? Target = null, string? Error = null);

/// <summary>
/// Cleans up after a program whose own uninstaller is missing or broken. The name and folder come from the user, so
/// they are checked here: a folder that is shared, part of Windows or used by another program is refused.
/// </summary>
public static class ForcedUninstall
{
    public static ForcedUninstallRequest Resolve(string name, string? folder, IReadOnlyCollection<InstalledProgram> programs, string? publisher = null)
    {
        name = name.Trim();
        if (name.Length == 0) return new(Error: "Enter the program's name.");

        // A listed program is identified by its registration, which is more reliable than what was typed.
        var listed = programs.Where(p => p.DisplayName.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (listed.Count == 0)
        {
            var key = Key(name);
            if (key.Length > 0) listed = programs.Where(p => Key(p.DisplayName) == key).ToList();
        }
        if (listed.Count > 1)
            return new(Error: $"Several installed programs match this name. Right-click the right one in the list and choose Forced uninstall: {string.Join(", ", listed.Take(4).Select(p => p.DisplayName))}.");
        if (listed is [var program])
            return program.Kind == ProgramKind.SystemComponent
                ? new(Error: $"{program.DisplayName} is a system component. Other programs or Windows may need it.")
                : new(Program: program);

        folder = folder?.Trim().Trim('"');
        if (string.IsNullOrEmpty(folder)) folder = null;
        else
        {
            if (!Path.IsPathFullyQualified(folder)) return new(Error: "Enter the full path of the folder, such as C:\\Program Files\\Example.");
            try { folder = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)); }
            catch (Exception e) when (e is ArgumentException or NotSupportedException or PathTooLongException) { return new(Error: "This folder path isn't valid."); }
            if (!Directory.Exists(folder)) return new(Error: "This folder doesn't exist. Leave it empty if the program's folder is already gone.");
            if (FolderProblem(folder, programs) is { } problem) return new(Error: problem);
        }

        var target = ScanTarget.ForUnlisted(name, folder, string.IsNullOrWhiteSpace(publisher) ? null : publisher.Trim());
        if (folder is null && NameMatcher.NameVariants(target).Count == 0)
            return new(Error: "This name is too general to search for safely. Enter the program's full name or choose its folder.");
        return new(Target: target);
    }

    private static string Key(string name) => NameMatcher.Normalize(NameMatcher.StripVersion(name));

    private static string? FolderProblem(string folder, IReadOnlyCollection<InstalledProgram> programs)
    {
        const string shared = "This folder is shared by Windows or many programs. Choose the program's own folder.";
        if (ScanTarget.IsBroadFolder(folder)) return shared;
        if (FileOps.IsSameOrUnder(folder, Environment.GetFolderPath(Environment.SpecialFolder.Windows))) return shared;
        // Neither a protected folder nor anything that contains one.
        if (ScanEnvironment.DefaultProtectedFolders().Any(p => FileOps.IsSameOrUnder(p, folder))) return shared;
        foreach (var p in programs)
        {
            if (p.ResolvedInstallFolder is not { Length: > 0 } other || ScanTarget.IsBroadFolder(other)) continue;
            if (FileOps.IsSameOrUnder(folder, other) || FileOps.IsSameOrUnder(other, folder))
                return $"This folder is used by {p.DisplayName}, which is still installed.";
        }
        return null;
    }
}
