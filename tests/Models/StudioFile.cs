using System.Buffers.Binary;
using System.Text;

namespace Pipewrench.Tests.Models;

// Small original studio models. Offsets follow the v0.74 SourceMdlFile10/49,
// SourceVtxFile07 and SourceVvdFile04 readers; no game files are required.
internal sealed class StudioFile(int length)
{
    private readonly byte[] data = new byte[length];

    private void Text(int offset, string value) => Encoding.ASCII.GetBytes(value, data.AsSpan(offset));

    private void Ints(int offset, params int[] values)
    {
        foreach (var value in values)
        {
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset), value);
            offset += 4;
        }
    }

    private void Shorts(int offset, params short[] values)
    {
        foreach (var value in values)
        {
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(offset), value);
            offset += 2;
        }
    }

    private void Float(int offset, float value) =>
        BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(offset), value);

    public static byte[] Header(int version, string id = "IDST")
    {
        var file = new StudioFile(8);
        file.Text(0, id);
        file.Ints(4, version);
        return file.data;
    }

    public static Encoding WindowsAnsi => CodePagesEncodingProvider.Instance.GetEncoding(0) ?? Encoding.UTF8;

    public static byte[] Gold(string name, string? texture, string mesh = "body",
        bool separateSequence = false, bool textureOnly = false, byte red = 150)
    {
        const int bone = 244, sequence = 356, groups = 532, animation = 740;
        const int body = 752, model = 828, meshInfo = 940, vertices = 968;
        const int normals = 1004, triangles = 1016, textureInfo = 1044, pixels = 1128;
        var hitbox = texture == null ? textureInfo : pixels + 16 + 768;
        var file = new StudioFile(textureOnly ? hitbox : hitbox + 32);
        file.Text(0, "IDST");
        file.Ints(4, 10);
        file.Text(8, name + ".mdl");
        file.Ints(72, file.data.Length);
        if (texture != null)
        {
            file.Ints(180, 1, textureInfo, pixels, 1, 1, pixels - 4);
            WindowsAnsi.GetBytes(texture, file.data.AsSpan(textureInfo, 64));
            file.Ints(textureInfo + 68, 4, 4, pixels);
            for (byte i = 0; i < 16; i++) file.data[pixels + i] = i;
            file.data[pixels + 16] = red;
            file.data[pixels + 17] = 100;
            file.data[pixels + 18] = 25;
        }
        if (textureOnly) return file.data;

        file.Ints(140, 1, bone);
        file.Ints(156, 1, hitbox); // One zero-sized box on the root bone.
        file.Text(bone, "root");
        file.Ints(bone + 32, -1, 0, -1, -1, -1, -1, -1, -1);
        file.Float(bone + 64, 1.25f);
        file.Float(bone + 88, 0.5f);
        file.Ints(164, 1, sequence, separateSequence ? 2 : 1, groups);
        file.Text(groups, "default");
        if (separateSequence) file.Text(groups + 104 + 32, name + "01.mdl");
        file.Text(sequence, "idle");
        file.Float(sequence + 32, 24);
        file.Ints(sequence + 56, separateSequence ? 2 : 1);
        file.Ints(sequence + 120, 1, separateSequence ? 76 : animation);
        file.Ints(sequence + 156, separateSequence ? 1 : 0);

        file.Ints(204, 1, body);
        file.Text(body, "part");
        file.Ints(body + 64, 1, 1, model);
        file.Text(model, mesh + ".smd");
        file.Ints(model + 72, 1, meshInfo, 3, 960, vertices, 1, 964, normals);
        file.Ints(meshInfo, 1, triangles, 0, 1, 0);
        file.Float(vertices + 12, 2);
        file.Float(vertices + 28, 3);
        file.Float(normals + 8, 1);
        file.Shorts(triangles, 3, 0, 0, 0, 0, 1, 0, 3, 0, 2, 0, 1, 2, 0);
        return file.data;
    }

    public static byte[] SequenceGroup(string name)
    {
        var file = new StudioFile(94);
        file.Text(0, "IDSQ");
        file.Ints(4, 10);
        file.Text(8, name + "01.mdl");
        file.Ints(72, file.data.Length);
        file.Shorts(76, 12); // X samples, relative to the group animation record.
        file.Shorts(88, 0x0202, 0, 4);
        return file.data;
    }

    private const int Checksum = 0x10203040;

    public static byte[] Source(string name, bool mesh = true, bool ani = false, int version = 49)
    {
        const int bone = 408, anim = 640, seq = 752, body = 976, model = 992;
        const int meshInfo = 1140, texture = 1256, skin = 1320;
        var file = new StudioFile(1472);
        file.Text(0, "IDST");
        file.Ints(4, version, Checksum);
        file.Text(12, name + ".mdl");
        file.Ints(76, file.data.Length);
        file.Ints(156, 1, bone);
        file.Ints(bone, 1324 - bone, -1, -1, -1, -1, -1, -1, -1);
        file.Text(1324, "root");
        file.Float(bone + 56, 1); // quaternion w
        foreach (var offset in new[] { 96, 116, 136, 156 }) file.Float(bone + offset, 1);
        file.Ints(bone + 160, 0x100, 0, 0, -1);
        file.Ints(180, 1, anim, 1, seq);
        file.Ints(anim, -anim, 1332 - anim);
        file.Text(1332, "idle");
        file.Float(anim + 8, 24);
        file.Ints(anim + 16, 1);
        file.Ints(anim + 52, ani ? 1 : 0, ani ? 0 : 100);
        file.data[anim + 100] = 255; // no per-bone overrides
        if (ani)
        {
            file.Ints(348, 1400, 2, 1440);
            file.Text(1400, name + ".ani");
            file.Ints(1448, 0, 4);
        }
        file.Ints(seq, -seq, 1332 - seq, 1336 - seq);
        file.Ints(seq + 56, 1, 212, 0, 1, 1, -1, -1);
        file.Ints(seq + 156, 216);
        file.Float(seq + 216, 1);
        if (!mesh) return file.data;

        file.Ints(204, 1, texture);
        file.Ints(texture, 1340 - texture);
        file.Text(1340, "props/ceramic");
        file.Ints(220, 1, 1, skin, 1, body);
        file.Ints(body, 1360 - body, 1, 1, model - body);
        file.Text(1360, "part");
        file.Text(model, "cup.smd");
        file.Ints(model + 72, 1, meshInfo - model, 3);
        file.Ints(meshInfo, 0, model - meshInfo, 3);
        file.Ints(meshInfo + 52, 3, 3);
        return file.data;
    }

    public static byte[] Vvd(bool matching = true)
    {
        var file = new StudioFile(256);
        file.Text(0, "IDSV");
        file.Ints(4, 4, matching ? Checksum : 42, 2, 3, 3);
        file.Ints(48, 0, 64, 64, 208);
        for (int i = 0; i < 3; i++)
        {
            var vertex = 64 + i * 48;
            file.Float(vertex, 1);
            file.data[vertex + 15] = 1;
            file.Float(vertex + 36, 1);
            file.Float(vertex + 40, 0.125f);
            file.Float(vertex + 44, 0.375f);
        }
        file.Float(64 + 48 + 16, 1.25f);
        file.Float(64 + 96 + 20, 2);
        return file.data;
    }

    public static byte[] ExtendedVtx(int padding)
    {
        const int mesh = 80, groups = mesh + 9, strips = groups + 2 * 33;
        const int vertices = strips + 2 * 35, indices = vertices + 2 * 27;
        var file = new StudioFile(indices + 12 + padding);
        Vtx(lods: 1).AsSpan(0, mesh).CopyTo(file.data);
        file.Ints(mesh, 2, 9);
        for (int i = 0; i < 2; i++)
        {
            int group = groups + 33 * i, strip = strips + 35 * i;
            int firstVertex = vertices + 27 * i, firstIndex = indices + 6 * i;
            file.Ints(group, 3, firstVertex - group, 3, firstIndex - group, 1, strip - group);
            file.Ints(strip, 3, 0, 3, 0);
            file.Shorts(strip + 16, 1);
            file.data[strip + 18] = 1;
            for (short j = 0; j < 3; j++)
            {
                int vertex = firstVertex + 9 * j;
                file.data[vertex + 3] = 1;
                file.Shorts(vertex + 4, j);
            }
            file.Shorts(firstIndex, 0, 1, 2);
        }
        return file.data;
    }

    public static byte[] BrokenVtx(bool invalidIndex)
    {
        var bytes = Vtx();
        if (invalidIndex)
            bytes[130] = 3; // First group's first originalMeshVertexIndex, outside the three vertices.
        else
            bytes[52] = 0; // Body part no longer contains the MDL's model.
        return bytes;
    }

    public static byte[] Vtx(bool matching = true, int lods = 2)
    {
        var file = new StudioFile(68 + lods * 106);
        file.Ints(0, 7, 32, 0x00030003, 3, matching ? Checksum : 42, lods, 36, 1, 52);
        file.Ints(52, 1, 8, lods, 8);
        for (int i = 0; i < lods; i++)
        {
            int lod = 68 + i * 12, mesh = 68 + lods * 12 + i * 94, group = mesh + 9;
            file.Ints(lod, 1, mesh - lod);
            file.Float(lod + 8, i * 15);
            file.Ints(mesh, 1, 9);
            file.Ints(group, 3, 25, 3, 52, 1, 58);
            for (short j = 0; j < 3; j++)
            {
                int vertex = group + 25 + j * 9;
                file.data[vertex + 3] = 1;
                file.Shorts(vertex + 4, j);
            }
            file.Shorts(group + 52, 0, 1, 2);
            file.Ints(group + 58, 3, 0, 3, 0);
            file.Shorts(group + 74, 1);
            file.data[group + 76] = 1; // triangle list
        }
        return file.data;
    }
}
