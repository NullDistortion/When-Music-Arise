using WhenMusicArise.Infrastructure.Downloads;

namespace WhenMusicArise.Infrastructure.Tests.Downloads;

public sealed class StagingWorkspaceManagerTests : IDisposable
{
    private readonly string _rootDirectory;
    private readonly StagingWorkspaceManager _manager = new();

    public StagingWorkspaceManagerTests()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            "when-music-arise-tests",
            Guid.NewGuid().ToString("N"));

        Directory.CreateDirectory(_rootDirectory);
    }

    [Fact]
    public async Task Create_creates_unique_workspaces_inside_staging()
    {
        await using var first = _manager.Create(_rootDirectory);
        await using var second = _manager.Create(_rootDirectory);

        Assert.True(Directory.Exists(first.WorkingDirectory));
        Assert.True(Directory.Exists(second.WorkingDirectory));
        Assert.NotEqual(first.WorkingDirectory, second.WorkingDirectory);

        var relativePath = Path.GetRelativePath(_rootDirectory, first.WorkingDirectory);
        Assert.StartsWith(
            StagingWorkspaceManager.StagingDirectoryName,
            relativePath,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task Promote_moves_file_and_resolves_name_collisions()
    {
        await using var workspace = _manager.Create(_rootDirectory);
        await File.WriteAllTextAsync(
            Path.Combine(_rootDirectory, "Song.mp3"),
            "existing");

        var firstSource = Path.Combine(workspace.WorkingDirectory, "Song.mp3");
        await File.WriteAllTextAsync(firstSource, "new");

        var firstDestination = workspace.Promote(firstSource);

        Assert.Equal(Path.Combine(_rootDirectory, "Song (1).mp3"), firstDestination);
        Assert.True(File.Exists(firstDestination));
        Assert.False(File.Exists(firstSource));

        var secondSource = Path.Combine(workspace.WorkingDirectory, "Song.mp3");
        await File.WriteAllTextAsync(secondSource, "newer");

        var secondDestination = workspace.Promote(secondSource);

        Assert.Equal(Path.Combine(_rootDirectory, "Song (2).mp3"), secondDestination);
        Assert.True(File.Exists(secondDestination));
    }

    [Fact]
    public async Task Promote_rejects_files_outside_the_workspace()
    {
        await using var workspace = _manager.Create(_rootDirectory);
        var outsideFile = Path.Combine(_rootDirectory, "outside.mp3");
        await File.WriteAllTextAsync(outsideFile, "outside");

        Assert.Throws<ArgumentException>(() => workspace.Promote(outsideFile));
    }

    [Fact]
    public async Task DisposeAsync_removes_partial_files_and_staging_root()
    {
        var workspace = _manager.Create(_rootDirectory);
        var workspaceDirectory = workspace.WorkingDirectory;
        await File.WriteAllTextAsync(
            Path.Combine(workspaceDirectory, "partial.part"),
            "partial");

        await workspace.DisposeAsync();

        Assert.False(Directory.Exists(workspaceDirectory));
        Assert.False(Directory.Exists(
            Path.Combine(_rootDirectory, StagingWorkspaceManager.StagingDirectoryName)));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_rootDirectory))
            {
                Directory.Delete(_rootDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // La limpieza de temporales no debe ocultar el resultado de la prueba.
        }
    }
}
