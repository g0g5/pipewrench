using System.Buffers.Binary;
using System.Text;
using Pwmv.Tests.Models;
using static Pwmv.Tests.Models.ModelFixtures;

namespace Pwmv.Tests.Source;

// Extend the D group's original one-bone model with two skinned submodels.
// Front view at Y = -4,-2,0,2,4. The last two panels reuse the fallback
// materials but have grazing normals. The second submodel is one centre panel.
internal static class Panels
{
    internal static ModelSet Create(int version = 48, string template = "sdk2013mp")
    {
        var set = new ModelSet(ModelSet.Mug, Mdl(version), ModelSet.SourceContext with { Template = template });
        set.Add(ModelSet.Vvd, Vvd());
        set.Add(ModelSet.Vtx, Vtx(version));
        Material(set, "signal", "UnlitGeneric", "chart");
        Material(set, "custom", "PanelShader", "ink", "\"$translucent\" \"1\"");
        Material(set, "broken", "VertexLitGeneric", "absent");
        Material(set, "swap", "VertexLitGeneric", "green");
        Material(set, "cheap", "UnlitGeneric", "blue");
        Material(set, "cheap_swap", "UnlitGeneric", "yellow");
        set.Add("materials/lab/chart.vtf", Texture(0xdc1824, 0x28c83c, 0x2454e0, 0xeec64a));
        set.Add("materials/lab/ink.vtf", Texture(0xa06030, alpha: 0));
        set.Add("materials/lab/green.vtf", Texture(0x24a848));
        set.Add("materials/lab/blue.vtf", Texture(0x2448b4));
        set.Add("materials/lab/yellow.vtf", Texture(0xc8bc28));
        return set;
    }

    internal static void Material(ModelSet set, string name, string shader, string texture, string options = "") =>
        set.Add($"materials/lab/{name}.vmt",
            Encoding.ASCII.GetBytes($"\"{shader}\" {{ \"$basetexture\" \"lab/{texture}\" {options} }}"));

    // RGBA8888, 4x4, one frame and mip, no thumbnail. A high-res image
    // resource descriptor is present for the 7.4/7.5 version-boundary pair.
    internal static byte[] Texture(int topLeft, int? topRight = null, int? bottomLeft = null, int? bottomRight = null,
        byte alpha = 255, int minor = 2)
    {
        int start = minor >= 3 ? 88 : 80;
        var file = new byte[start + 64];
        "VTF\0"u8.CopyTo(file);
        Ints(file, 4, 7, minor, start);
        Shorts(file, 16, 4, 4);
        Ints(file, 20, alpha == 255 ? 0 : 0x2000);
        Shorts(file, 24, 1);
        Float(file, 48, 1);
        file[56] = 1;
        Ints(file, 57, -1);
        Shorts(file, 63, 1);
        if (minor >= 3)
        {
            Ints(file, 68, 1);
            Ints(file, 80, 0x30, start);
        }
        for (int i = 0; i < 16; i++)
        {
            int color = (i < 8 ? i % 4 < 2 ? topLeft : topRight : i % 4 < 2 ? bottomLeft : bottomRight) ?? topLeft;
            BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(start + i * 4), (uint)color << 8 | alpha);
        }
        return file;
    }

    internal static void Float(byte[] data, int start, params float[] values)
    {
        foreach (float value in values)
        {
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(start), value);
            start += 4;
        }
    }

    internal static void Text(byte[] data, int at, string text) => Encoding.ASCII.GetBytes(text + "\0", data.AsSpan(at));

    internal static void Shorts(byte[] data, int start, params short[] values)
    {
        foreach (short value in values)
        {
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(start), value);
            start += 2;
        }
    }

    private static byte[] Mdl(int version)
    {
        var file = ModelFixtures.Source(version);
        const int models = 1800, meshes = models + 2 * 148, textures = meshes + 6 * 116;
        const int names = textures + 4 * 64, skins = names + 4 * 16;
        Array.Resize(ref file, skins + 12);
        Ints(file, 76, file.Length);
        // Keep a nonzero inverse bind. X starts at bind and advances one unit.
        Shorts(file, 1696 + 12, 0, 4);
        Ints(file, 976 + 4, 2, 1, models - 976);
        Text(file, models, "array.smd");
        Text(file, models + 148, "single.smd");
        Ints(file, models + 72, 5, meshes - models, 20, 0, 0);
        Ints(file, models + 148 + 72, 1, meshes + 5 * 116 - models - 148, 4, 20 * 48, 20 * 16);
        int[] refs = [0, 1, 2, 1, 2, 0];
        for (int i = 0; i < refs.Length; i++)
        {
            int mesh = meshes + 116 * i;
            Ints(file, mesh, refs[i], models + (i == 5 ? 148 : 0) - mesh, 4, i % 5 * 4);
            Ints(file, mesh + 32, i);
            Ints(file, mesh + 52, 4, 3);
        }
        Ints(file, 204, 4, textures);
        string[] labels = ["signal", "custom", "broken", "swap"];
        for (int i = 0; i < labels.Length; i++)
        {
            int texture = textures + 64 * i;
            Ints(file, texture, names + 16 * i - texture);
            Text(file, names + 16 * i, labels[i]);
        }
        Ints(file, 220, 3, 2, skins);
        Shorts(file, skins, 0, 1, 2, 3, 1, 2);
        return file;
    }

    private static byte[] Vvd()
    {
        const int vertices = 64 + 12 * 12, tangents = vertices + 24 * 48;
        var file = new byte[tangents + 24 * 16];
        "IDSV"u8.CopyTo(file);
        Ints(file, 4, 4, 0x10203040, 2, 24, 18);
        Ints(file, 48, 12, 64, vertices, tangents);
        for (int i = 0; i < 6; i++)
        {
            // Disk order BR,TL,TR,BL. Fixups produce TL,TR,BL,BR at LOD0,
            // then TL,TR,BL per mesh at LOD1, changing all subsequent bases.
            Ints(file, 64 + i * 24, 1, i * 4 + 1, 3, 0, i * 4, 1);
            for (int corner = 0; corner < 4; corner++)
            {
                int raw = i * 4 + (corner + 1) % 4;
                int v = vertices + 48 * raw;
                Float(file, v, 1);
                file[v + 15] = 1;
                float u = corner % 2, t = corner / 2;
                float centre = i == 5 ? 0 : 2 * i - 4;
                Float(file, v + 16, 0, centre + (u - .5f) * 1.5f, 1.5f - 3 * t);
                Float(file, v + 28, i is 3 or 4 ? 0 : 1, 0, i is 3 or 4 ? 1 : 0, u, t);
                Float(file, tangents + 16 * raw, 0, 1, 0, -1);
            }
        }
        return file;
    }

    private static byte[] Vtx(int version)
    {
        var file = new byte[2048];
        Ints(file, 0, 7, 32, 0x00030003, 3, 0x10203040, 2, 36, 1, 52);
        Ints(file, 44, 2, 124 - 44);
        Ints(file, 52, 2, 8, 2, 76 - 60, 2, 100 - 68);
        Shorts(file, 124, 0);
        Ints(file, 126, 136 - 124);
        Shorts(file, 130, 3);
        Ints(file, 132, 144 - 130);
        Text(file, 136, "cheap");
        Text(file, 144, "cheap_swap");
        int next = 160;
        for (int model = 0; model < 2; model++)
        for (int level = 0; level < 2; level++)
        {
            int lod = 76 + 24 * model + 12 * level;
            int count = model == 0 ? 5 : 1;
            int meshes = next;
            next += count * 9;
            Ints(file, lod, count, meshes - lod);
            Float(file, lod + 8, 15 * level);
            for (int i = 0; i < count; i++)
            {
                int mesh = meshes + i * 9, group = next;
                Ints(file, mesh, 1, group - mesh);
                // VTX stores vertices in yet another order. Front faces in the
                // source file are clockwise when seen from +X.
                short[] map = level == 0 ? [1, 2, 0, 3] : [1, 2, 0];
                bool strip = level == 0 && i == 0;
                short[] indices = level == 1 ? [2, 0, 1] : strip ? [2, 0, 1, 3] : [2, 0, 1, 1, 0, 3];
                int index = group + 25 + 9 * map.Length, primitive = index + indices.Length * 2;
                Ints(file, group, map.Length, 25, indices.Length, index - group, 1, primitive - group);
                for (int j = 0; j < map.Length; j++)
                {
                    int vertex = group + 25 + 9 * j;
                    file[vertex + 3] = 1;
                    Shorts(file, vertex + 4, map[j]);
                }
                Shorts(file, index, indices);
                Ints(file, primitive, indices.Length, 0, map.Length, 0);
                Shorts(file, primitive + 16, 1);
                file[primitive + 18] = (byte)(strip ? 2 : version == 49 ? 0 : 1);
                next = primitive + 27;
            }
        }
        return file[..next];
    }
}
