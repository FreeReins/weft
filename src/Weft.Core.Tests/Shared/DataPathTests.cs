using Microsoft.Extensions.Configuration;

namespace Weft.Core.Tests.Shared;

/// <summary>
/// Where Weft looks for its files: what it ships next to the app, and what it writes under Data:Root, so the
/// container image keeps its data in one folder.
/// </summary>
public class DataPathTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "weft-data");

    private static IConfiguration Settings(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(pair => new KeyValuePair<string, string?>(pair.Key, pair.Value)))
            .Build();

    [Test]
    public async Task Without_a_data_root_what_Weft_writes_goes_in_the_app_folder()
    {
        var backups = CoreRegistration.StoragePath(Settings(), "Data:Backups", "backups");

        await Assert.That(backups).IsEqualTo(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "backups")));
    }

    [Test]
    public async Task What_Weft_writes_goes_under_the_data_root()
    {
        var settings = Settings(("Data:Root", Root));

        await Assert.That(CoreRegistration.StoragePath(settings, "Data:Backups", "backups")).IsEqualTo(Path.Combine(Root, "backups"));
        await Assert.That(CoreRegistration.StoragePath(settings, "Data:SessionKeys", "keys")).IsEqualTo(Path.Combine(Root, "keys"));
    }

    [Test]
    public async Task A_relative_setting_is_relative_to_the_data_root_and_a_full_path_is_used_as_it_is()
    {
        var elsewhere = Path.Combine(Path.GetTempPath(), "elsewhere");
        var settings = Settings(("Data:Root", Root), ("Data:Backups", "nightly"), ("Data:SessionKeys", elsewhere));

        await Assert.That(CoreRegistration.StoragePath(settings, "Data:Backups", "backups")).IsEqualTo(Path.Combine(Root, "nightly"));
        await Assert.That(CoreRegistration.StoragePath(settings, "Data:SessionKeys", "keys")).IsEqualTo(elsewhere);
    }

    [Test]
    public async Task A_relative_data_root_is_relative_to_the_app_folder()
    {
        var root = CoreRegistration.DataRoot(Settings(("Data:Root", "Weft-data")));

        await Assert.That(root).IsEqualTo(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "Weft-data")));
    }
}
