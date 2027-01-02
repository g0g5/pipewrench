using System.Runtime.InteropServices;

namespace Pipewrench.Assets;

internal static class Lzham
{
    // Crowbar's Alpha8 ABI: dictionary log2 = 20, unbuffered output, no seed.
    [StructLayout(LayoutKind.Sequential)]
    private struct Parameters
    {
        public uint Size, DictionaryLog2, Flags, SeedCount;
        public nint Seed;
    }

    [DllImport("lzham_alpha8", EntryPoint = "lzham_decompress_memory", CallingConvention = CallingConvention.Cdecl)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory)]
    private static extern int Decompress(in Parameters parameters, [Out] byte[] output, ref nuint length,
        byte[] source, nuint size, out uint adler32);

    public static void Decode(Stream source, PackageBlock block, Stream output, CancellationToken token)
    {
        var parameters = new Parameters { Size = (uint)Marshal.SizeOf<Parameters>(), DictionaryLog2 = 20, Flags = 1 };
        source.Position = block.Offset;
        byte[] compressed = new byte[block.Stored];
        int offset = 0;
        while (offset < compressed.Length)
        {
            token.ThrowIfCancellationRequested();
            int size = Math.Min(65536, compressed.Length - offset);
            source.ReadExactly(compressed, offset, size);
            offset += size;
        }
        token.ThrowIfCancellationRequested();
        byte[] decoded = new byte[block.Decoded];
        nuint length = (nuint)decoded.Length;
        const int success = 3;
        try
        {
            int status = Decompress(parameters, decoded, ref length, compressed, (nuint)compressed.Length, out _);
            if (status != success || length != (nuint)decoded.Length)
                throw new InvalidDataException($"LZHAM decoding failed (status {status}, {length}/{decoded.Length} bytes).");
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            throw new InvalidDataException($"Cannot load LZHAM Alpha8: {ex.Message}", ex);
        }
        token.ThrowIfCancellationRequested();
        output.Write(decoded);
    }
}
