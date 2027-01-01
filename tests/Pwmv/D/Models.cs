using System.Buffers.Binary;
using System.Text;
using Pipewrench.Tests.Models;

namespace Pipewrench.Tests.Pwmv.D;

// Original, in-memory extensions to tests/Models/StudioFile. All offsets are byte offsets.
internal static class Models
{
    internal static void Ints(byte[] file, int offset, params int[] values)
    {
        foreach (var value in values)
        {
            BinaryPrimitives.WriteInt32LittleEndian(file.AsSpan(offset), value);
            offset += 4;
        }
    }

    private static void Float(byte[] file, int offset, float value) =>
        BinaryPrimitives.WriteSingleLittleEndian(file.AsSpan(offset), value);

    private static void Text(byte[] file, int offset, string value) =>
        Encoding.ASCII.GetBytes(value + "\0", file.AsSpan(offset));

    internal static byte[] Gold()
    {
        var f = StudioFile.Gold("guard", null, separateSequence: true);
        var attachment = f.Length;
        Array.Resize(ref f, attachment + 88);
        Ints(f, 72, f.Length);
        Ints(f, 212, 1, attachment);
        Text(f, attachment, "tip");
        Float(f, attachment + 44, 3.5f);
        Float(f, attachment - 4, 8); // hitbox maximum Z
        return f;
    }

    internal static byte[] GoldTwoBones()
    {
        var f = StudioFile.Gold("guard", "coat.bmp");
        int bones = f.Length;
        Array.Resize(ref f, bones + 2 * 112 + 24);
        Ints(f, 72, f.Length);
        Ints(f, 140, 2, bones);
        f.AsSpan(244, 112).CopyTo(f.AsSpan(bones));
        f.AsSpan(244, 112).CopyTo(f.AsSpan(bones + 112));
        Text(f, bones + 112, "hand");
        Ints(f, bones + 112 + 32, 0);
        Ints(f, 356 + 124, bones + 224); // one zero-offset animation per bone
        f[964] = 1; // normal on hand while all positions stay on root
        return f;
    }

    internal static byte[] Gold6()
    {
        // v6 has per-sequence vertex tables and direct triangle lists. Reuse just the
        // vertex coordinates, UV triplets, texture and palette of our v10 model.
        var f = StudioFile.Gold("early", "blue.bmp");
        Array.Clear(f, 76, 968 - 76);
        Ints(f, 4, 6);
        Ints(f, 76, 1, 188, 0, 0, 1, 248, 1, 1044, 1128, 1, 1, 1124, 1, 392);
        Text(f, 188, "base");
        Ints(f, 220, -1);
        Text(f, 248, "rest");
        Float(f, 248 + 32, 12);
        Ints(f, 248 + 48, 1);
        Ints(f, 248 + 88, 1, 352);
        Ints(f, 352, 1, 368, 1, 384);
        Float(f, 372, 5);
        Text(f, 392, "part");
        Ints(f, 392 + 64, 1, 1, 468);
        Text(f, 468, "triangle.smd");
        Ints(f, 468 + 76, 1, 576, 3, 960, 1, 964, 0, 596);
        Ints(f, 576, 1, 1018, 0, 1, 0);
        Ints(f, 596 + 12, 3, 968, 1, 1004);
        return f;
    }

    internal static byte[] Source(int version = 48, bool external = false, bool include = false)
    {
        const int bone = 408, anim = 640, hitboxSet = 1472, attachment = 1552;
        const int pose = 1656, samples = 1696;
        var f = StudioFile.Source("mug", ani: external, version: version);
        Array.Resize(ref f, 1776);
        Ints(f, 76, f.Length);
        Float(f, bone + 32, 1.5f);
        Float(f, bone + 72, .25f);
        Float(f, bone + 108, -1.5f); // pose-to-bone translation
        Ints(f, 172, 1, hitboxSet);
        Ints(f, hitboxSet, 0, 1, 12);
        Float(f, hitboxSet + 12 + 28, 7);
        Ints(f, 240, 1, attachment);
        Ints(f, attachment, 92);
        Text(f, attachment + 92, "tip");
        foreach (int i in new[] { 12, 32, 52 }) Float(f, attachment + i, 1);
        Float(f, attachment + 24, 6.5f);
        Ints(f, 300, 1, pose);
        Ints(f, pose, 20);
        Text(f, pose + 20, "aim");
        Float(f, pose + 8, -15);
        Float(f, pose + 12, 30);
        Ints(f, 212, 1, 1376);
        Ints(f, 1376, 1380);
        Text(f, 1380, "lab/");
        Ints(f, anim + 16, 2);
        if (external)
        {
            Text(f, 1400, "models/demo/mug.ani");
            Ints(f, 1448, 408, 428);
        }
        else
        {
            Ints(f, anim + 56, samples - anim);
            Samples(f, samples);
        }
        if (include)
        {
            Ints(f, 336, 1, 1720);
            Ints(f, 1720, 0, 8);
            Text(f, 1728, "models/demo/actions.mdl");
        }
        return f;
    }

    // Bone 0, STUDIO_ANIM_ANIMPOS. X offset 6 from the value pointer, two
    // valid samples (-2, 6), giving X = 1 and 3 with the bind value and scale.
    private static void Samples(byte[] file, int offset)
    {
        ReadOnlySpan<byte> values = [0, 4, 0, 0, 6, 0, 0, 0, 0, 0, 2, 2, 254, 255, 6, 0, 255, 0, 0, 0];
        values.CopyTo(file.AsSpan(offset));
    }

    internal static byte[] SectionedSource()
    {
        // Three frames in two-frame sections. The last entry is the terminal frame.
        var f = Source();
        Array.Resize(ref f, 1800);
        Ints(f, 76, f.Length);
        Ints(f, 640 + 16, 3);
        Ints(f, 640 + 80, 1776 - 640, 2);
        Ints(f, 1776, 0, 1696 - 640, 0, 1720 - 640, 0, 1744 - 640);
        foreach (var offset in new[] { 1720, 1744 })
        {
            Samples(f, offset);
            f[offset + 10] = f[offset + 11] = 1;
            f[offset + 12] = 10;
            f[offset + 13] = 0;
            Ints(f, offset + 14, 255);
        }
        return f;
    }

    internal static byte[] Ani()
    {
        var file = new byte[428];
        StudioFile.Source("mug", version: 48).AsSpan(0, 76).CopyTo(file);
        Ints(file, 76, file.Length);
        Samples(file, 408);
        return file;
    }

    internal static byte[] Vvd(int version = 48)
    {
        var basic = StudioFile.Vvd();
        // The current 54–59 reader advances an additional 16 bytes per vertex.
        int stride = version >= 54 ? 64 : 48;
        int tangents = 88 + stride * 3;
        var file = new byte[tangents + 48];
        basic.AsSpan(0, 48).CopyTo(file);
        Ints(file, 48, 2, 64, 88, tangents);
        Ints(file, 64, 1, 2, 1, 1, 0, 2); // both LODs reference vertices 2, 0, 1
        for (int i = 0; i < 3; i++)
        {
            basic.AsSpan(64 + i * 48, 48).CopyTo(file.AsSpan(88 + i * stride));
            Float(file, tangents + i * 16, 1);
            Float(file, tangents + i * 16 + 12, -1);
        }
        return file;
    }

    internal static byte[] Vtx()
    {
        var file = StudioFile.Vtx();
        int replacement = file.Length;
        Array.Resize(ref file, replacement + 20);
        Ints(file, 44, 1, replacement - 44); // LOD 1 replacement table
        Ints(file, replacement + 2, 6);
        Text(file, replacement + 6, "cheap");
        return file;
    }
}
