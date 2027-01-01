namespace Pipewrench.Assets;

internal readonly record struct PackageBlock(long Offset, long Stored, long Decoded)
{
    public PackageBlock(long offset, long size) : this(offset, size, size) { }

    public bool Fits(long start, long end) =>
        Offset >= start && Stored >= 0 && Stored <= end - Offset &&
        (Stored == Decoded || Stored > 0 && Stored <= Array.MaxLength && Decoded > 0 && Decoded <= Array.MaxLength);
}

internal sealed record PackageEntry(string Name, List<PackageBlock> Blocks, string? Volume = null,
    long PreloadOffset = 0, int PreloadSize = 0, Action<Stream>? Generate = null);

internal sealed class PackageArchive(long dataEnd, long dataStart = 0)
{
    public List<PackageEntry> Entries { get; } = [];
    public long DataStart { get; } = dataStart;
    public long DataEnd { get; } = dataEnd;
}
