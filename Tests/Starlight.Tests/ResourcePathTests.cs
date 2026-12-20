using Starlight.Game.Resources;
using Xunit;

namespace Starlight.Tests;

public sealed class ResourcePathTests : IDisposable
{
    private readonly string _root =
        Directory.CreateTempSubdirectory("starlight-resources-").FullName;

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void Resolve_PrefersAFolderThatIsThere()
    {
        var folder = Path.Combine(_root, "resources");
        Directory.CreateDirectory(folder);
        File.WriteAllText(folder + ".zip", "");

        Assert.Equal(folder, Resources.Resolve(folder));
    }

    [Fact]
    public void Resolve_FallsBackToTheArchiveOfTheSameName()
    {
        var folder = Path.Combine(_root, "resources");
        var archive = folder + ".zip";
        File.WriteAllText(archive, "");

        Assert.Equal(archive, Resources.Resolve(folder));
    }

    [Fact]
    public void Resolve_TakesAnExplicitArchive()
    {
        var archive = Path.Combine(_root, "packed.zip");
        File.WriteAllText(archive, "");

        Assert.Equal(archive, Resources.Resolve(archive));
    }

    [Fact]
    public void Resolve_DoesNotInventASecondExtension()
    {
        File.WriteAllText(Path.Combine(_root, "packed.zip.zip"), "");

        Assert.Null(Resources.Resolve(Path.Combine(_root, "packed.zip")));
    }

    [Fact]
    public void Resolve_ReportsNothingWhenNeitherExists() =>
        Assert.Null(Resources.Resolve(Path.Combine(_root, "absent")));
}
