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

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int Decompress(in Parameters parameters, [Out] byte[] output, ref nuint length,
        byte[] source, nuint size, out uint adler32);

    private static readonly Lazy<Decompress> Decoder = new(() =>
    {
        var library = NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, "lzham_alpha8.dll"));
        var function = NativeLibrary.GetExport(library, "lzham_decompress_memory");
        return Marshal.GetDelegateForFunctionPointer<Decompress>(function);
    });

    public static void Decode(Stream source, PackageBlock block, Stream output)
    {
        var parameters = new Parameters { Size = (uint)Marshal.SizeOf<Parameters>(), DictionaryLog2 = 20, Flags = 1 };
        source.Position = block.Offset;
        byte[] compressed = new byte[block.Stored];
        source.ReadExactly(compressed);
        byte[] decoded = new byte[block.Decoded];
        nuint length = (nuint)decoded.Length;
        const int success = 3;
        try
        {
            int status = Decoder.Value(parameters, decoded, ref length, compressed, (nuint)compressed.Length, out _);
            if (status != success || length != (nuint)decoded.Length)
                throw new InvalidDataException($"LZHAM decoding failed (status {status}, {length}/{decoded.Length} bytes).");
        }
        catch (Exception ex) when (ex is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            throw new InvalidDataException($"Cannot load LZHAM Alpha8: {ex.Message}", ex);
        }
        output.Write(decoded);
    }
}
