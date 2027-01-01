using System.Buffers.Binary;
using System.Numerics;
using System.Text;

namespace Pipewrench.Tests.Pwmv.E;

// Original IDST v10 data. A panel spans the YZ plane and faces +X. Pixel UVs
// cover its entire texture. Each panel gets its own mesh and texture slot.
internal sealed record Panel(int Rgb = 0x828282, int Flags = 0, int X = 0, int Y = 0,
    int Half = 2, bool Fan = false, Vector3? Normal = null, bool Split = false, int RepeatU = 1);

internal sealed class GoldFile
{
    private readonly byte[] data = new byte[128 * 1024];
    private int end = 244;
    private readonly int bones, sequence, groups, animation;

    private int Alloc(int size)
    {
        int offset = end;
        end += (size + 3) & ~3;
        return offset;
    }

    private void Text(int offset, string value) => Encoding.ASCII.GetBytes(value, data.AsSpan(offset));
    private void Ints(int offset, params int[] values)
    {
        foreach (var value in values)
        {
            BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset), value);
            offset += 4;
        }
    }
    private void Floats(int offset, params float[] values)
    {
        foreach (var value in values)
        {
            BinaryPrimitives.WriteSingleLittleEndian(data.AsSpan(offset), value);
            offset += 4;
        }
    }
    private void Shorts(int offset, params int[] values)
    {
        foreach (var value in values)
        {
            BinaryPrimitives.WriteInt16LittleEndian(data.AsSpan(offset), checked((short)value));
            offset += 2;
        }
    }

    internal GoldFile(Panel[]? panels = null, int blends = 1, bool bodyChoices = false,
        (string Name, int[][] Models)[]? parts = null)
    {
        panels ??= [new()];
        Text(0, "IDST");
        Ints(4, 10);
        Text(8, "guard.mdl");
        bones = Alloc(2 * 112);
        Ints(140, 2, bones);
        for (int i = 0; i < 2; i++)
        {
            int b = bones + 112 * i;
            Text(b, i == 0 ? "root" : "joint");
            Ints(b + 32, i - 1, 0, -1, -1, -1, -1, -1, -1);
            Floats(b + 88, 1, 1, 1, 1, 1, MathF.PI / 180);
        }
        Floats(bones + 112 + 64, 2, 0, 0);
        int box = Alloc(32), socket = Alloc(88);
        Ints(156, 1, box);
        Ints(box, 1, 3);
        Floats(box + 8, -1, -2, -3, 4, 5, 6);
        Ints(212, 1, socket);
        Text(socket, "tip");
        Ints(socket + 36, 1);
        Floats(socket + 40, 1, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1);

        sequence = Alloc(2 * 176);
        groups = Alloc(2 * 104);
        animation = Alloc(2 * 12 * blends);
        Ints(164, 1, sequence, 1, groups);
        Text(groups, "default");
        Text(sequence, "move");
        Floats(sequence + 32, 10);
        int ev = Alloc(76);
        Ints(ev, 1, 1004, 0);
        Text(ev + 12, "click.wav");
        Ints(sequence + 36, 1, 0, 0, 1, ev, 2);
        Ints(sequence + 120, blends, animation, blends > 1 ? 2 : 0, blends > 2 ? 4 : 0);
        Floats(sequence + 144, 255, 255);

        // Each submodel lists its panel slots. An empty list is a valid blank choice.
        parts ??= bodyChoices
            ? [("first", [[0], [1]]), ("second", [[2], [3]])]
            : [("plates", [Enumerable.Range(0, panels.Length).ToArray()])];
        int bodies = Alloc(76 * parts.Length), stride = 1;
        Ints(204, parts.Length, bodies);
        for (int i = 0; i < parts.Length; i++)
        {
            Body(bodies + 76 * i, parts[i].Name, stride, panels, parts[i].Models);
            stride *= parts[i].Models.Length;
        }

        int table = Alloc(80 * panels.Length), skins = Alloc(4 * panels.Length);
        Ints(180, panels.Length, table, end, panels.Length, 2, skins);
        for (int i = 0; i < panels.Length; i++)
        {
            Shorts(skins + i * 2, i);
            Shorts(skins + (i + panels.Length) * 2, panels.Length - 1 - i);
            var p = panels[i];
            int w = Width(p), h = Height(p), pixels = Alloc(w * h + 768);
            Text(table + 80 * i, $"panel{i}.bmp");
            Ints(table + 80 * i + 64, p.Flags, w, h, pixels);
            for (int row = 0; row < h; row++)
            for (int col = 0; col < w; col++)
                data[pixels + row * w + col] = (byte)(p.Split && col < w / 2 ? 255 : 37);
            int palette = pixels + w * h;
            data[palette + 37 * 3] = (byte)(p.Rgb >> 16);
            data[palette + 37 * 3 + 1] = (byte)(p.Rgb >> 8);
            data[palette + 37 * 3 + 2] = (byte)p.Rgb;
            data[palette + 765] = data[palette + 767] = 255; // index 255 is magenta, never a blue RGB key
        }
    }

    private static int Width(Panel p) => (p.Flags & 2) != 0 ? 64 : 16;
    private static int Height(Panel p) => (p.Flags & 2) != 0 ? 64 : 8;

    private void Body(int part, string name, int stride, Panel[] panels, params int[][] choices)
    {
        int models = Alloc(112 * choices.Length);
        Text(part, name);
        Ints(part + 64, choices.Length, stride, models);
        for (int i = 0; i < choices.Length; i++)
        {
            int model = models + 112 * i, count = choices[i].Length;
            int meshes = Alloc(20 * count), positions = Alloc(48 * count), normals = Alloc(12 * count);
            int normalBones = Alloc(count);
            Text(model, $"{name}{i}.smd");
            Ints(model + 72, count, meshes, 4 * count, Alloc(4 * count), positions, count, normalBones, normals);
            for (int j = 0; j < count; j++)
            {
                int slot = choices[i][j];
                var p = panels[slot];
                var n = p.Normal ?? Vector3.UnitX;
                Floats(normals + 12 * j, n.X, n.Y, n.Z);
                data[normalBones + j] = 1; // positions belong to root, normals to joint
                int cmd = Alloc(36);
                Ints(meshes + 20 * j, 2, cmd, slot, 1, j);
                Shorts(cmd, p.Fan ? -4 : 4);
                for (int k = 0; k < 4; k++)
                {
                    // Clockwise in the input. Strip TL, TR, BL, BR or fan TL, TR, BR, BL.
                    int corner = p.Fan && k >= 2 ? 5 - k : k;
                    int u = corner % 2, v = corner / 2, vertex = j * 4 + corner;
                    Floats(positions + vertex * 12, p.X, p.Y + (2 * u - 1) * p.Half, (1 - 2 * v) * p.Half);
                    Shorts(cmd + 2 + 8 * k, vertex, j, u * Width(p) * p.RepeatU, v * Height(p));
                }
            }
        }
    }

    internal void Channel(int lane, int bone, int axis, params int[] words)
    {
        int record = animation + (lane * 2 + bone) * 12;
        int stream = Alloc(words.Length * 2);
        Shorts(record + axis * 2, stream - record);
        Shorts(stream, words);
    }

    internal void Frames(int count) => Ints(sequence + 56, count);

    internal void CompetingOffset()
    {
        Channel(0, 0, 1, 0x0202, -20, -20);
        int alternate = Alloc(24);
        Ints(groups + 100, alternate - animation);
        Shorts(alternate + 2, 24);
        Shorts(Alloc(6), 0x0202, 20, 20);
    }

    internal void MotionAndController(float from, float to)
    {
        Floats(bones + 64, 5, 7, 9);
        Floats(bones + 88, 1, .5f, 1);
        Channel(0, 0, 1, 0x0202, -6, 2);
        Ints(sequence + 68, 1 | 4, 0); // remove X and Z from the root only
        int controller = Alloc(24);
        Ints(148, 1, controller);
        Ints(bones + 44, 0);
        Ints(controller, 0, 2);
        Floats(controller + 8, from, to);
    }

    internal void RotaryController()
    {
        int controller = Alloc(24);
        Ints(148, 1, controller);
        Ints(bones + 40 + 5 * 4, 0); // Z rotation, sixth entry at bone + 40
        Ints(controller, 0, 0x20);
        Floats(controller + 8, 30, 60);
    }

    internal void ExternalFirst()
    {
        Ints(164, 2, sequence, 2, groups);
        Text(groups + 104 + 32, "guard01.mdl");
        data.AsSpan(sequence, 176).CopyTo(data.AsSpan(sequence + 176));
        Text(sequence, "outside");
        Ints(sequence + 124, 76);
        Ints(sequence + 156, 1);
    }

    internal byte[] Bytes()
    {
        Ints(72, end);
        return data[..end];
    }
}
