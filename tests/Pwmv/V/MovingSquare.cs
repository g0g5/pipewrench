using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.A;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.E;
using Pipewrench.Tests.Pwmv.F;
using Pipewrench.Tests.Upack;
using static Pipewrench.Tests.Pwmv.D.Models;
using static Pipewrench.Tests.Pwmv.F.Panels;

namespace Pipewrench.Tests.Pwmv.V;

// Both engines draw the same two-unit square. Its root rises from Z=-2 to 0 to +2.
internal static class MovingSquare
{
    internal static byte[] Gold()
    {
        var file = new GoldFile([new(0x00cc00, Half: 1, Fan: true)]);
        file.Frames(3);
        file.Channel(0, 0, 2, 0x0303, -2, 0, 2);
        return file.Bytes();
    }

    internal static Dictionary<string, byte[]> SourceFiles(int version, bool extended)
    {
        var mdl = D.Models.Source(version);
        const int bone = 408, anim = 640, model = 992, mesh = 1140, hitbox = 1484, stream = 1696;
        Ints(mdl, model + 80, 4);
        Ints(mdl, mesh + 8, 4);
        Ints(mdl, mesh + 52, 4, 0);
        // Unlike v45+, v44 addresses the hitbox label from the beginning of the file.
        Ints(mdl, hitbox + 32, version == 44 ? 1720 : 1720 - hitbox);
        Text(mdl, 1720, "square");
        Float(mdl, bone + 80, .25f);
        Ints(mdl, anim + 16, 3);
        // STUDIO_ANIM_ANIMPOS. Z values begin six bytes after the channel table starts.
        Shorts(mdl, stream + 4, 0, 0, 6, 0x0303, -8, 0, 8);
        Ints(mdl, stream + 18, 255);
        return new()
        {
            [ModelSet.Mug] = mdl, [ModelSet.Vvd] = Vertices(), [ModelSet.Vtx] = Strips(extended),
            ["materials/lab/props/ceramic.vmt"] = "UnlitGeneric { \"$basetexture\" \"lab/green\" }"u8.ToArray(),
            ["materials/lab/green.vtf"] = Texture(0x00cc00)
        };
    }

    private static byte[] Vertices()
    {
        const int start = 64, tangents = start + 4 * 48;
        var vvd = new byte[tangents + 4 * 16];
        "IDSV"u8.CopyTo(vvd);
        Ints(vvd, 4, 4, 0x10203040, 1, 4);
        Ints(vvd, 48, 0, start, start, tangents);
        for (int i = 0; i < 4; i++)
        {
            int vertex = start + 48 * i, u = i % 2, v = i / 2;
            Float(vvd, vertex, 1);
            vvd[vertex + 15] = 1;
            Float(vvd, vertex + 16, 0, 2 * u - 1, 1 - 2 * v, 1, 0, 0, u, v);
            Float(vvd, tangents + 16 * i, 0, 1, 0, -1);
        }
        return vvd;
    }

    // VTX v7. Two separate triangle lists require reading the second strip at the
    // right stride. Both 25/27 and 33/35 occur in shipped Source v49 models.
    private static byte[] Strips(bool extended)
    {
        const int group = 89;
        int stride = extended ? 35 : 27, vertices = extended ? 33 : 25;
        int indices = vertices + 4 * 9, strips = indices + 12;
        var vtx = new byte[group + strips + 2 * stride];
        StudioFile.Vtx(lods: 1).AsSpan(0, group).CopyTo(vtx);
        Ints(vtx, group, 4, vertices, 6, indices, 2, strips);
        for (short i = 0; i < 4; i++)
        {
            int vertex = group + vertices + 9 * i;
            vtx[vertex + 3] = 1;
            Shorts(vtx, vertex + 4, i);
        }
        Shorts(vtx, group + indices, 0, 1, 2, 2, 1, 3);
        for (int i = 0; i < 2; i++)
        {
            int strip = group + strips + i * stride;
            Ints(vtx, strip, 3, i * 3, 3, i);
            Shorts(vtx, strip + 16, 1);
            vtx[strip + 18] = 1;
        }
        return vtx;
    }

    internal static string Install(Sandbox box, string template, string engine)
    {
        var config = box.DirectoryAt(".config/pipewrench");
        File.WriteAllText(Path.Combine(config, "profiles.toml"), $"""
            [profiles.test]
            id = "test"
            template = "{template}"
            [profiles.test.snapshot]
            name = "Square"
            engine = "{engine}"
            installDir = "{box.InRoot("install").Replace('\\', '/')}"
            """);
        var game = box.DirectoryAt("install/content");
        if (engine == "source")
            File.WriteAllText(Path.Combine(game, "gameinfo.txt"),
                "GameInfo { FileSystem { SearchPaths { Game \"|gameinfo_path|squares.vpk\" } } }");
        return game;
    }

    internal static string Pack(string game, Dictionary<string, byte[]> files)
    {
        string path = Path.Combine(game, "squares_dir.vpk");
        using var volume = File.Create(Path.Combine(game, "squares_001.vpk"));
        List<Packages.Entry> entries = [];
        foreach (var (name, bytes) in files)
        {
            entries.Add(new(name, bytes.Length, (int)volume.Position, 1));
            volume.Write(bytes);
        }
        Packages.Vpk(path, 2, "", [.. entries]);
        return path;
    }
}
