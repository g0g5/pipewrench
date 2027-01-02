using System.Buffers;

namespace Pipewrench.Assets;

internal readonly record struct PackageBlock(long Offset, long Stored, long Decoded)
{
    public PackageBlock(long offset, long size) : this(offset, size, size) { }

    public bool Fits(long start, long end) =>
        Offset >= start && Stored >= 0 && Stored <= end - Offset &&
        (Stored == Decoded || Stored > 0 && Stored <= Array.MaxLength && Decoded > 0 && Decoded <= Array.MaxLength);
}

internal sealed record PackageEntry(string Name, List<PackageBlock> Blocks, string? Volume = null,
    long PreloadOffset = 0, int PreloadSize = 0, Func<long, byte[]>? Generate = null);

internal sealed class PackageArchive(long dataEnd, long dataStart = 0)
{
    public List<PackageEntry> Entries { get; } = [];
    public long DataStart { get; } = dataStart;
    public long DataEnd { get; } = dataEnd;

    // Also used by upack's dry run, which never decodes or generates content.
    public long ValidateEntry(PackageEntry entry, Stream directory, Stream data, long maxDecodedBytes,
        CancellationToken token)
    {
        long start = entry.Volume == null ? DataStart : 0;
        long end = entry.Volume == null ? Math.Min(DataEnd, data.Length) : data.Length;
        long size = entry.PreloadSize;
        if (size < 0 || size > maxDecodedBytes || size != 0 &&
            !new PackageBlock(entry.PreloadOffset, size).Fits(0, Math.Min(DataStart, directory.Length)))
            throw new InvalidDataException($"Invalid or oversized preload for {entry.Name}.");
        foreach (var block in entry.Blocks)
        {
            token.ThrowIfCancellationRequested();
            if (!block.Fits(start, end))
                throw new InvalidDataException($"Invalid or truncated data for {entry.Name}.");
            if (block.Decoded > maxDecodedBytes - size)
                throw new InvalidDataException($"Decoded size of {entry.Name} exceeds {maxDecodedBytes} bytes.");
            size += block.Decoded;
        }
        return size;
    }

    // Streams are owned by the caller. Embedded data shares the directory stream.
    public void CopyEntry(PackageEntry entry, Stream directory, Stream data, Stream output,
        long maxDecodedBytes, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        ValidateEntry(entry, directory, data, maxDecodedBytes, token);
        if (entry.Generate != null)
        {
            byte[] generated = entry.Generate(maxDecodedBytes);
            token.ThrowIfCancellationRequested();
            if (generated.LongLength > maxDecodedBytes)
                throw new InvalidDataException($"Generated content of {entry.Name} exceeds {maxDecodedBytes} bytes.");
            output.Write(generated);
            return;
        }

        byte[] buffer = ArrayPool<byte>.Shared.Rent(65536);
        try
        {
            if (entry.PreloadSize != 0)
                Copy(directory, entry.PreloadOffset, entry.PreloadSize);
            foreach (var block in entry.Blocks)
            {
                token.ThrowIfCancellationRequested();
                if (block.Stored == block.Decoded)
                    Copy(data, block.Offset, block.Stored);
                else
                    Lzham.Decode(data, block, output, token);
            }
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException($"Truncated data for {entry.Name}.", ex);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }

        void Copy(Stream source, long offset, long length)
        {
            source.Position = offset;
            while (length > 0)
            {
                token.ThrowIfCancellationRequested();
                int size = (int)Math.Min(length, buffer.Length);
                source.ReadExactly(buffer, 0, size);
                output.Write(buffer, 0, size);
                length -= size;
            }
        }
    }
}
