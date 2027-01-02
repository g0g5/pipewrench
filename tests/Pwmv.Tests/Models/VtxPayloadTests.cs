using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;

namespace Pwmv.Tests.Models;

public sealed class VtxPayloadTests
{
    [Theory]
    [InlineData(false, 48)]
    [InlineData(true, 48)]
    [InlineData(false, 49)]
    [InlineData(true, 49)]
    public void MultipleGroupsHaveOneLayoutDespitePaddingAndIdenticalMdlVersions(bool extended, int version)
    {
        const int groups = 89;
        int groupSize = extended ? 33 : 25, stripSize = extended ? 35 : 27;
        int strips = groups + 2 * groupSize + 16;
        int vertices = strips + 2 * stripSize;
        int indices = vertices + 54;
        var data = new byte[indices + 12];
        var basic = StudioFile.Vtx(lods: 1);
        basic.AsSpan(0, groups).CopyTo(data);
        ModelFixtures.Ints(data, 80, 2);
        data.AsSpan(strips - 16, 16).Fill(0xcc);
        for (int i = 0; i < 2; i++)
        {
            int group = groups + i * groupSize, strip = strips + i * stripSize;
            ModelFixtures.Ints(data, group, 3, vertices + 27 * i - group, 3, indices + 6 * i - group, 1, strip - group);
            basic.AsSpan(groups + 58, 27).CopyTo(data.AsSpan(strip));
            basic.AsSpan(groups + 25, 27).CopyTo(data.AsSpan(vertices + 27 * i));
            basic.AsSpan(groups + 52, 6).CopyTo(data.AsSpan(indices + 6 * i));
            if (extended) ModelFixtures.Ints(data, group + 25, 0, data.Length - group);
        }
        using var set = ModelSet.Source(StudioFile.Source("mug", version: version));
        set.Add(ModelSet.Vtx, data);
        var doc = new ModelReader().Read(set.Root, set, default);
        var vtx = Assert.IsType<SourceVtxFileData07>(doc.Vtx);
        var mesh = vtx.theVtxBodyParts[0].theVtxModels[0].theVtxModelLods[0].theVtxMeshes[0];
        Assert.Equal(2, mesh.theVtxStripGroups.Count);
        for (int i = 0; i < 2; i++)
        {
            var group = mesh.theVtxStripGroups[i];
            Assert.Equal(extended ? data.Length - groups - groupSize * i : 0, group.topologyIndexOffset);
            Assert.Equal(3, Assert.Single(group.theVtxStrips).indexCount);
            Assert.Equal(new ushort[] { 0, 1, 2 }, group.theVtxIndexes);
        }
        set.AssertClosed();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExtendedTopologyCannotMasqueradeAsASecondCompactStrip(bool corrupt)
    {
        const int group = 89, strips = group + 33, vertices = strips + 70;
        const int indices = vertices + 54, topology = indices + 12;
        var basic = StudioFile.Vtx(lods: 1);
        var data = new byte[topology + 12];
        basic.AsSpan(0, group).CopyTo(data);
        ModelFixtures.Ints(data, group, 6, vertices - group, 6, indices - group, 2, strips - group);
        ModelFixtures.Ints(data, group + 25, 6, topology - group);
        for (int i = 0; i < 2; i++)
        {
            basic.AsSpan(group + 25, 27).CopyTo(data.AsSpan(vertices + 27 * i));
            int strip = strips + 35 * i;
            ModelFixtures.Ints(data, strip, 3, 3 * i, 3, 3 * i);
            data[strip + 18] = 1;
            ModelFixtures.Ints(data, strip + 27, 3, 3 * i);
            for (int j = 0; j < 3; j++)
                data[topology + 2 * (3 * i + j)] = data[indices + 2 * (3 * i + j)] = (byte)(3 * i + j);
        }
        // At stride 27 the first strip's topology pair and the second strip's
        // index pair look like a valid (3, 0, 3, 3) record. Only stride 35
        // reaches the corrupted vertex range.
        if (corrupt) ModelFixtures.Ints(data, strips + 35 + 8, 7, 0);
        using var set = ModelSet.Source();
        var reader = new ModelReader();
        set.Add(ModelSet.Vtx, data);
        if (corrupt)
        {
            var error = Assert.Throws<ViewerException>(() => reader.Read(set.Root, set, default));
            Assert.Equal("invalid_model", error.Error.Code);
        }
        else
        {
            var vtx = Assert.IsType<SourceVtxFileData07>(reader.Read(set.Root, set, default).Vtx);
            var mesh = vtx.theVtxBodyParts[0].theVtxModels[0].theVtxModelLods[0].theVtxMeshes[0];
            var parsed = Assert.Single(mesh.theVtxStripGroups);
            Assert.Equal(3, parsed.theVtxStrips[1].vertexMeshIndex);
            Assert.Equal(parsed.theVtxIndexes, parsed.theVtxTopologyIndexes);
        }
        set.AssertClosed();
    }

    [Theory]
    [InlineData("topology-outside")]
    [InlineData("topology-overlap")]
    [InlineData("strip-topology-range")]
    [InlineData("index-range")]
    [InlineData("vertex-range")]
    [InlineData("bone-table-overlap")]
    [InlineData("bone-table-outside")]
    [InlineData("index-value")]
    [InlineData("original-vertex")]
    public void InvalidPayloadIsNotReinterpretedAsPadding(string fault)
    {
        // A single group and strip leave the same common fields under either
        // stride. Ignoring the last eight bytes would hide corrupt topology.
        const int group = 89, strip = group + 66, vertices = strip + 70, indices = vertices + 54;
        var data = StudioFile.ExtendedVtx(0);
        ModelFixtures.Ints(data, 80, 1);
        switch (fault)
        {
            case "topology-outside": ModelFixtures.Ints(data, group + 25, 3, data.Length - group - 5); break;
            case "topology-overlap": ModelFixtures.Ints(data, group + 25, 3, indices - group); break;
            case "strip-topology-range": ModelFixtures.Ints(data, strip + 27, 1, 0); break;
            case "index-range": ModelFixtures.Ints(data, strip + 4, 1); break;
            case "vertex-range": ModelFixtures.Ints(data, strip + 12, 1); break;
            case "bone-table-overlap": ModelFixtures.Ints(data, strip + 19, 1, vertices - strip); break;
            case "bone-table-outside": ModelFixtures.Ints(data, strip + 19, 1, data.Length - strip - 7); break;
            case "index-value": data[indices] = 3; break;
            case "original-vertex": data[vertices + 4] = 3; break;
        }
        using var set = ModelSet.Source();
        set.Add(ModelSet.Vtx, data);
        var error = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default));
        Assert.Equal("invalid_model", error.Error.Code);
        Assert.Equal(ModelSet.Vtx, error.Error.Path);
        set.AssertClosed();
    }
}
