using System.Text.RegularExpressions;

namespace AgTerm.Xterm.Tests;

// "Reload terminal view" boots a new page while the settings subscription, and with it
// ArmHotkeysAsync, stays from the first page. Hotkey handlers attached there reached only the
// first page, and the manifest of a later keymap.reload went to the closed one.
public sealed class HotkeyPageWiringSourceTests
{
    private static readonly string[] HotkeyEvents =
    [
        "KeyboardShortcutsRequested",
        "BuiltinHotkeyPressed",
        "SwitcherKeyPressed",
        "CustomCommandPressed",
    ];

    [Fact]
    public void Every_booted_page_gets_the_hotkey_handlers()
    {
        var source = Window();
        var boot = Method(source, @"private async Task<XtermPage> BootPageAsync\(\)");
        var arm = Method(source, @"private async Task ArmHotkeysAsync\(LiveControlHost host\)");
        foreach (var name in HotkeyEvents)
        {
            Assert.Contains($"page.{name} +=", boot, StringComparison.Ordinal);
            Assert.DoesNotContain($"{name} +=", arm, StringComparison.Ordinal);
            Assert.Single(Regex.Matches(source, $@"\.{name} \+="));
        }
    }

    [Fact]
    public void A_reloaded_keymap_is_published_to_the_current_page()
    {
        var arm = Method(Window(), @"private async Task ArmHotkeysAsync\(LiveControlHost host\)");
        var local = Regex.Match(arm, @"async Task ArmAsync\([^)]*\)\s*\{.*?\n        \}", RegexOptions.Singleline);
        Assert.True(local.Success, "ArmHotkeysAsync must keep its ArmAsync local function.");
        Assert.Contains("await _pageTask", local.Value, StringComparison.Ordinal);
        Assert.DoesNotContain("await _pageTask", arm[..local.Index], StringComparison.Ordinal);
    }

    private static string Method(string source, string signature)
    {
        var match = Regex.Match(source, signature + @"\s*\{.*?\n    \}", RegexOptions.Singleline);
        Assert.True(match.Success, $"method not found: {signature}");
        return match.Value;
    }

    private static string Window() => File.ReadAllText(Path.Combine(
        FindRepoRoot(), "src", "AgTerm.App", "MainWindow.xaml.cs"));

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "AgTerm.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("repo root not found");
    }
}
