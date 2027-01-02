using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;

namespace Pwmv.Tests.Models;

public sealed class VtxTableTests
{
    // StudioFile.Vtx(lods: 1) has one mesh, with the group starting at byte 89.
    private const int Group = 89;
    private static readonly ushort[] Triangle = [0, 1, 2];

    private static byte[] Layout(bool extended, int groupPad, int stripCount, int stripPad, bool bones, bool topology)
    {
        var basic = StudioFile.Vtx(lods: 1);
        int strips = Group + (extended ? 33 : 25) + groupPad;
        int stride = extended ? 35 : 27;
        int changes = strips + stripCount * stride + stripPad;
        int vertices = changes + (bones ? stripCount * 8 : 0);
        int indices = vertices + 27;
        int topologyStart = indices + stripCount * 6;
        var data = new byte[topologyStart + (topology ? stripCount * 6 : 0)];
        basic.AsSpan(0, Group).CopyTo(data);
        ModelFixtures.Ints(data, Group, 3, vertices - Group, 3 * stripCount, indices - Group, stripCount, strips - Group);
        data[Group + 24] = 2;
        if (topology) ModelFixtures.Ints(data, Group + 25, 3 * stripCount, topologyStart - Group);
        basic.AsSpan(Group + 25, 27).CopyTo(data.AsSpan(vertices));
        for (int i = 0; i < stripCount; i++)
        {
            int strip = strips + i * stride;
            basic.AsSpan(Group + 58, 27).CopyTo(data.AsSpan(strip));
            ModelFixtures.Ints(data, strip + 4, 3 * i);
            if (bones)
            {
                int change = changes + 8 * i;
                ModelFixtures.Ints(data, strip + 19, 1, change - strip);
                ModelFixtures.Ints(data, change, 0, 0); // hardware slot 0 maps to the root bone
            }
            basic.AsSpan(Group + 52, 6).CopyTo(data.AsSpan(indices + 6 * i));
            if (topology)
            {
                ModelFixtures.Ints(data, strip + 27, 3, 3 * i);
                basic.AsSpan(Group + 52, 6).CopyTo(data.AsSpan(topologyStart + 6 * i));
            }
        }
        return data;
    }

    private static SourceVtxFileData07 Read(byte[] data)
    {
        using var set = ModelSet.Source();
        set.Add(ModelSet.Vtx, data);
        var doc = new ModelReader().Read(set.Root, set, default);
        set.AssertClosed();
        return Assert.IsType<SourceVtxFileData07>(doc.Vtx);
    }

    private static SourceVtxStripGroup07 SingleGroup(SourceVtxFileData07 vtx)
    {
        var model = Assert.Single(Assert.Single(vtx.theVtxBodyParts).theVtxModels);
        return Assert.Single(Assert.Single(Assert.Single(model.theVtxModelLods).theVtxMeshes).theVtxStripGroups);
    }

    private static void Reject(byte[] data)
    {
        var error = Assert.Throws<ViewerException>(() => Read(data)).Error;
        Assert.Equal("invalid_model", error.Code);
        Assert.Equal(ModelSet.Vtx, error.Path);
    }

    public static IEnumerable<object[]> Layouts()
    {
        foreach (var (extended, topology) in new[] { (false, false), (true, false), (true, true) })
        foreach (int groupPad in new[] { 0, 1, 7, 8, 9, 16, 24 })
        foreach (int stripCount in new[] { 1, 2, 3 })
        foreach (int stripPad in new[] { 0, 7, 8, 16, 24 })
        foreach (bool bones in new[] { false, true })
            yield return [extended, groupPad, stripCount, stripPad, bones, topology];
    }

    [Theory]
    [MemberData(nameof(Layouts))]
    public void StripAndBoneTablesSurviveIndependentPadding(bool extended, int groupPad, int stripCount,
        int stripPad, bool bones, bool topology)
    {
        var group = SingleGroup(Read(Layout(extended, groupPad, stripCount, stripPad, bones, topology)));
        Assert.Equal(stripCount, group.theVtxStrips.Count);
        Assert.Equal(Enumerable.Range(0, stripCount).SelectMany(_ => Triangle), group.theVtxIndexes);
        Assert.Equal(topology ? 3 * stripCount : 0, group.topologyIndexCount);
        if (topology) Assert.Equal(group.theVtxIndexes, group.theVtxTopologyIndexes);
        for (int i = 0; i < stripCount; i++)
        {
            var strip = group.theVtxStrips[i];
            Assert.Equal((3 * i, 3, 3), (strip.indexMeshIndex, strip.indexCount, strip.vertexCount));
            if (topology) Assert.Equal((3, 3 * i), (strip.unknownBytes01, strip.unknownBytes02));
            if (bones)
            {
                var change = Assert.Single(strip.theVtxBoneStateChanges);
                Assert.Equal((0, 0), (change.hardwareId, change.newBoneId));
            }
            else Assert.Empty(strip.theVtxBoneStateChanges ?? []);
        }
    }

    private static byte[] Material(int groupPad, bool afterStrip, bool replacement)
    {
        var data = Layout(false, groupPad, 1, 8, false, false);
        int location = Group + 25 + (afterStrip ? groupPad + 27 : 0);
        if (replacement)
        {
            // Header stays at 36. A six-byte replacement record and "m\0" fill the gap.
            ModelFixtures.Ints(data, 36, 1, location - 36);
            ModelFixtures.Ints(data, location + 2, 6);
            data[location + 6] = (byte)'m';
        }
        else ModelFixtures.Ints(data, 24, location); // relocate the eight-byte empty list header itself
        return data;
    }

    [Theory]
    [InlineData(0, true, false)]
    [InlineData(7, true, false)]
    [InlineData(8, true, false)]
    [InlineData(16, true, false)]
    [InlineData(8, false, false)]
    [InlineData(16, false, false)]
    [InlineData(0, true, true)]
    [InlineData(7, true, true)]
    [InlineData(8, true, true)]
    [InlineData(16, true, true)]
    [InlineData(8, false, true)]
    [InlineData(16, false, true)]
    public void MaterialTableCanFollowCompactGroupOrStrip(int groupPad, bool afterStrip, bool replacement)
    {
        var vtx = Read(Material(groupPad, afterStrip, replacement));
        var group = SingleGroup(vtx);
        Assert.Equal(0, group.topologyIndexCount);
        Assert.Equal(3, Assert.Single(group.theVtxStrips).indexCount);
        var list = Assert.Single(vtx.theVtxMaterialReplacementLists);
        Assert.Equal(replacement ? 1 : 0, list.replacementCount);
        if (replacement) Assert.Equal("m", Assert.Single(list.theVtxMaterialReplacements).theName);
    }

    // Position topology before the strip so that truncating only the strip cannot erase
    // the evidence for the 33/35-byte format. No other table or offset changes.
    private static byte[] ExtendedWithFinalStrip(int cut)
    {
        const int vertices = 122, indices = 149, topology = 155, strip = 161;
        var basic = StudioFile.Vtx(lods: 1);
        var data = new byte[196];
        basic.AsSpan(0, Group).CopyTo(data);
        ModelFixtures.Ints(data, Group, 3, vertices - Group, 3, indices - Group, 1, strip - Group);
        ModelFixtures.Ints(data, Group + 25, 3, topology - Group);
        basic.AsSpan(Group + 25, 33).CopyTo(data.AsSpan(vertices));
        basic.AsSpan(Group + 52, 6).CopyTo(data.AsSpan(topology));
        basic.AsSpan(Group + 58, 27).CopyTo(data.AsSpan(strip));
        ModelFixtures.Ints(data, strip + 27, 3, 0);
        return data[..^cut];
    }

    [Fact]
    public void CompleteExtendedStripRetainsItsTopology()
    {
        var group = SingleGroup(Read(ExtendedWithFinalStrip(0)));
        Assert.Equal(Triangle, group.theVtxTopologyIndexes);
        var strip = Assert.Single(group.theVtxStrips);
        Assert.Equal((3, 0), (strip.unknownBytes01, strip.unknownBytes02));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void TruncatedExtendedStripCannotFallBackToCompact(int cut) => Reject(ExtendedWithFinalStrip(cut));

    [Theory]
    [InlineData("bone-in-strip")]
    [InlineData("bone-in-vertices")]
    [InlineData("bone-outside")]
    [InlineData("material-in-group")]
    [InlineData("material-in-strip")]
    [InlineData("material-in-bones")]
    [InlineData("material-outside")]
    public void RealOverlapOrTruncationIsInvalidEvenWithCompactStrides(string fault)
    {
        // Keep the compact stride unambiguous: here a failure must be caused by the bad table.
        const int strip = Group + 25, changes = strip + 27, vertices = changes + 8;
        var data = Layout(false, 0, 1, 0, true, false);
        switch (fault)
        {
            case "bone-in-strip": ModelFixtures.Ints(data, strip + 23, 26); break;
            case "bone-in-vertices": ModelFixtures.Ints(data, strip + 23, vertices - strip); break;
            case "bone-outside": ModelFixtures.Ints(data, strip + 23, data.Length - strip - 7); break;
            case "material-in-group": ModelFixtures.Ints(data, 24, Group + 24); break;
            case "material-in-strip": ModelFixtures.Ints(data, 24, strip + 18); break;
            case "material-in-bones": ModelFixtures.Ints(data, 24, changes); break;
            case "material-outside": ModelFixtures.Ints(data, 24, data.Length - 7); break;
            default: throw new ArgumentOutOfRangeException(nameof(fault));
        }
        Reject(data);
    }

    [Fact]
    public void ReplacementRecordCannotConsumeLastByteOfCompactStrip()
    {
        const int stripEnd = Group + 25 + 27, record = stripEnd - 1;
        var data = Layout(false, 0, 1, 8, false, false);
        // Both records decode in isolation: the final strip byte and first material byte are zero.
        ModelFixtures.Ints(data, 36, 1, record - 36);
        ModelFixtures.Ints(data, record + 2, 6);
        data[record + 6] = (byte)'m';
        Reject(data);
    }

    [Theory]
    [InlineData("bone", 0, true)]
    [InlineData("bone", 7, true)]
    [InlineData("bone", 8, true)]
    [InlineData("bone", 16, true)]
    [InlineData("material-group", 8, true)]
    [InlineData("material-strip", 8, true)]
    [InlineData("replacement-group", 8, true)]
    [InlineData("replacement-strip", 8, true)]
    [InlineData("extended-cut", 0, true)]
    [InlineData("extended-cut", 1, false)]
    [InlineData("extended-cut", 7, false)]
    [InlineData("extended-cut", 8, false)]
    [InlineData("extended-cut", 9, false)]
    public void DecompilePublishesMeshOnlyForCompleteLayouts(string kind, int bytes, bool valid)
    {
        var data = kind switch
        {
            "bone" => Layout(false, bytes, 1, 0, true, false),
            "material-group" => Material(bytes, false, false),
            "material-strip" => Material(bytes, true, false),
            "replacement-group" => Material(bytes, false, true),
            "replacement-strip" => Material(bytes, true, true),
            "extended-cut" => ExtendedWithFinalStrip(bytes),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        using var cli = new PipewrenchCli();
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.mdl"), StudioFile.Source("mug", version: 48));
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.vvd"), StudioFile.Vvd());
        File.WriteAllBytes(Path.Combine(cli.Root, "mug.dx90.vtx"), data);
        var run = cli.Run("decompile", "-i", "mug.mdl", "-o", "out", "--json");
        var item = Assert.Single(run.Json.GetProperty("items").EnumerateArray());
        Assert.True(run.ExitCode == (valid ? 0 : 1), run.Stdout + run.Stderr);
        Assert.Equal(valid ? "succeeded" : "partial", item.GetProperty("status").GetString());
        Assert.Equal(valid ? 3 : 2, item.GetProperty("filesWritten").GetInt32());
        string mesh = Path.Combine(cli.Root, "out", "cup.smd");
        if (valid) Assert.Contains("triangles", File.ReadAllText(mesh));
        else
        {
            Assert.False(File.Exists(mesh));
            Assert.Contains(item.GetProperty("diagnostics").EnumerateArray(), d =>
                d.GetProperty("code").GetString() == "invalid_vtx" && d.GetProperty("path").GetString() == "mug.dx90.vtx");
        }
    }
}
