using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;

namespace Pwmv.Tests.Models;

public sealed class VtxGlobalRangeTests
{
    private static SourceVtxFileData07 Read(byte[] data)
    {
        using var set = ModelSet.Source();
        set.Add(ModelSet.Vtx, data);
        var doc = new ModelReader().Read(set.Root, set, default);
        set.AssertClosed();
        return Assert.IsType<SourceVtxFileData07>(doc.Vtx);
    }

    private static void Reject(byte[] data)
    {
        var error = Assert.Throws<ViewerException>(() => Read(data));
        Assert.Equal("invalid_model", error.Error.Code);
        Assert.Equal(ModelSet.Vtx, error.Error.Path);
    }

    [Fact]
    public void TwoLodsCanPointBackToTheSameMaterialName()
    {
        var data = StudioFile.Vtx();
        int name = data.Length, records = name + 2, headers = records + 12;
        Array.Resize(ref data, headers + 16);
        ModelFixtures.Ints(data, 24, headers);
        data[name] = (byte)'m';
        for (int i = 0; i < 2; i++)
        {
            int list = headers + 8 * i, record = records + 6 * i;
            ModelFixtures.Ints(data, list, 1, record - list);
            ModelFixtures.Ints(data, record + 2, name - record);
        }
        var vtx = Read(data);
        Assert.Equal(2, vtx.theVtxMaterialReplacementLists.Count);
        Assert.All(vtx.theVtxMaterialReplacementLists, list =>
            Assert.Equal("m", Assert.Single(list.theVtxMaterialReplacements).theName));

        // Both records can decode independently with material index zero and
        // a null name. Unlike the name, they cannot share even one byte.
        Array.Clear(data, records, 12);
        ModelFixtures.Ints(data, headers + 8 + 4, records + 5 - (headers + 8));
        Reject(data);
    }

    [Theory]
    [InlineData(59)] // body part
    [InlineData(67)] // model
    [InlineData(79)] // LOD
    [InlineData(88)] // mesh
    [InlineData(113)] // strip group
    [InlineData(140)] // vertex
    [InlineData(146)] // index
    [InlineData(173)] // strip
    public void ReplacementNameCannotBorrowATerminatorFromAnotherTable(int address)
    {
        var data = StudioFile.Vtx(lods: 1);
        Assert.Equal(0, data[address]);
        ModelFixtures.Ints(data, 36, 1, 8); // record [44,50) lies entirely in free space
        ModelFixtures.Ints(data, 46, address - 44);
        Reject(data);
    }

    [Fact]
    public void NonzeroPaddingWithoutASpaceForTopologyIsNotEvidenceOfAnExtendedStrip()
    {
        const int group = 89;
        var source = StudioFile.Vtx(lods: 1);
        var data = new byte[source.Length + 8];
        source.AsSpan(0, group + 25).CopyTo(data);
        data.AsSpan(group + 25, 8).Fill(0x5a);
        source.AsSpan(group + 25).CopyTo(data.AsSpan(group + 33));
        ModelFixtures.Ints(data, group, 3, 33, 3, 60, 1, 66);
        var vtx = Read(data);
        var parsed = Assert.Single(vtx.theVtxBodyParts[0].theVtxModels[0].theVtxModelLods[0].theVtxMeshes[0].theVtxStripGroups);
        Assert.Equal(0, parsed.topologyIndexCount);
        Assert.Equal(3, Assert.Single(parsed.theVtxStrips).indexCount);
    }

    [Fact]
    public void EmptyMaterialListStillOwnsItsHeader()
    {
        var data = StudioFile.Vtx(lods: 1);
        ModelFixtures.Ints(data, 24, 76); // count zero in the LOD switch point, offset in the mesh header
        Reject(data);
    }
}
