using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Models;
using Pwmv.Core.Models;

namespace Pipewrench.Tests.Pwmv.D;

public sealed class VtxLayoutTests
{
    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 7)]
    [InlineData(false, 8)] // Same first strip offset as the unpadded extended layout.
    [InlineData(false, 16)]
    [InlineData(true, 0)] // Extended headers may have empty topology fields, just like zero padding.
    [InlineData(true, 8, true)]
    public void PaddingAfterGroupTableDoesNotChangeStripStride(bool extended, int padding, bool hasTopology = false)
    {
        using var set = ModelSet.Source(StudioFile.Source("mug", version: 45));
        set.Add(ModelSet.Vtx, TwoStrips(extended, padding, hasTopology));
        var doc = new ModelReader().Read(set.Root, set, default);
        var vtx = Assert.IsType<SourceVtxFileData07>(doc.Vtx);
        var model = Assert.Single(Assert.Single(vtx.theVtxBodyParts).theVtxModels);
        var mesh = Assert.Single(Assert.Single(model.theVtxModelLods).theVtxMeshes);
        var group = Assert.Single(mesh.theVtxStripGroups);
        Assert.Equal(new[] { (0, 3), (3, 3) }, group.theVtxStrips.Select(s => (s.indexMeshIndex, s.indexCount)));
        Assert.Equal(new ushort[] { 0, 1, 2, 2, 1, 0 }, group.theVtxIndexes);
        Assert.Equal(new ushort[] { 1, 0, 2 }, group.theVtxVertexes.Select(v => v.originalMeshVertexIndex));
        if (hasTopology) Assert.Equal(group.theVtxIndexes, group.theVtxTopologyIndexes);
        set.AssertClosed();
    }

    private static byte[] TwoStrips(bool extended, int padding, bool hasTopology)
    {
        // Reuse only the one-LOD fixture's prefix and three 9-byte vertex records.
        var source = StudioFile.Vtx(lods: 1);
        const int group = 89;
        int strips = group + (extended ? 33 : 25) + padding;
        int stride = extended ? 35 : 27;
        int vertices = strips + 2 * stride;
        int indices = vertices + 3 * 9;
        int topology = indices + 6 * 2;
        var bytes = new byte[topology + (hasTopology ? 12 : 0)];
        source.AsSpan(0, group).CopyTo(bytes);
        Models.Ints(bytes, group, 3, vertices - group, 6, indices - group, 2, strips - group);
        bytes[group + 24] = 2; // hardware skinned
        for (int i = 0; i < 2; i++)
        {
            int strip = strips + i * stride;
            Models.Ints(bytes, strip, 3, 3 * i, 3, 0);
            bytes[strip + 16] = 1; // one bone
            bytes[strip + 18] = 1; // triangle list
            if (hasTopology) Models.Ints(bytes, strip + 27, 3, 3 * i);
        }
        source.AsSpan(group + 25, 27).CopyTo(bytes.AsSpan(vertices));
        // Swap the first two vertex references to exercise non-identity mesh mapping.
        bytes[vertices + 4] = 1;
        bytes[vertices + 9 + 4] = 0;
        ReadOnlySpan<byte> triangles = [0, 0, 1, 0, 2, 0, 2, 0, 1, 0, 0, 0];
        triangles.CopyTo(bytes.AsSpan(indices));
        if (hasTopology)
        {
            Models.Ints(bytes, group + 25, 6, topology - group);
            triangles.CopyTo(bytes.AsSpan(topology));
        }
        return bytes;
    }
}
