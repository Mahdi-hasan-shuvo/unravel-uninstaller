using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Unravel.App.Infrastructure;
using Unravel.Core.Leftovers;
using Unravel.Core.Programs;

namespace Unravel.App.Dialogs;

/// <summary>Asks which program to remove without its own uninstaller, and shows why a name or folder can't be used.</summary>
public sealed class ForcedUninstallDialog : Window
{
    private readonly TextBox _name = new();
    private readonly TextBox _folder = new();
    private readonly TextBox _publisher = new();
    private readonly TextBlock _error = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 12, 0, 0), Visibility = Visibility.Collapsed };

    public ForcedUninstallRequest? Request { get; private set; }

    public ForcedUninstallDialog(IReadOnlyCollection<InstalledProgram> programs, InstalledProgram? selected)
    {
        Title = "Forced uninstall";
        Width = 560;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        SetResourceReference(BackgroundProperty, "SurfaceBrush");
        SetResourceReference(ForegroundProperty, "TextBrush");
        FontFamily = (FontFamily)FindResource("UiFont");
        FontSize = 13;
        ThemeManager.ApplyChrome(this);

        AutomationProperties.SetAutomationId(_name, "ForcedName");
        AutomationProperties.SetAutomationId(_folder, "ForcedFolder");
        AutomationProperties.SetAutomationId(_error, "ForcedError");
        AutomationProperties.SetAutomationId(_publisher, "ForcedPublisher");
        AutomationProperties.SetName(_publisher, "Publisher");
        AutomationProperties.SetName(_name, "Program name");
        AutomationProperties.SetName(_folder, "Program folder");
        _error.SetResourceReference(TextBlock.ForegroundProperty, "DangerBrush");
        _name.Text = selected?.DisplayName ?? "";
        _folder.Text = selected?.ResolvedInstallFolder ?? "";
        _publisher.Text = selected?.Publisher ?? "";
        foreach (var box in new[] { _name, _folder, _publisher }) box.TextChanged += (_, _) => _error.Visibility = Visibility.Collapsed;

        TextBlock Label(string text, double top) => new() { Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, top, 0, 6) };
        TextBlock Hint(string text, double top)
        {
            var t = new TextBlock { Text = text, FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, top, 0, 0) };
            t.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
            return t;
        }
        var browse = new Button { Content = "Browse…", Margin = new Thickness(8, 0, 0, 0) };
        browse.Click += (_, _) =>
        {
            var d = new OpenFolderDialog { Title = "Choose the program's own folder" };
            if (d.ShowDialog(this) == true) _folder.Text = d.FolderName;
        };
        var folderRow = new DockPanel();
        DockPanel.SetDock(browse, Dock.Right);
        folderRow.Children.Add(browse);
        folderRow.Children.Add(_folder);

        var form = new StackPanel { Margin = new Thickness(24, 20, 24, 16) };
        form.Children.Add(Hint("Use this only when a program's own uninstaller is missing or doesn't work. Unravel skips it and looks for the program's files and registry entries. Nothing is deleted until you review it.", 0));
        form.Children.Add(Label("Program name", 16));
        form.Children.Add(_name);
        form.Children.Add(Label("Program folder (optional)", 14));
        form.Children.Add(folderRow);
        form.Children.Add(Label("Publisher (optional)", 14));
        form.Children.Add(_publisher);
        form.Children.Add(Hint("Many programs keep settings under their publisher's name. For a program that is still in the list, Unravel uses the folder and publisher Windows recorded.", 6));
        form.Children.Add(_error);

        var ok = new Button { Content = "Continue", Style = (Style)FindResource("PrimaryButton"), MinWidth = 90, IsDefault = true };
        ok.Click += (_, _) =>
        {
            // An unchanged selection stays exact even when two listed programs share a name.
            var request = selected is { Kind: not ProgramKind.SystemComponent } && _name.Text.Trim() == selected.DisplayName.Trim()
                ? new ForcedUninstallRequest(Program: selected)
                : ForcedUninstall.Resolve(_name.Text, _folder.Text, programs, _publisher.Text);
            if (request.Error is not null)
            {
                _error.Text = request.Error;
                _error.Visibility = Visibility.Visible;
                return;
            }
            Request = request;
            DialogResult = true;
        };
        var cancel = new Button { Content = "Cancel", MinWidth = 90, IsCancel = true, Margin = new Thickness(8, 0, 0, 0) };
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);
        var footer = new Border { Padding = new Thickness(24, 14, 24, 14), Child = buttons };
        footer.SetResourceReference(Border.BackgroundProperty, "SurfaceAltBrush");
        var root = new DockPanel();
        DockPanel.SetDock(footer, Dock.Bottom);
        root.Children.Add(footer);
        root.Children.Add(form);
        Content = root;
        Loaded += (_, _) => { _name.Focus(); _name.SelectAll(); };
    }
}
