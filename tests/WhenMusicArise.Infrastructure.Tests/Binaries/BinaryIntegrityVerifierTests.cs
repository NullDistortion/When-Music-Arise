using WhenMusicArise.Infrastructure.Binaries;

namespace WhenMusicArise.Infrastructure.Tests.Binaries;

public sealed class BinaryIntegrityVerifierTests : IDisposable
{
    private readonly string _temporaryDirectory = Path.Combine(
        Path.GetTempPath(),
        "when-music-arise-tests",
        Guid.NewGuid().ToString("N"));

    private readonly BinaryIntegrityVerifier _verifier = new();

    [Fact]
    public async Task Valid_sha256_promotes_the_file_and_assigns_execute_permissions_on_unix()
    {
        Directory.CreateDirectory(_temporaryDirectory);
        var temporaryFile = Path.Combine(_temporaryDirectory, "yt-dlp.download.tmp");
        var destinationFile = Path.Combine(_temporaryDirectory, "bin", "yt-dlp");

        await File.WriteAllTextAsync(temporaryFile, "verified binary");
        var expectedHash = await BinaryIntegrityVerifier.ComputeSha256Async(temporaryFile);

        var result = await _verifier.VerifyAndPromoteAsync(
            temporaryFile,
            destinationFile,
            expectedHash);

        Assert.True(result.Succeeded, result.ErrorMessage);
        Assert.Equal(expectedHash, result.Sha256);
        Assert.False(File.Exists(temporaryFile));
        Assert.True(File.Exists(destinationFile));
        Assert.Equal("verified binary", await File.ReadAllTextAsync(destinationFile));

        if (!OperatingSystem.IsWindows())
        {
            var mode = File.GetUnixFileMode(destinationFile);
            Assert.True(mode.HasFlag(UnixFileMode.UserExecute));
            Assert.True(mode.HasFlag(UnixFileMode.GroupExecute));
            Assert.True(mode.HasFlag(UnixFileMode.OtherExecute));
        }
    }

    [Fact]
    public async Task Altered_file_is_deleted_and_preserves_the_current_binary()
    {
        Directory.CreateDirectory(_temporaryDirectory);
        var temporaryFile = Path.Combine(_temporaryDirectory, "yt-dlp.download.tmp");
        var destinationFile = Path.Combine(_temporaryDirectory, "yt-dlp.exe");

        await File.WriteAllTextAsync(temporaryFile, "altered binary");
        await File.WriteAllTextAsync(destinationFile, "current binary");

        // Hash válido sintácticamente pero distinto del contenido descargado.
        var expectedHash = new string('a', 64);

        var result = await _verifier.VerifyAndPromoteAsync(
            temporaryFile,
            destinationFile,
            expectedHash);

        Assert.False(result.Succeeded);
        Assert.NotNull(result.ErrorMessage);
        Assert.Contains("SHA-256", result.ErrorMessage, StringComparison.Ordinal);
        Assert.False(File.Exists(temporaryFile));
        Assert.Equal("current binary", await File.ReadAllTextAsync(destinationFile));
    }

    [Fact]
    public void FindExpectedHash_supports_standard_and_binary_mode_lines()
    {
        var hash = new string('b', 64);
        var checksums = $"""
            {new string('c', 64)}  yt-dlp
            {hash} *yt-dlp.exe
            {new string('d', 64)}  yt-dlp_linux
            """;

        Assert.Equal(
            hash,
            BinaryIntegrityVerifier.FindExpectedHash(checksums, "yt-dlp.exe"));
        Assert.Equal(
            new string('c', 64),
            BinaryIntegrityVerifier.FindExpectedHash(checksums, "yt-dlp"));
        Assert.Null(BinaryIntegrityVerifier.FindExpectedHash(checksums, "missing.exe"));
    }

    [Fact]
    public void FindExpectedHash_ignores_invalid_hashes_and_blank_lines()
    {
        var checksums = """

            # comentario
            not-a-hash  yt-dlp.exe

            """;

        Assert.Null(BinaryIntegrityVerifier.FindExpectedHash(checksums, "yt-dlp.exe"));
    }

    [Fact]
    public async Task Invalid_expected_hash_is_rejected_and_does_not_create_the_destination()
    {
        Directory.CreateDirectory(_temporaryDirectory);
        var temporaryFile = Path.Combine(_temporaryDirectory, "yt-dlp.download.tmp");
        var destinationFile = Path.Combine(_temporaryDirectory, "yt-dlp");
        await File.WriteAllTextAsync(temporaryFile, "downloaded");

        var result = await _verifier.VerifyAndPromoteAsync(
            temporaryFile,
            destinationFile,
            "not-a-sha256");

        Assert.False(result.Succeeded);
        Assert.False(File.Exists(destinationFile));
        Assert.False(File.Exists(temporaryFile));
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_temporaryDirectory))
            {
                Directory.Delete(_temporaryDirectory, recursive: true);
            }
        }
        catch (IOException)
        {
            // La limpieza no debe ocultar el resultado de la prueba.
        }
    }
}
