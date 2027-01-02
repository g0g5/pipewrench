using System.Buffers.Binary;

namespace Pwmv.Tests.Source.Materials;

// Only a writer. Payload bytes (including any mip, frame and face order) are
// supplied by the test. The thumbnail is a black DXT1 block for legacy headers.
internal static class Vtf
{
    internal const int Rgba = 0, Bgra = 12, Dxt1 = 13, Dxt3 = 14, Dxt5 = 15;
    internal const int Point = 1, ClampS = 4, EightBitAlpha = 0x2000, EnvMap = 0x4000;

    internal static byte[] Solid(byte r, byte g, byte b, byte a = 255) =>
        Image([r, g, b, a], flags: a == 255 ? 0 : EightBitAlpha);

    internal static byte[] Image(byte[] payload, int format = Rgba, int minor = 4,
        ushort width = 1, ushort height = 1, int flags = 0, ushort frames = 1, byte mips = 1)
    {
        int header = minor switch { < 2 => 64, 2 => 80, _ => 96 };
        int offset = header + 8;
        var file = new byte[offset + payload.Length];
        void Int(int at, int value) => BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(at), value);
        void Short(int at, ushort value) => BinaryPrimitives.WriteUInt16LittleEndian(file.AsSpan(at), value);
        "VTF\0"u8.CopyTo(file);
        Int(4, 7);
        Int(8, minor);
        Int(12, header);
        Short(16, width);
        Short(18, height);
        Int(20, flags | (mips == 1 ? 0x100 : 0));
        Short(24, frames);
        BinaryPrimitives.WriteSingleLittleEndian(file.AsSpan(48), 1f);
        Int(52, format);
        file[56] = mips;
        Int(57, Dxt1);
        file[61] = (byte)Math.Min((int)width, 4);
        file[62] = (byte)Math.Min((int)height, 4);
        if (minor >= 2) Short(63, 1);
        if (minor >= 3)
        {
            Int(68, 2);
            Int(80, 0x01); // thumbnail
            Int(84, header);
            Int(88, 0x30); // high resolution data
            Int(92, offset);
        }
        payload.CopyTo(file, offset);
        return file;
    }
}
