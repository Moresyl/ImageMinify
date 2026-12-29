using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using ImageMinify.Models;
using ImageMinify.Services;
using ImageMinify.Tests;
using ImageMinify.ViewModels;

// Run in Release with the path to Assets/img.png. Timings exclude setup, output
// validation and teardown. Use the same machine and input for both revisions.
var sample = Path.GetFullPath(args.Single());
var directory = Directory.CreateTempSubdirectory("ImageMinify-bench-");
try
{
    var files = Enumerable.Range(0, 10000).Select(i => Path.Combine(directory.FullName, $"{i}.png")).ToArray();
    foreach (var path in files) File.WriteAllBytes(path, []);
    var engine = new ImageCompressor(new(), new(), new(), new());
    var settings = new SettingsService(new InMemorySettingsStore());
    var imports = new List<double>();
    for (var i = 0; i <= 5; i++)
    {
        var vm = new MainViewModel(engine, settings, new UpdateService());
        var start = Stopwatch.GetTimestamp();
        vm.AddPaths(i == 0 ? files.Take(200) : files);
        if (i > 0) imports.Add(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        if (vm.Sources.Count != (i == 0 ? 200 : files.Length)) throw new Exception("Import count mismatch");
        await vm.ShutdownAsync();
    }
    Print("AddPaths 10,000", imports);
    var options = new CompressionOptions
    {
        OutputMode = OutputMode.CustomFolder, OutputFolder = directory.FullName,
        OutputFormat = "webp", Quality = 82, SkipWhenLarger = false
    };
    var runs = new List<double>();
    byte[]? digest = null;
    for (var i = 0; i <= 7; i++)
    {
        var start = Stopwatch.GetTimestamp();
        var result = await engine.CompressAsync(sample, options);
        var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        if (!result.Success) throw new Exception(result.Error);
        var hash = SHA256.HashData(File.ReadAllBytes(result.CompressedPath));
        digest ??= hash;
        if (!digest.SequenceEqual(hash)) throw new Exception("Output mismatch");
        if (i > 0) runs.Add(elapsed);
    }
    Print("Unchanged PNG to WebP", runs);
    Console.WriteLine(Convert.ToHexString(digest!));
}
finally
{
    directory.Delete(recursive: true);
}

static void Print(string name, List<double> values) =>
    Console.WriteLine($"{name} median {values.Order().ElementAt(values.Count / 2):F3} ms ({string.Join(", ", values.Select(ms => ms.ToString("F3")))})");
