using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Xunit;

namespace StardewTweaks.Tests;

public class NoSaveFilesTests
{
    // A Stardew save slot is a folder named <Farmer>_<id> holding a file of the same name and SaveGameInfo,
    // each with an optional _old backup beside it.
    private static readonly Regex SlotName = new(@"^.+_\d+$");

    [Fact]
    public void NoGameSaveIsTracked()
    {
        string root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, ".git")) && !Directory.Exists(Path.Combine(root, ".git")))
            root = Path.GetDirectoryName(root) ?? throw new InvalidOperationException("repository root not found");

        using Process git = Process.Start(new ProcessStartInfo("git", "-c core.quotePath=false ls-files -z")
        {
            WorkingDirectory = root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        })!;
        string[] tracked = git.StandardOutput.ReadToEnd().Split('\0', StringSplitOptions.RemoveEmptyEntries);
        string error = git.StandardError.ReadToEnd();
        git.WaitForExit();

        Assert.True(git.ExitCode == 0, $"git ls-files failed: {error}");
        Assert.NotEmpty(tracked);
        Assert.DoesNotContain(tracked, IsSaveFile);
        Assert.DoesNotContain(tracked, path => HoldsSaveXml(Path.Combine(root, path)));
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\"?><SaveGame xmlns:xsi=\"x\">", true)]
    [InlineData("\ufeff<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<Farmer>", true)]
    [InlineData("<SaveGame>", true)]
    [InlineData("<html><body>SaveGame</body></html>", false)]
    [InlineData("plain text", false)]
    public void RecognisesSaveXmlHeads(string head, bool expected) => Assert.Equal(expected, IsSaveXml(head));

    private static bool HoldsSaveXml(string file)
    {
        var info = new FileInfo(file);
        if (!info.Exists || info.Length > 50_000_000)
            return false;
        using FileStream stream = info.OpenRead();
        var buffer = new byte[512];
        int read = stream.Read(buffer, 0, buffer.Length);
        return IsSaveXml(Encoding.UTF8.GetString(buffer, 0, read));
    }

    private static bool IsSaveXml(string head) => Regex.IsMatch(head, @"^\ufeff?\s*(<\?xml[^>]*\?>\s*)?<(SaveGame|Farmer)[\s>/]");

    [Theory]
    [InlineData("Saves/Alex_123456789/Alex_123456789", true)]
    [InlineData("Saves/Alex_123456789/Alex_123456789_old", true)]
    [InlineData("x/Alex_1/SaveGameInfo", true)]
    [InlineData("x/Alex_1/SaveGameInfo_old", true)]
    [InlineData("Saves/J\u00f6e_7/J\u00f6e_7", true)]
    [InlineData("tests/fixtures/save/a", true)]
    [InlineData("assets/Factory.png", false)]
    [InlineData("docs/docs", false)]
    [InlineData("README.md", false)]
    public void RecognisesSaveFiles(string path, bool expected) => Assert.Equal(expected, IsSaveFile(path));

    private static bool IsSaveFile(string path)
    {
        string name = StripBackup(Path.GetFileName(path));
        string parent = Path.GetFileName(Path.GetDirectoryName(path) ?? "");
        return path.StartsWith("tests/fixtures/save", StringComparison.Ordinal)
            || name == "SaveGameInfo"
            || (name == parent && SlotName.IsMatch(name));
    }

    private static string StripBackup(string name) => name.EndsWith("_old", StringComparison.Ordinal) ? name[..^4] : name;
}
