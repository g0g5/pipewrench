using System.Numerics;
using Pwmv.Core.Contracts;
using static System.Buffers.Binary.BinaryPrimitives;

namespace Pwmv.Core.Source.Materials;

// A single animation frame. Keep level zero as a normal inspectable texture.
// Stack smaller levels vertically in a second texture. Cubes use a 3x2 grid
// per level in D3D face order. SourceSampling.hlsli addresses the same layout.
internal sealed record VtfTexture(Texture Top, Texture? Tail, int Flags, int Frames, int Levels)
{
    internal bool IsCube => (Flags & 0x4000) != 0;
    internal bool HasAlpha => (Flags & 0x3000) != 0;
    internal Vector4 Sampling => new(Top.Width / (IsCube ? 3 : 1), Top.Height / (IsCube ? 2 : 1),
        Levels - 1, (Flags & 31) | ((Flags & 0x20000000) != 0 ? 32 : 0) | (IsCube ? 12 : 0));

    internal static VtfTexture Read(Stream file, int frame, bool srgb, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Span<byte> header = stackalloc byte[80];
        file.ReadExactly(header[..64]);
        int major = ReadInt32LittleEndian(header[4..]);
        int minor = ReadInt32LittleEndian(header[8..]);
        if (!header[..4].SequenceEqual("VTF\0"u8) || major != 7 || minor is < 0 or > 4)
            throw new InvalidDataException($"Invalid or unsupported VTF {major}.{minor}.");
        int size = ReadInt32LittleEndian(header[12..]);
        int width = ReadUInt16LittleEndian(header[16..]);
        int height = ReadUInt16LittleEndian(header[18..]);
        int flags = ReadInt32LittleEndian(header[20..]);
        int frames = ReadUInt16LittleEndian(header[24..]);
        int format = ReadInt32LittleEndian(header[52..]);
        int levels = header[56];
        bool cube = (flags & 0x4000) != 0;
        // A start frame of -1 omits the pre-7.5 legacy sphere face.
        int faces = !cube ? 1 : ReadInt16LittleEndian(header[26..]) == -1 ? 6 : 7;
        int cols = cube ? 3 : 1, rows = cube ? 2 : 1;
        if (width == 0 || height == 0 || frames == 0 || levels == 0 ||
            width * cols > 16384 || height * rows > 16384 || (cube && height != width) ||
            levels > BitOperations.Log2((uint)Math.Max(width, height)) + 1 ||
            size < (minor switch { < 2 => 64, 2 => 65, _ => 80 }) || size > file.Length)
            throw new InvalidDataException("Invalid VTF header, dimensions or mip count.");
        if (minor >= 2)
        {
            file.ReadExactly(header[64..Math.Min(80, size)]);
            if (ReadUInt16LittleEndian(header[63..]) > 1)
                throw new InvalidDataException("Volume textures cannot be sampled as model textures.");
        }
        long imageBytes = 0;
        Span<long> offsets = stackalloc long[levels];
        int tailHeight = 0;
        int selected = Math.Max(0, frame) % frames;
        for (int level = levels - 1; level >= 0; level--)
        {
            int w = Math.Max(width >> level, 1), h = Math.Max(height >> level, 1);
            long bytes = TextureDecoder.Size(format, w, h);
            offsets[level] = imageBytes + bytes * faces * selected;
            imageBytes += bytes * faces * frames;
            if (level != 0) tailHeight += rows * h;
        }
        long start = ImageOffset(file, header, size, minor, imageBytes);
        if (start + imageBytes > file.Length) throw new InvalidDataException("Truncated VTF image data.");

        int tailWidth = cols * Math.Max(1, width >> 1);
        if (tailHeight > 16384 || ((long)width * height * cols * rows + (long)tailWidth * tailHeight) * 4 > 512L << 20)
            throw new InvalidDataException("Decoded VTF exceeds the texture size limit.");

        if ((flags & 0x100) != 0) levels = 1;
        var top = new byte[width * height * cols * rows * 4];
        var tail = levels == 1 ? null : new byte[tailWidth * tailHeight * 4];
        int y = 0;
        for (int level = 0; level < levels; level++)
        {
            int w = Math.Max(width >> level, 1), h = Math.Max(height >> level, 1);
            file.Position = start + offsets[level];
            int stride = level == 0 ? cols * width : tailWidth;
            var target = level == 0 ? top : tail!;
            for (int face = 0; face < cols * rows; face++)
            {
                int first = (y + face / cols * h) * stride + face % cols * w;
                TextureDecoder.Read(file, format, w, h, target.AsSpan(first * 4), stride, token);
            }
            if (level > 0) y += h * rows;
        }
        return new(new(width * cols, height * rows, top, srgb),
            tail == null ? null : new(tailWidth, tailHeight, tail, srgb), flags, frames, levels);
    }

    private static long ImageOffset(Stream file, ReadOnlySpan<byte> header, int size, int minor, long imageBytes)
    {
        int count = minor < 3 ? 0 : ReadInt32LittleEndian(header[68..]);
        int thumbnailBytes = header[61] == 0 || header[62] == 0 ? 0
            : TextureDecoder.Size(ReadInt32LittleEndian(header[57..]), header[61], header[62]);
        if (count == 0) return (long)size + thumbnailBytes;
        if (count is < 0 or > 32 || 80 + count * 8 > size)
            throw new InvalidDataException("Invalid VTF resource directory.");
        Span<byte> entry = stackalloc byte[8];
        long start = -1, thumbnail = -1;
        for (int i = 0; i < count; i++)
        {
            file.ReadExactly(entry);
            uint tag = ReadUInt32LittleEndian(entry) & 0xffffff;
            if (tag is not (0x01 or 0x30)) continue;
            ref long offset = ref (tag == 0x01 ? ref thumbnail : ref start);
            if (offset >= 0 || (entry[3] & 2) != 0)
                throw new InvalidDataException("Invalid VTF image resource.");
            offset = ReadUInt32LittleEndian(entry[4..]);
        }
        if (start < size) throw new InvalidDataException("Missing or invalid VTF image offset.");
        // Resources may be reordered or separated by padding. Compare the
        // actual half-open ranges, including every frame, face and mip.
        if (thumbnail >= 0 && thumbnailBytes > 0 &&
            (thumbnail < size || thumbnail + thumbnailBytes > file.Length ||
             (thumbnail < start + imageBytes && start < thumbnail + thumbnailBytes)))
            throw new InvalidDataException("Invalid or overlapping VTF thumbnail.");
        return start;
    }
}
