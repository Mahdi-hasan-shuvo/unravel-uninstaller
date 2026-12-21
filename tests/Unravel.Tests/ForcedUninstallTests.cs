using Unravel.Core.Leftovers;
using Unravel.Core.Programs;
using Unravel.Core.Util;

namespace Unravel.Tests;

public class ForcedUninstallTests : IDisposable
{
    private readonly TempDir _t = new();
    private readonly RegistrySandbox _sb = new();
    public void Dispose() { _t.Dispose(); _sb.Dispose(); }

    private static InstalledProgram P(string name, string? folder = null, ProgramKind kind = ProgramKind.Program) =>
        new() { DisplayName = name, InstallLocation = folder, Kind = kind, RegistryKey = RegPath.Parse(@"HKCU\Software\" + name) };

    [Fact]
    public void AListedProgramIsUsedInsteadOfWhatWasTyped()
    {
        var widget = P("Contoso Widget 2.1");
        Assert.Same(widget, ForcedUninstall.Resolve("contoso widget 2.1", null, [widget, P("Other")]).Program);
        Assert.Same(widget, ForcedUninstall.Resolve("Contoso Widget", null, [widget, P("Other")]).Program);
    }

    [Fact]
    public void ItNeverGuessesBetweenTwoVersions()
    {
        var r = ForcedUninstall.Resolve("Contoso Widget", null, [P("Contoso Widget 2.1"), P("Contoso Widget 3.0")]);
        Assert.Null(r.Program);
        Assert.Null(r.Target);
        Assert.Contains("Several", r.Error);
    }

    [Fact]
    public void SystemComponentsAreRefused() =>
        Assert.NotNull(ForcedUninstall.Resolve("Contoso Runtime", null, [P("Contoso Runtime", kind: ProgramKind.SystemComponent)]).Error);

    [Theory]
    [InlineData("")] [InlineData("   ")] [InlineData("Setup")] [InlineData("Microsoft")] [InlineData("ab")]
    public void EmptyAndGeneralNamesAreRefused(string name) => Assert.NotNull(ForcedUninstall.Resolve(name, null, []).Error);

    public static TheoryData<string> SharedFolders()
    {
        var d = new TheoryData<string> { @"C:\", @"C:", @"relative\folder", @"C:\Program Files\..\Windows" };
        foreach (var f in new[] { Environment.SpecialFolder.Windows, Environment.SpecialFolder.System, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.CommonProgramFiles,
                     Environment.SpecialFolder.UserProfile, Environment.SpecialFolder.ApplicationData, Environment.SpecialFolder.LocalApplicationData,
                     Environment.SpecialFolder.MyDocuments, Environment.SpecialFolder.CommonApplicationData })
            d.Add(Environment.GetFolderPath(f));
        d.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "System32", "drivers"));
        return d;
    }

    [Theory]
    [MemberData(nameof(SharedFolders))]
    public void SharedAndWindowsFoldersAreRefused(string folder)
    {
        var r = ForcedUninstall.Resolve("Contoso Widget", folder, []);
        Assert.NotNull(r.Error);
        Assert.Null(r.Target);
    }

    [Fact]
    public void AFolderAnotherProgramUsesIsRefused()
    {
        var suite = _t.Dir("Suite");
        var inner = _t.Dir("Suite", "Inner");
        Assert.Contains("Contoso Suite", ForcedUninstall.Resolve("Old Tool", suite, [P("Contoso Suite", suite)]).Error);
        Assert.Contains("Contoso Suite", ForcedUninstall.Resolve("Old Tool", inner, [P("Contoso Suite", suite)]).Error);
        Assert.Contains("Contoso Inner", ForcedUninstall.Resolve("Old Tool", suite, [P("Contoso Inner", inner)]).Error);
        Assert.NotNull(ForcedUninstall.Resolve("Old Tool", suite, []).Target);
    }

    [Fact]
    public void ThePublisherFindsSettingsKeptUnderItsNameButNotItsOtherPrograms()
    {
        var software = _sb.CreateKey("Software");
        _sb.CreateKey(@"Software\Contoso Labs\Old Tool", ("x", 1));
        _sb.CreateKey(@"Software\Contoso Labs\New Tool", ("x", 1));
        var env = new ScanEnvironment { SoftwareRoots = [software] };
        List<string> Scan(string? publisher) => new LeftoverScanner(env, [], [])
            .Scan(ForcedUninstall.Resolve("Old Tool", null, [], publisher).Target!, ScanMode.Moderate).RegistryLeftovers.Select(n => n.Location).ToList();

        Assert.Empty(Scan(null));
        Assert.EndsWith(@"Contoso Labs\Old Tool", Assert.Single(Scan(" Contoso Labs ")));
    }

    [Fact]
    public void AMissingFolderIsReported() =>
        Assert.Contains("doesn't exist", ForcedUninstall.Resolve("Old Tool", Path.Combine(_t.Root, "gone"), []).Error);

    [Fact]
    public void AnUnlistedProgramIsFoundByNameAndFolderAndNothingElseIsOffered()
    {
        var folder = _t.Dir("ProgramFiles", "Old Tool");
        var exe = _t.File(@"ProgramFiles\Old Tool\oldtool.exe", "MZ");
        _t.File(@"AppData\Old Tool\settings.json", "{}");
        _t.File(@"AppData\Neighbour\keep.txt", "keep");
        var software = _sb.CreateKey("Software");
        _sb.CreateKey(@"Software\Old Tool", ("x", 1));
        _sb.CreateKey(@"Software\Neighbour", ("x", 1));
        var run = _sb.CreateKey("Run", ("OldTray", $"\"{exe}\" --tray"), ("Neighbour", @"C:\Neighbour\n.exe"));
        var env = new ScanEnvironment { SoftwareRoots = [software], RunKeys = [run], ProgramFilesRoots = [Path.Combine(_t.Root, "ProgramFiles")], UserDataRoots = [Path.Combine(_t.Root, "AppData")] };

        var target = ForcedUninstall.Resolve("Old Tool", folder, [P("Neighbour")]).Target!;
        Assert.Equal([exe], target.Executables);
        var result = new LeftoverScanner(env, [], []).Scan(target, ScanMode.Moderate);
        var found = result.RegistryLeftovers.Concat(result.Files.Where(f => f.IsCreated)).Select(n => n.Location).ToList();

        Assert.Contains(found, l => l.EndsWith(@"Software\Old Tool"));
        Assert.Contains(found, l => l.EndsWith("OldTray"));
        Assert.Contains(folder, found);
        Assert.Contains(Path.Combine(_t.Root, "AppData", "Old Tool"), found);
        Assert.DoesNotContain(found, l => l.Contains("Neighbour"));
    }
}
