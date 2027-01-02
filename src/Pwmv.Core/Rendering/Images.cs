using System.Buffers.Binary;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Pwmv.Core.Contracts;
using static Pwmv.Core.Rendering.SceneRenderer;

namespace Pwmv.Core.Rendering;

internal static class Images
{
    internal static void CheckSize(ImageSize size, ImageSize limit)
    {
        if (size.Width <= 0 || size.Height <= 0 || size.Width > limit.Width || size.Height > limit.Height)
            throw Failed($"Invalid image size {size.Width}x{size.Height}. Maximum {limit.Width}x{limit.Height}.");
    }

    private static void CheckBuffer(Pixels pixels, ImageSize expected)
    {
        if (pixels.Size != expected || pixels.Rgba.Length != checked(expected.Width * expected.Height * 4))
            throw Failed("Image dimensions and RGBA data do not match.");
    }

    internal static Pixels Compose(IReadOnlyList<Pixels> cells, int columns, uint background,
        RenderLimits limits, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (cells.Count == 0 || cells.Count > limits.MaxCells || columns <= 0 || columns > limits.MaxCells)
            throw Failed("Invalid sheet layout.");
        var cell = cells[0].Size;
        CheckSize(cell, limits.Image);
        int rows = (cells.Count + columns - 1) / columns;
        var size = new ImageSize(cell.Width * columns, cell.Height * rows);
        CheckSize(size, limits.Sheet);
        foreach (var pixels in cells) CheckBuffer(pixels, cell);

        byte[] sheet = new byte[size.Width * size.Height * 4];
        uint rgba = BinaryPrimitives.ReverseEndianness((background << 8) | 255);
        for (int i = 0; i < columns * rows; i++)
        {
            int x = i % columns * cell.Width, y = i / columns * cell.Height;
            for (int row = 0; row < cell.Height; row++)
            {
                token.ThrowIfCancellationRequested();
                int stride = cell.Width * 4;
                var target = sheet.AsSpan(((y + row) * size.Width + x) * 4, stride);
                if (i < cells.Count)
                    cells[i].Rgba.Span.Slice(row * stride, stride).CopyTo(target);
                else
                    MemoryMarshal.Cast<byte, uint>(target).Fill(rgba);
            }
        }
        return new(size, sheet);
    }

    internal static void EncodePng(Pixels image, Stream destination, ImageSize limit, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        CheckSize(image.Size, limit);
        CheckBuffer(image, image.Size);
        if (!destination.CanWrite) throw new ViewerException(new("output_failed", "PNG stream is not writable."));
        destination.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, image.Size.Width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], image.Size.Height);
        header[8] = 8; // bits per channel
        header[9] = 6; // RGBA
        header[10..].Clear();
        Chunk(destination, "IHDR"u8, header);
        Chunk(destination, "sRGB"u8, [0]);

        // Split a single zlib stream into bounded IDAT chunks, including on non-seekable outputs.
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            int stride = image.Size.Width * 4;
            for (int y = 0; y < image.Size.Height; y++)
            {
                token.ThrowIfCancellationRequested();
                zlib.WriteByte(0); // unfiltered scanline
                zlib.Write(image.Rgba.Span.Slice(y * stride, stride));
                if (compressed.Length >= 65536) Drain();
            }
        }
        token.ThrowIfCancellationRequested();
        Drain();
        token.ThrowIfCancellationRequested();
        Chunk(destination, "IEND"u8, []);

        void Drain()
        {
            if (compressed.Length == 0) return;
            Chunk(destination, "IDAT"u8, compressed.GetBuffer().AsSpan(0, (int)compressed.Length));
            compressed.SetLength(0);
        }
    }

    private static void Chunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> word = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
        output.Write(word);
        output.Write(type);
        output.Write(data);
        uint crc = uint.MaxValue;
        foreach (var b in type) crc = CrcTable[(byte)(crc ^ b)] ^ (crc >> 8);
        foreach (var b in data) crc = CrcTable[(byte)(crc ^ b)] ^ (crc >> 8);
        BinaryPrimitives.WriteUInt32BigEndian(word, ~crc);
        output.Write(word);
    }

    private static readonly uint[] CrcTable = CreateCrcTable();

    private static uint[] CreateCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
                value = (value >> 1) ^ ((value & 1) == 0 ? 0 : 0xedb88320u);
            table[i] = value;
        }
        return table;
    }
}
