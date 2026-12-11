using WhenMusicArise.Infrastructure.Configuration;

namespace WhenMusicArise.Infrastructure.Tests.Configuration;

public sealed class ConfigPathResolverTests : IDisposable
{
    private readonly string _rootDirectory;
    private readonly string _defaultDirectory;
    private readonly string _pointerDirectory;
    private readonly string _environmentDirectory;

    private string? _environmentValue;

    public ConfigPathResolverTests()
    {
        _rootDirectory = Path.Combine(
            Path.GetTempPath(),
            "when-music-arise-tests",
            Guid.NewGuid().ToString("N"));

        _defaultDirectory = Path.Combine(_rootDirectory, "default-config");
        _pointerDirectory = Path.Combine(_rootDirectory, "redirected-config");
        _environmentDirectory = Path.Combine(_rootDirectory, "environment-config");

        Directory.CreateDirectory(_rootDirectory);
    }

    [Fact]
    public async Task ResolveActiveDirectory_prefers_environment_variable()
    {
        // Arrange: puntero apuntando a otra carpeta y variable de entorno definida.
        var resolver = CreateResolver();
        await resolver.SetActiveDirectoryAsync(_pointerDirectory);
        _environmentValue = _environmentDirectory;

        // Act
        var activeDirectory = await resolver.ResolveActiveDirectoryAsync();

        // Assert
        Assert.Equal(Path.GetFullPath(_environmentDirectory), activeDirectory);
        Assert.True(Directory.Exists(activeDirectory));
    }

    [Fact]
    public async Task ResolveActiveDirectory_uses_pointer_when_environment_is_empty()
    {
        var resolver = CreateResolver();
        _environmentValue = "   ";
        await resolver.SetActiveDirectoryAsync(_pointerDirectory);

        var activeDirectory = await resolver.ResolveActiveDirectoryAsync();

        Assert.Equal(Path.GetFullPath(_pointerDirectory), activeDirectory);
        Assert.Equal(
            Path.GetFullPath(_pointerDirectory),
            (await File.ReadAllTextAsync(resolver.PointerFilePath)).Trim());
    }

    [Fact]
    public async Task ResolveActiveDirectory_uses_os_default_when_no_override_exists()
    {
        var resolver = CreateResolver();
        _environmentValue = null;

        var activeDirectory = await resolver.ResolveActiveDirectoryAsync();

        Assert.Equal(Path.GetFullPath(_defaultDirectory), activeDirectory);
        Assert.True(Directory.Exists(activeDirectory));
    }

    [Fact]
    public async Task SetActiveDirectory_writes_pointer_inside_default_directory()
    {
        var resolver = CreateResolver();

        var activeDirectory = await resolver.SetActiveDirectoryAsync(_pointerDirectory);

        Assert.Equal(Path.GetFullPath(_pointerDirectory), activeDirectory);
        Assert.True(Directory.Exists(activeDirectory));
        Assert.True(File.Exists(resolver.PointerFilePath));
        Assert.Equal(
            Path.GetFullPath(_defaultDirectory),
            Path.GetDirectoryName(resolver.PointerFilePath));
    }

    [Fact]
    public async Task ResetToDefault_removes_pointer_and_returns_default_directory()
    {
        var resolver = CreateResolver();
        _environmentValue = null;
        await resolver.SetActiveDirectoryAsync(_pointerDirectory);

        var activeDirectory = await resolver.ResetToDefaultAsync();

        Assert.Equal(Path.GetFullPath(_defaultDirectory), activeDirectory);
        Assert.False(File.Exists(resolver.PointerFilePath));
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

    private SystemConfigPathResolver CreateResolver() =>
        new(() => _environmentValue, _defaultDirectory);
}
