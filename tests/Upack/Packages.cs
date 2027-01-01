using System.Text;

namespace Pipewrench.Tests.Upack;

// Synthetic archives. ASCII payloads keep all byte offsets explicit.
internal static class Packages
{
    internal record Entry(string Name, int Size, int Offset = 0, ushort Volume = 0x7fff, string Preload = "");

    private static void Z(this BinaryWriter writer, string value)
    {
        writer.Write(Encoding.ASCII.GetBytes(value));
        writer.Write((byte)0);
    }

    internal static void Vpk(string file, int version, string embedded, params Entry[] entries)
    {
        using var tree = new MemoryStream();
        using var index = new BinaryWriter(tree);
        foreach (var e in entries)
        {
            index.Z(Path.GetExtension(e.Name)[1..]);
            var folder = Path.GetDirectoryName(e.Name)!;
            index.Z(folder == "" ? " " : folder.Replace('\\', '/'));
            index.Z(Path.GetFileNameWithoutExtension(e.Name));
            index.Write(0); // CRC (ignored by Crowbar)
            index.Write((ushort)e.Preload.Length);
            index.Write(e.Volume);
            index.Write(e.Offset);
            index.Write(e.Size);
            index.Write(ushort.MaxValue);
            index.Write(Encoding.ASCII.GetBytes(e.Preload));
            index.Write((ushort)0); // end of names and paths
        }
        index.Write((byte)0);
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write(file.EndsWith(".fpx") ? 0x33ff4132 : 0x55aa1234);
        writer.Write(version);
        writer.Write((int)tree.Length);
        if (version == 2)
        {
            writer.Write(embedded.Length);
            writer.Write(new byte[12]);
        }
        writer.Write(tree.ToArray());
        writer.Write(Encoding.ASCII.GetBytes(embedded));
    }

    internal static void Titanfall(string folder, byte[] secondBlock, long decodedSize)
    {
        File.WriteAllBytes(Path.Combine(folder, "client_map_004.vpk"), [.. secondBlock, .. "CD"u8]);
        using var writer = new BinaryWriter(File.Create(Path.Combine(folder, "englishclient_map_dir.vpk")));
        writer.Write(0x55aa1234);
        writer.Write(196610);
        writer.Write(0); // patched below
        writer.Write(0);
        writer.Z("bin");
        writer.Z(" ");
        writer.Z("blocks");
        writer.Write(0);
        writer.Write((ushort)1); // preload
        writer.Write((ushort)4);
        foreach (long offset in new[] { secondBlock.LongLength, 0L })
        {
            writer.Write(0);
            writer.Write((ushort)0);
            writer.Write(offset);
            writer.Write(offset == 0 ? secondBlock.LongLength : 2L);
            writer.Write(offset == 0 ? decodedSize : 2L);
            writer.Write(offset == 0 ? ushort.MaxValue : (ushort)4);
        }
        writer.Write((byte)'!');
        writer.Write(new byte[3]);
        writer.BaseStream.Position = 8;
        writer.Write((int)writer.BaseStream.Length - 16);
    }

    internal static void Vtmb(string file)
    {
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write("xxblood"u8);
        var name = "maps/night.bsp"u8;
        writer.Write(name.Length);
        writer.Write(name);
        writer.Write(2);
        writer.Write(5);
        writer.Write(1); // footer: count, index offset, type
        writer.Write(7);
        writer.Write((byte)0);
    }

    internal static void Gma(string file, string title, string storedPath = "lua/init.lua")
    {
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write("GMAD"u8);
        writer.Write((byte)3);
        writer.Write(new byte[17]); // Steam ID, timestamp, empty required content
        writer.Z(title);
        writer.Z(" \n{\n\"description\":\"Description\",\n\"type\":\"map\"\n}\n");
        writer.Z("Author");
        writer.Write(1);
        writer.Write(1);
        writer.Z(storedPath);
        writer.Write((long)title.Length);
        writer.Write(0);
        writer.Write(0);
        writer.Write(Encoding.ASCII.GetBytes(title));
    }

    internal static void Apk(string file, params (string Name, string Data)[] entries)
    {
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write(0x2357);
        writer.Write(16);
        writer.Write(entries.Length);
        writer.Write(16 + entries.Sum(e => e.Data.Length));
        foreach (var e in entries) writer.Write(Encoding.ASCII.GetBytes(e.Data));
        int offset = 16;
        foreach (var e in entries)
        {
            writer.Write(e.Name.Length + 1);
            writer.Z(e.Name);
            writer.Write(offset);
            writer.Write(e.Data.Length);
            writer.Write((int)writer.BaseStream.Position + 8);
            writer.Write(0);
            offset += e.Data.Length;
        }
    }
}
