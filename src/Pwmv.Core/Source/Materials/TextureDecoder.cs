using System.Runtime.InteropServices;
using static System.Buffers.Binary.BinaryPrimitives;

namespace Pwmv.Core.Source.Materials;

// Image format numbers are the on-disk PC VTF identifiers. Indexed P8 has
// no palette in the file. Runtime-only depth and render targets aren't images.
internal static class TextureDecoder
{
    private readonly record struct Pixel(byte R, byte G, byte B, byte A = 255);

    private static int PixelBytes(int format) => format switch
    {
        5 or 8 => 1,
        4 or 6 or 17 or 18 or 19 or 21 or 22 => 2,
        2 or 3 or 9 or 10 => 3,
        0 or 1 or 11 or 12 or 16 or 23 or 26 or 27 => 4,
        24 or 25 => 8,
        28 => 12,
        29 => 16,
        _ => throw new InvalidDataException($"Unsupported VTF image format {format}.")
    };

    private static int BlockBytes(int format) => format switch
    {
        13 or 20 or 38 => 8,  // BC1, BC1 with one-bit alpha, ATI1N
        14 or 15 or 37 => 16, // BC2, BC3, ATI2N
        _ => 0
    };

    internal static int Size(int format, int width, int height)
    {
        int bytes = BlockBytes(format);
        return checked(bytes == 0 ? width * height * PixelBytes(format)
            : ((width + 3) / 4) * ((height + 3) / 4) * bytes);
    }

    // Decode one scanline, or a row of 4x4 blocks, into the destination atlas.
    internal static void Read(Stream input, int format, int width, int height, Span<byte> rgba,
        int stride, CancellationToken token)
    {
        int block = BlockBytes(format);
        int step = block == 0 ? 1 : 4;
        byte[] line = new byte[Size(format, width, 1)];
        for (int y = 0; y < height; y += step)
        {
            token.ThrowIfCancellationRequested();
            input.ReadExactly(line);
            var row = MemoryMarshal.Cast<byte, Pixel>(rgba[(y * stride * 4)..]);
            if (block == 0)
            {
                int bytes = PixelBytes(format);
                for (int x = 0; x < width; x++)
                    row[x] = Texel(line.AsSpan(x * bytes), format);
            }
            else
            {
                for (int x = 0; x < width; x += 4)
                    DecodeBlock(line.AsSpan(x / 4 * block, block), format, row[x..], stride,
                        Math.Min(width - x, 4), Math.Min(height - y, 4));
            }
        }
    }

    private static byte Five(int x) => (byte)(((x & 31) << 3) | ((x & 31) >> 2));

    private static Pixel Rgb565(int n)
    {
        int g = (n >> 5) & 63;
        return new(Five(n >> 11), (byte)((g << 2) | (g >> 4)), Five(n));
    }

    private static Pixel Swap(Pixel p) => new(p.B, p.G, p.R, p.A);
    private static byte Unit(float x) => (byte)Math.Clamp(MathF.Round(x * 255), 0, 255);
    private static byte HalfChannel(ReadOnlySpan<byte> p) => Unit((float)ReadHalfLittleEndian(p));
    private static byte FloatChannel(ReadOnlySpan<byte> p) => Unit(ReadSingleLittleEndian(p));
    private static byte Word(ReadOnlySpan<byte> p) => (byte)((ReadUInt16LittleEndian(p) + 128) / 257);

    private static Pixel Texel(ReadOnlySpan<byte> p, int format)
    {
        int n = p.Length >= 2 ? ReadUInt16LittleEndian(p) : 0;
        return format switch
        {
            0 => new(p[0], p[1], p[2], p[3]),
            1 => new(p[3], p[2], p[1], p[0]),
            2 or 9 => format == 9 && n == 0 && p[2] == 255 ? default : new(p[0], p[1], p[2]),
            3 or 10 => format == 10 && n == 255 && p[2] == 0 ? default : new(p[2], p[1], p[0]),
            4 => Swap(Rgb565(n)),
            5 => new(p[0], p[0], p[0]),
            6 => new(p[0], p[0], p[0], p[1]),
            8 => new(255, 255, 255, p[0]),
            11 => new(p[1], p[2], p[3], p[0]),
            12 => new(p[2], p[1], p[0], p[3]),
            16 => new(p[2], p[1], p[0]),
            17 => Rgb565(n),
            18 or 21 => new(Five(n >> 10), Five(n >> 5), Five(n),
                (byte)(format == 18 || n >= 32768 ? 255 : 0)),
            19 => new((byte)(((n >> 8) & 15) * 17), (byte)(((n >> 4) & 15) * 17),
                (byte)((n & 15) * 17), (byte)((n >> 12) * 17)),
            22 => new((byte)(p[0] ^ 128), (byte)(p[1] ^ 128), 255),
            23 or 26 => new((byte)(p[0] ^ 128), (byte)(p[1] ^ 128),
                format == 23 ? (byte)(p[2] ^ 128) : p[2], format == 23 ? (byte)(p[3] ^ 128) : p[3]),
            24 => new(HalfChannel(p), HalfChannel(p[2..]), HalfChannel(p[4..]), HalfChannel(p[6..])),
            25 => new(Word(p), Word(p[2..]), Word(p[4..]), Word(p[6..])),
            27 => new(FloatChannel(p), 0, 0),
            28 or 29 => new(FloatChannel(p), FloatChannel(p[4..]), FloatChannel(p[8..]),
                format == 29 ? FloatChannel(p[12..]) : (byte)255),
            _ => throw new InvalidDataException("Invalid VTF texel.")
        };
    }

    private static Pixel Mix(Pixel a, Pixel b, int weight)
    {
        byte Channel(int x, int y) => (byte)((x * weight + y) / (weight + 1));
        return new(Channel(a.R, b.R), Channel(a.G, b.G), Channel(a.B, b.B));
    }

    private static void DecodeBlock(ReadOnlySpan<byte> data, int format, Span<Pixel> output,
        int stride, int width, int height)
    {
        Span<byte> alpha = stackalloc byte[16];
        Span<byte> red = stackalloc byte[16];
        Span<Pixel> palette = stackalloc Pixel[4];
        bool channels = format is 37 or 38;
        uint indices = 0;
        if (channels)
        {
            ChannelBlock(data, red);
            if (format == 37) ChannelBlock(data[8..], alpha);
            else alpha.Clear();
        }
        else
        {
            var color = data[^8..];
            int a = ReadUInt16LittleEndian(color);
            int b = ReadUInt16LittleEndian(color[2..]);
            indices = ReadUInt32LittleEndian(color[4..]);
            palette[0] = Rgb565(a);
            palette[1] = Rgb565(b);
            bool transparent = data.Length == 8 && a <= b;
            palette[2] = Mix(palette[0], palette[1], transparent ? 1 : 2);
            palette[3] = transparent ? default : Mix(palette[1], palette[0], 2);
            if (format == 15) ChannelBlock(data, alpha);
            if (format == 14)
                for (int i = 0; i < 16; i++)
                    alpha[i] = (byte)(((data[i / 2] >> (4 * (i % 2))) & 15) * 17);
        }
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            int i = y * 4 + x;
            if (channels)
                output[y * stride + x] = new(red[i], alpha[i], 0);
            else
            {
                Pixel pixel = palette[(int)(indices >> (2 * i)) & 3];
                output[y * stride + x] = data.Length == 8 ? pixel : pixel with { A = alpha[i] };
            }
        }
    }

    // BC3 alpha and BC4/5 channels use the same two endpoints and 48 selector bits.
    private static void ChannelBlock(ReadOnlySpan<byte> data, Span<byte> output)
    {
        int a = data[0], b = data[1];
        int steps = a > b ? 7 : 5;
        ulong bits = ReadUInt64LittleEndian(data) >> 16;
        for (int i = 0; i < 16; i++, bits >>= 3)
        {
            int code = (int)(bits & 7);
            output[i] = (byte)(code switch
            {
                0 => a, 1 => b,
                6 when steps == 5 => 0,
                7 when steps == 5 => 255,
                _ => (a * (steps + 1 - code) + b * (code - 1)) / steps
            });
        }
    }
}
