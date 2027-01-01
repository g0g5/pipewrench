using System.Reflection;
using Pipewrench.Tests.Models;
using Pwmv.Core;
using Pwmv.Core.Contracts;
using static Pipewrench.Tests.Pwmv.C.ResourceFixture;

namespace Pipewrench.Tests.Pwmv.C;

public sealed class LocalResourceTests : IDisposable
{
    private readonly ResourceFixture f = new();
    public void Dispose() => f.Dispose();

    [Fact]
    public void RegisteredResolverOpensStandaloneModelAndItsSiblingWithoutGuessingEngine()
    {
        var model = StudioFile.Gold("guard", "skin.bmp", separateSequence: true);
        var group = StudioFile.SequenceGroup("guard");
        var path = f.Put("guard.mdl", model);
        var sibling = f.Put("guard01.mdl", group);

        // C can be tested before the renderer and scene loader register.
        var register = typeof(ViewerComposition).GetMethod("RegisterResources",
            BindingFlags.NonPublic | BindingFlags.Static);
        object?[] args = [null];
        register?.Invoke(null, args);
        var resolver = Assert.IsAssignableFrom<IResourceResolver>(args[0]);
        using var set = resolver.Open(new(path), default);
        Assert.Null(set.Context.Profile);
        Assert.Null(set.Context.Engine);
        Assert.Equal("guard.mdl", set.Root.VirtualPath);
        Verify(set.Root, path, model);
        Verify(set.Find("guard01.mdl", default), sibling, group);
        Assert.Null(set.Find("guard02.mdl", default));
    }

    [Fact]
    public void LocalRootWinsForModelCompanionsAndMaterialsBeforeGameFallback()
    {
        f.GameInfo("Game hl2");
        const string model = "models/demo/cup.mdl";
        var bytes = StudioFile.Source("cup");
        var path = f.Put("work/" + model, bytes);
        var vvd = StudioFile.Vvd();
        var localVvd = f.Put("work/models/demo/cup.vvd", vvd);
        f.Text("work/materials/props/ceramic.vmt", "local");
        f.Text("install/hl2/" + model, "other model");
        f.Text("install/hl2/models/demo/cup.vvd", "other vertices");
        f.Text("install/hl2/materials/props/ceramic.vmt", "other material");
        var vtx = StudioFile.Vtx();
        var gameVtx = f.Put("install/hl2/models/demo/cup.dx90.vtx", vtx);

        using var set = f.Resolver().Open(new(path, "demo"), default);
        Assert.Equal(f.At("work"), set.Context.LocalRoot);
        Assert.Equal(model, set.Root.VirtualPath.Replace('\\', '/'));
        Verify(set.Root, path, bytes);
        Verify(set.Find(model, default), path, bytes);
        Verify(set.Find("models/demo/cup.vvd", default), localVvd, vvd);
        Verify(set.Find("models/demo/cup.dx90.vtx", default), gameVtx, vtx);
        f.Expect(set, "materials/props/ceramic.vmt", "work/materials/props/ceramic.vmt", "local");
        Assert.False(File.Exists(f.At("work/models/demo/cup.dx90.vtx")));
        Assert.Equal("other model", File.ReadAllText(f.At("install/hl2/" + model)));
    }

    [Fact]
    public void MissingLocalInputDoesNotOpenASameNamedGameModel()
    {
        f.GameInfo("Game hl2");
        f.Text("install/hl2/models/cup.mdl", "game");
        var missing = f.At("work/models/cup.mdl");
        var resolver = f.Resolver();
        var error = Assert.Throws<ViewerException>(() => resolver.Open(new(missing, "demo"), default));
        Assert.Equal("model_not_found", error.Error.Code);
        Assert.Equal(1, error.Error.ExitCode);
        Assert.False(File.Exists(missing));
    }

    [Theory]
    [InlineData("work/guard.mdl")]
    [InlineData("work/models/props/models/guard.mdl")]
    public void LocalOpenDefersModelVersionAndAmbiguousPathChecksToLoader(string input)
    {
        f.GameInfo("Game hl2");
        f.Text("install/hl2/models/guard.mdl", "other");
        var model = StudioFile.Gold("guard", "skin.bmp");
        var path = f.Put(input, model);
        using var set = f.Resolver().Open(new(path, "demo"), default);
        Assert.Equal("source", set.Context.Engine);
        Verify(set.Root, path, model);
    }

    [Fact]
    public void VirtualLookupCannotReadOutsideMounts()
    {
        f.GameInfo("Game hl2");
        f.Text("install/hl2/models/cup.mdl", "model");
        var outside = f.Text("install/outside.vmt", "private");
        using var set = f.Resolver().Open(new("game:models/cup.mdl", "demo"), default);
        foreach (var name in new[] { "../outside.vmt", @"models\..\..\outside.vmt", outside })
        {
            // Invalid input may be rejected or treated as a miss, but must never become a disk hit.
            Resource? hit;
            try { hit = set.Find(name, default); }
            catch (ViewerException) { continue; }
            Assert.Null(hit);
        }
    }
}
