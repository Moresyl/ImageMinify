using ImageMinify.Helpers;
using ImageMinify.Models;
using ImageMinify.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ImageMinify.Tests;

public sealed class VerifiedOutputsTests : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("ImageMinify-reuse-").FullName;
    private readonly ImageCompressor _engine = new(new(), new(), new(), new());
    private readonly CompressionOptions _options = new() { OutputFormat = "webp", SkipWhenLarger = false };
    private string Source => Path.Combine(_dir, "photo.bmp");

    public VerifiedOutputsTests() => WriteSource(Color.Red);

    [Theory]
    [InlineData("/new/file")]
    [InlineData(@"\new\file")]
    [InlineData(":copy")]
    public async Task InvalidSuffix_CannotRedirectOutput(string suffix)
    {
        var result = await _engine.CompressAsync(Source, _options with { Suffix = suffix });
        Assert.False(result.Success);
        Assert.Equal(Strings.Get("Str.Error.InvalidSuffix"), result.Error);
        Assert.Single(Directory.EnumerateFileSystemEntries(_dir));
    }

    private void WriteSource(Color color)
    {
        using var image = new Image<Rgba32>(48, 48, color);
        image.SaveAsBmp(Source);
    }

    [Theory]
    [InlineData(OutputMode.Suffix)]
    [InlineData(OutputMode.CustomFolder)]
    [InlineData(OutputMode.Subfolder)]
    public async Task Repeat_VerifiesBothFilesAndDoesNotDoubleCountSavings(OutputMode mode)
    {
        var options = _options with { OutputMode = mode, OutputFolder = Path.Combine(_dir, "output") };
        var first = await _engine.CompressAsync(Source, options);
        Assert.True(first.Success, first.Error);
        var before = File.GetLastWriteTimeUtc(first.CompressedPath);
        var second = await _engine.CompressAsync(Source, options);
        Assert.True(second.IsReused);
        Assert.True(second.CanPreview);
        Assert.Equal(first.CompressedPath, second.CompressedPath);
        Assert.Equal(before, File.GetLastWriteTimeUtc(first.CompressedPath));
        Assert.Single(Directory.GetFiles(_dir, "*.webp", SearchOption.AllDirectories));
        Assert.Equal(0, second.BytesSaved);
        var summary = CompressionSummary.FromResults(2, [first, second]);
        Assert.Equal(1, summary.ProcessedFiles);
        Assert.Equal(1, summary.ReusedFiles);
        Assert.Equal(first.BytesSaved, summary.BytesSaved);
        var report = Path.Combine(_dir, "report.csv");
        await ReportExporter.WriteCsvAsync(report, [second], summary);
        Assert.Contains(Strings.Get("Str.State.Reused"), await File.ReadAllTextAsync(report));
    }

    [Fact]
    public async Task ChangedSource_WithIdenticalLengthAndTimestampIsEncodedAgain()
    {
        var stamp = File.GetLastWriteTimeUtc(Source);
        var first = await _engine.CompressAsync(Source, _options);
        WriteSource(Color.Blue);
        File.SetLastWriteTimeUtc(Source, stamp);
        var second = await _engine.CompressAsync(Source, _options);
        Assert.Equal(first.OriginalSize, second.OriginalSize);
        Assert.False(second.IsReused);
        Assert.True(second.Success, second.Error);
        Assert.NotEqual(first.CompressedPath, second.CompressedPath);
        Assert.NotEqual(File.ReadAllBytes(first.CompressedPath), File.ReadAllBytes(second.CompressedPath));
    }

    [Fact]
    public async Task ChangedOutput_WithIdenticalLengthAndTimestampIsPreserved()
    {
        var first = await _engine.CompressAsync(Source, _options);
        var stamp = File.GetLastWriteTimeUtc(first.CompressedPath);
        var altered = File.ReadAllBytes(first.CompressedPath);
        altered[^1] ^= 1;
        File.WriteAllBytes(first.CompressedPath, altered);
        File.SetLastWriteTimeUtc(first.CompressedPath, stamp);
        var second = await _engine.CompressAsync(Source, _options);
        Assert.True(second.Success, second.Error);
        Assert.False(second.IsReused);
        Assert.NotEqual(first.CompressedPath, second.CompressedPath);
        Assert.Equal(altered, File.ReadAllBytes(first.CompressedPath));
    }

    [Fact]
    public async Task MissingOutput_RecreatedThenReusable()
    {
        var first = await _engine.CompressAsync(Source, _options);
        File.Delete(first.CompressedPath);
        var second = await _engine.CompressAsync(Source, _options);
        Assert.False(second.IsReused);
        Assert.True(File.Exists(second.CompressedPath));
        Assert.True((await _engine.CompressAsync(Source, _options)).IsReused);
    }

    [Fact]
    public async Task NewSession_ChangedSettingsAndOptOutNeverReuse()
    {
        var first = await _engine.CompressAsync(Source, _options);
        var other = new ImageCompressor(new(), new(), new(), new());
        var results = new[]
        {
            await other.CompressAsync(Source, _options),
            await _engine.CompressAsync(Source, _options with { Quality = 75 }),
            await _engine.CompressAsync(Source, _options with { ReuseUnchanged = false }),
            await _engine.CompressAsync(Source, _options with { Suffix = "_mobile" }),
        };
        Assert.All(results, r =>
        {
            Assert.True(r.Success, r.Error);
            Assert.False(r.IsReused);
            Assert.NotEqual(first.CompressedPath, r.CompressedPath);
        });
    }

    [Fact]
    public async Task Overwrite_AlwaysReencodes()
    {
        var options = _options with { OutputMode = OutputMode.Overwrite };
        for (int i = 0; i < 2; i++)
        {
            var result = await _engine.CompressAsync(Source, options);
            Assert.True(result.Success, result.Error);
            Assert.False(result.IsReused);
            Assert.Equal(Source, result.CompressedPath);
        }
    }

    [Fact]
    public async Task Batch_RetryProcessesOnlyChangedFiles()
    {
        var other = Path.Combine(_dir, "second.bmp");
        File.Copy(Source, other);
        var (first, _) = await _engine.CompressBatchAsync([Source, other], _options);
        WriteSource(Color.Green);
        var (results, summary) = await _engine.CompressBatchAsync([Source, other], _options);
        Assert.Equal(1, summary.ReusedFiles);
        Assert.Equal(1, summary.ProcessedFiles);
        Assert.False(results[0].IsReused);
        Assert.Equal(first[1].CompressedPath, results[1].CompressedPath);
    }

    [Fact]
    public void RecursiveScan_DoesNotReimportNestedDestinationOrSkipItsSibling()
    {
        var output = Directory.CreateDirectory(Path.Combine(_dir, "out")).FullName;
        var sibling = Directory.CreateDirectory(Path.Combine(_dir, "outdoor")).FullName;
        File.Copy(Source, Path.Combine(output, "export.png"));
        File.Copy(Source, Path.Combine(sibling, "other.png"));
        var options = _options with { OutputMode = OutputMode.CustomFolder, OutputFolder = output, Recursive = true };
        var files = _engine.Expand([_dir], options);
        Assert.Equal(2, files.Count);
        Assert.Contains(Path.Combine(sibling, "other.png"), files);
        Assert.Single(_engine.Expand([output], options));
    }

    [Fact]
    public void CancelledScan_StopsBeforeEnumeration()
    {
        Assert.Throws<OperationCanceledException>(() => _engine.Expand([_dir], _options, new CancellationToken(true)));
    }

    public void Dispose() => Directory.Delete(_dir, recursive: true);
}
