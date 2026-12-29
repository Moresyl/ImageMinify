using System.Buffers;
using System.Security.Cryptography;
using ImageMinify.Models;

namespace ImageMinify.Services;

/// <summary>
/// Session-only index. No image data or file fingerprints are persisted. An entry
/// is a hint, never permission to overwrite a file or trust a timestamp.
/// </summary>
internal sealed class VerifiedOutputs
{
    private const int Capacity = 4096;
    private readonly Lock _gate = new();
    private readonly Dictionary<Key, Entry> _entries = [];
    private readonly Queue<Key> _order = new();

    internal readonly record struct Key(string Source, string Destination, CompressionOptions Options);
    private sealed record Entry(byte[] SourceHash, byte[] OutputHash, CompressionResult Result);

    public void Remember(Key key, byte[] sourceHash, byte[] outputHash, CompressionResult result)
    {
        lock (_gate)
        {
            if (!_entries.ContainsKey(key))
            {
                if (_entries.Count >= Capacity) _entries.Remove(_order.Dequeue());
                _order.Enqueue(key);
            }
            _entries[key] = new Entry(sourceHash, outputHash, result);
        }
    }

    public CompressionResult? Find(Key key, byte[] sourceHash, CancellationToken ct)
    {
        Entry? entry;
        lock (_gate) _entries.TryGetValue(key, out entry);
        if (entry is null || !sourceHash.AsSpan().SequenceEqual(entry.SourceHash)) return null;

        // Do all disk I/O outside the lock so a slow disk cannot serialize a batch.
        try
        {
            using var output = File.OpenRead(entry.Result.CompressedPath);
            if (output.Length == entry.Result.CompressedSize &&
                Hash(output, ct).AsSpan().SequenceEqual(entry.OutputHash))
                return entry.Result;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Removed or locked output. The normal collision-safe write will choose a free name.
        }
        return null;
    }

    public static byte[] Hash(Stream stream, CancellationToken ct)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var buffer = ArrayPool<byte>.Shared.Rent(128 * 1024);
        try
        {
            while (true)
            {
                ct.ThrowIfCancellationRequested();
                var count = stream.Read(buffer, 0, buffer.Length);
                if (count == 0) return hash.GetHashAndReset();
                hash.AppendData(buffer, 0, count);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
