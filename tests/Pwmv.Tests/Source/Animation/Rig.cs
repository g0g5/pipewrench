using Pwmv.Tests.Models;
using static Pwmv.Tests.Models.ModelFixtures;
using static Pwmv.Tests.Source.Panels;

namespace Pwmv.Tests.Source.Animation;

// Extend the in-memory mug with two independent MDL clips. Both use a
// 1.5-unit rest offset and a 1/4-unit X step. No production pose helpers.
internal static class Rig
{
    internal const int Anim = 1800, Seq = 2000, Layer = 2424, Keys = 2448;
    internal const int Second = Seq + 212, Samples = 2480;

    internal static byte[] Pair(int version = 48)
    {
        var file = ModelFixtures.Source(version);
        Array.Resize(ref file, 2560);
        Ints(file, 76, file.Length);
        Ints(file, 180, 2, Anim, 2, Seq);
        for (int i = 0; i < 2; i++)
        {
            int a = Anim + i * 100, s = Seq + i * 212, name = 2520 + i * 16;
            int samples = Samples + i * 20;
            Text(file, name, i == 0 ? "travel" : "raise");
            Ints(file, a, -a, name - a);
            Float(file, a + 8, 24);
            Ints(file, a + 16, 2);
            Ints(file, a + 56, samples - a);
            file.AsSpan(1696, 20).CopyTo(file.AsSpan(samples));
            Ints(file, s, -s, name - s, 0);
            Ints(file, s + 56, 1, Keys + i * 2 - s, 0, 1, 1, -1, -1);
            Ints(file, s + 156, Keys + 4 - s);
        }
        Shorts(file, Keys, 0, 1);
        Float(file, Keys + 4, 1);
        Shorts(file, Samples + 32, 14, 22); // travel 1..3, raise 5..7
        return file;
    }

    internal static byte[] Layered(int version = 48)
    {
        var file = Pair(version);
        Ints(file, Seq + 148, 1, Layer - Seq);
        Shorts(file, Layer, 1, -1);
        Float(file, Layer + 8, .25f, .5f, .5f, .75f);
        return file;
    }
}
