using System.Text.RegularExpressions;

namespace Weft.Core.Tests.Shared;

/// <summary>
/// Classes aren't cut into partial files by area: one that grows too big is split by responsibility into a new
/// class. A <c>partial</c> is allowed only where a source generator needs it (<c>[LoggerMessage]</c>,
/// <c>[GeneratedRegex]</c>, <c>[JsonSerializable]</c>), in the same file. EF Core migrations are generated and not scanned.
/// </summary>
public partial class NoPartialsTests
{
    [Test]
    public async Task Only_source_generators_need_partial_types()
    {
        var root = FindRoot();
        var partials = Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .Where(path => !path.StartsWith("src/Weft.Core.Tests/", StringComparison.Ordinal))
            .Where(path => !path.Contains("/bin/", StringComparison.Ordinal)
                && !path.Contains("/obj/", StringComparison.Ordinal)
                && !path.Contains("/Migrations/", StringComparison.Ordinal))
            .Where(path =>
            {
                var text = File.ReadAllText(Path.Combine(root, path));
                return PartialType().IsMatch(text)
                    && !text.Contains("[LoggerMessage", StringComparison.Ordinal)
                    && !text.Contains("[GeneratedRegex", StringComparison.Ordinal)
                    && !text.Contains("[JsonSerializable", StringComparison.Ordinal);
            })
            .ToList();

        await Assert.That(partials).IsEmpty()
            .Because("split a big class by responsibility into a new class, never into partial files "
                + "(CONTRIBUTING.md, \"Where things go\")");
    }

    [GeneratedRegex(@"\bpartial\s+(class|record|struct)\b")]
    private static partial Regex PartialType();

    private static string FindRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "src", "Weft.slnx")))
            {
                return dir.FullName;
            }
        }

        throw new InvalidOperationException("src/Weft.slnx wasn't found above the test folder.");
    }
}
