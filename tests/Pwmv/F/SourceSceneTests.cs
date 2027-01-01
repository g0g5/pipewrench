using System.Numerics;
using Pipewrench.Assets.Studio;
using Pipewrench.Tests.Pwmv.D;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;

namespace Pipewrench.Tests.Pwmv.F;

internal static class SourceEntry
{
    internal static IModelAdapter Adapter()
    {
        const string name = "Pwmv.Core.Source.SourceAdapter";
        var type = typeof(IModelAdapter).Assembly.GetType(name);
        Assert.True(type != null, $"Missing {name} in Pwmv.Core.");
        return Assert.IsAssignableFrom<IModelAdapter>(Activator.CreateInstance(type, nonPublic: true));
    }

    internal static IScene Load(ModelSet files)
    {
        try
        {
            var reader = new ModelReader();
            var model = reader.Read(files.Root, files, default);
            return Adapter().Create(model, files, reader, default);
        }
        catch
        {
            files.Dispose();
            throw;
        }
    }

    internal static Vertex[] Corners(SceneFrame frame) =>
        frame.Meshes.SelectMany(m => m.Indices.ToArray().Select(i => m.Vertices.Span[i])).ToArray();
}

public sealed class SourceSceneTests
{
    [Fact]
    public void AdapterClaimsOnlySource44Through49()
    {
        var adapter = SourceEntry.Adapter();
        foreach (int version in Enumerable.Range(0, 61).Concat([-1, 2531, int.MaxValue]))
            Assert.Equal(version is >= 44 and <= 49, adapter.Supports(version));
    }

    [Fact]
    public void BinaryFixtureReachesTheProductionReaderWithDistinctLodTables()
    {
        using var files = Panels.Create();
        var doc = new ModelReader().Read(files.Root, files, default);
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        Assert.Equal(2, Assert.Single(mdl.theBodyParts).theModels.Count);
        Assert.Equal(new short[] { 3, 1, 2 }, mdl.theSkinFamilies[1]);
        var vvd = Assert.IsType<SourceVvdFileData04>(doc.Vvd);
        Assert.Equal(24, vvd.theVertexes.Count);
        Assert.Equal(18, vvd.theFixedVertexesByLod[1].Count);
        Assert.Equal(-.75, vvd.theFixedVertexesByLod[1][15].positionY);
        var vtx = Assert.IsType<SourceVtxFileData07>(doc.Vtx);
        var lods = Assert.Single(vtx.theVtxBodyParts).theVtxModels[0].theVtxModelLods;
        Assert.Equal(5, lods[0].theVtxMeshes.Count);
        var group = Assert.Single(lods[0].theVtxMeshes[0].theVtxStripGroups);
        Assert.Equal(2, Assert.Single(group.theVtxStrips).flags);
        Assert.Equal("cheap_swap", vtx.theVtxMaterialReplacementLists[1].theVtxMaterialReplacements[1].theName);
        files.AssertClosed();
    }

    [Theory]
    [InlineData(44)]
    [InlineData(45)]
    [InlineData(46)]
    [InlineData(47)]
    [InlineData(48)]
    [InlineData(49)]
    public void ConvertsStripsAndListsToOutwardTrianglesAcrossVersions(int version)
    {
        var files = Panels.Create(version);
        using (var scene = SourceEntry.Load(files))
        {
            Assert.Equal(version, scene.Info.Version);
            Assert.Equal(version == 49 ? 1 : 0, scene.Info.Warnings.Count(w => w.Code == "unverified_format"));
            var initial = scene.Initial;
            Assert.Equal(0, initial.Skin);
            Assert.Equal(0, initial.Lod);
            Assert.Equal(0, initial.Bodygroups[0]);
            var frame = scene.Evaluate(initial, default);
            var vertices = SourceEntry.Corners(frame);
            Assert.Equal(30, vertices.Length);
            for (int i = 0; i < vertices.Length; i += 3)
            {
                var a = vertices[i].Position;
                var b = vertices[i + 1].Position;
                var c = vertices[i + 2].Position;
                Assert.Equal(new Vector3(4.5f, 0, 0), Vector3.Cross(b - a, c - a));
            }
            Assert.Equal(20, vertices.Select(v => v.Position).Distinct().Count());
            foreach (var vertex in vertices)
            {
                var p = vertex.Position;
                Assert.Equal(0, p.X);
                Assert.Equal(p.Y > 1 ? Vector3.UnitZ : Vector3.UnitX, vertex.Normal);
                Assert.Equal(new Vector4(0, 1, 0, -1), vertex.Tangent);
                Assert.Equal(new Vector2(p.Y > 2 * MathF.Round(p.Y / 2) ? 1 : 0, p.Z < 0 ? 1 : 0), vertex.Uv);
            }
            files.AssertClosed();
        }
        Assert.Equal(1, files.Disposals);
    }

    [Fact]
    public void SkinLodAndSubmodelChooseIndependentMaterialAndVertexBases()
    {
        using var scene = SourceEntry.Load(Panels.Create());
        var catalog = scene.Describe(scene.Initial);
        Assert.Equal(new[] { 0, 1 }, catalog.Skins.Select(s => s.Index));
        Assert.Equal(new[] { 0, 1 }, catalog.Lods.Select(l => l.Index));
        var part = Assert.Single(catalog.BodyGroups);
        Assert.Equal("part", part.Item.Name);
        Assert.Equal(2, part.Models.Count);
        var original = scene.Evaluate(scene.Initial, default);
        var before = SourceEntry.Corners(original);
        foreach (var (skin, lod, label) in new[] { (1, 0, "swap"), (1, 1, "cheap_swap"), (0, 1, "cheap"), (0, 0, "signal") })
        {
            var state = scene.Initial with { Skin = skin, Lod = lod, Bodygroups = new Dictionary<int, int> { [0] = 1 } };
            var one = scene.Evaluate(state, default);
            int index = skin == 1 ? 3 : 0;
            var material = Assert.Single(one.Meshes).Material;
            Assert.Equal(index, material.Index);
            Assert.Equal(label, material.Name);
            Assert.Empty(material.Warnings);
            var corners = SourceEntry.Corners(one);
            Assert.Equal(lod == 0 ? 6 : 3, corners.Length);
            Assert.All(corners, v => Assert.Equal(.75f, Math.Abs(v.Position.Y)));
            var rows = scene.Inspect("materials", one, default).Rows;
            Assert.Contains(rows, r => r.Index == index && r.Name == label);
        }
        var reduced = SourceEntry.Corners(scene.Evaluate(scene.Initial with { Lod = 1 }, default));
        Assert.Equal(15, reduced.Length);
        foreach (int centre in new[] { -4, -2, 0, 2, 4 })
        {
            Assert.Contains(reduced, v => v.Position == new Vector3(0, centre - .75f, 1.5f));
            Assert.Contains(reduced, v => v.Position == new Vector3(0, centre + .75f, 1.5f));
            Assert.Contains(reduced, v => v.Position == new Vector3(0, centre - .75f, -1.5f));
        }
        Assert.Equal(before, SourceEntry.Corners(original));
        Assert.Contains(original.Meshes, m => m.Material is { Index: 0, Name: "signal" });
    }

    [Fact]
    public void EvaluateRejectsInvalidAndCancelledCandidatesAndRetainsCommittedFrame()
    {
        using var scene = SourceEntry.Load(Panels.Create());
        var state = scene.Initial;
        var committed = scene.Evaluate(state, default);
        var before = SourceEntry.Corners(committed);
        foreach (var bad in new[]
        {
            state with { Skin = 2 }, state with { Lod = -1 }, state with { Frame = 1.01 },
            state with { Bodygroups = new Dictionary<int, int> { [0] = 2 } }
        })
            Assert.Equal(2, Assert.Throws<ViewerException>(() => scene.Evaluate(bad, default)).Error.ExitCode);
        Assert.ThrowsAny<OperationCanceledException>(() => scene.Evaluate(state with { Frame = 1 }, new(true)));
        Assert.Equal(before, SourceEntry.Corners(committed));
        Assert.Equal(before, SourceEntry.Corners(scene.Evaluate(state, default)));
    }
}
