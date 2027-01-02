using System.Reflection;
using Pipewrench.Assets.Studio;
using Pwmv.Core;
using Pwmv.Core.Contracts;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class SceneLoaderTests
{
    // The test double ends at the engine boundary. It cannot supply any model data or frames.
    private sealed class Capture(int supported) : IModelAdapter
    {
        internal ModelDocument? Document { get; private set; }
        internal IModelReader? Reader { get; private set; }
        internal IResourceSet? Resources { get; private set; }
        internal Exception? Error { get; init; }
        internal CancellationToken Token { get; private set; }

        public bool Supports(int version) => version == supported;

        public IScene Create(ModelDocument model, IResourceSet resources, IModelReader reader, CancellationToken token)
        {
            Assert.Null(Document);
            Assert.Equal(supported, model.Mdl.version);
            Document = model;
            Resources = resources;
            Reader = reader;
            Token = token;
            if (Error != null) throw Error;
            return new Lease(model.Info, resources);
        }
    }

    private sealed class Lease(ModelInfo info, IResourceSet set) : IScene
    {
        public ModelInfo Info => info;
        public void Dispose() => set.Dispose();
        public ModelState Initial => throw new NotSupportedException();
        public Catalog Describe(ModelState state) => throw new NotSupportedException();
        public SceneFrame Evaluate(ModelState candidate, CancellationToken token) => throw new NotSupportedException();
        public Inspection Inspect(string section, SceneFrame frame, CancellationToken token) => throw new NotSupportedException();
    }

    [Fact]
    public void CompositionRegistersLoaderWithoutNeedingRendererOrMountedGames()
    {
        var register = typeof(ViewerComposition).GetMethod("RegisterLoader", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(register);
        var set = ModelSet.Source();
        var capture = new Capture(48);
        object?[] args = [set, new List<IModelAdapter> { capture }, null];
        register.Invoke(null, args);
        var loader = Assert.IsAssignableFrom<ISceneLoader>(args[2]);
        using var scene = loader.Load(new("game:" + Mug, "lab"), default);
        Assert.NotNull(capture.Document);
        Assert.Equal(48, scene.Info.Version);
    }

    [Theory]
    [InlineData(44, "sdk2013sp", "sdk2013sp")]
    [InlineData(45, "sdk2013mp", "sdk2013mp")]
    [InlineData(46, "hl2", "sdk2013mp")]
    [InlineData(47, null, "sdk2013mp")]
    [InlineData(48, "sdk2013sp", "sdk2013sp")]
    [InlineData(49, null, "sdk2013mp")]
    public void DispatchUsesVersionAndFrozenTemplateAndTransfersOwnership(int version, string? template, string baseline)
    {
        var set = ModelSet.Source(StudioFile.Source("mug", version: version));
        set.Context = SourceContext with { Template = template };
        var warning = new Warning("missing_mount", "not installed", Path: "extra");
        set.Warnings = [warning];
        var request = new OpenRequest("game:" + Mug, "lab", set.Context.GameDir);
        var selected = new Capture(version);
        var other = new Capture(10);
        using var cancel = new CancellationTokenSource();
        using (var scene = Entry.Loader(set, other, selected).Load(request, cancel.Token))
        {
            Assert.Equal(request, set.Request);
            Assert.Null(other.Document);
            Assert.Same(set, selected.Resources);
            Assert.Equal(cancel.Token, selected.Token);
            Assert.IsType<SourceMdlFileData49>(selected.Document!.Mdl);
            Assert.NotEmpty(Assert.IsType<SourceVvdFileData04>(selected.Document.Vvd).theVertexes);
            Assert.NotEmpty(Assert.IsType<SourceVtxFileData07>(selected.Document.Vtx).theVtxBodyParts);
            var info = scene.Info;
            Assert.Equal(request, info.Request);
            Assert.Equal(set.Context, info.Context);
            Assert.Equal(set.Root.Origin, info.Origin);
            Assert.Equal(version, info.Version);
            Assert.Equal(("source", "source-managed", baseline), (info.Engine, info.Backend, info.Baseline));
            Assert.Contains(warning, info.Warnings);
            Assert.Equal(version == 49, info.Warnings.Any(w => w.Code == "unverified_format"));
            set.AssertClosed();
            Assert.Equal(0, set.Disposals);
        }
        Assert.Equal(1, set.Disposals);
    }

    [Fact]
    public void Gold10LocalFileOutsideModelsDoesNotRequireProfile()
    {
        const string input = @"D:\work\sample.mdl";
        var set = new ModelSet("sample.mdl", StudioFile.Gold("sample", "coat.bmp"), LocalContext, input);
        using var scene = Entry.Loader(set, new Capture(10)).Load(new(input), default);
        Assert.Equal(("goldsrc", "goldsrc-managed", "hl25"), (scene.Info.Engine, scene.Info.Backend, scene.Info.Baseline));
        Assert.DoesNotContain(scene.Info.Warnings, w => w.Code == "unverified_format");
    }

    [Theory]
    [InlineData(6, true)]
    [InlineData(27, false)]
    [InlineData(37, true)]
    [InlineData(2531, false)]
    [InlineData(52, true)]
    [InlineData(53, false)]
    [InlineData(54, false)]
    [InlineData(59, true)]
    public void UnsupportedVersionPrecedesProfilePathGeometryAndAdapterSelection(int version, bool mismatchedProfile)
    {
        const string input = @"D:\work\sample.mdl";
        var bytes = version switch
        {
            6 => ModelFixtures.Gold6(),
            54 or 59 => ModelFixtures.Source(version),
            _ => StudioFile.Header(version)
        };
        var context = mismatchedProfile ? (version == 6 ? SourceContext : GoldContext) : LocalContext;
        var set = new ModelSet("sample.mdl", bytes, context, input);
        var adapter = new Capture(version); // Even a matching adapter cannot extend viewer support.
        var loader = Entry.Loader(set, adapter);
        var error = Assert.Throws<ViewerException>(() => loader.Load(new(input, context.Profile), default)).Error;
        Assert.Equal(("unsupported_mdl_version", 1), (error.Code, error.ExitCode));
        Assert.Null(adapter.Document);
        set.AssertClosed();
        Assert.Equal(1, set.Disposals);
    }

    [Fact]
    public void LocalSourceUsesTheSelectedLocalFileAndMountedCompanions()
    {
        const string input = @"D:\work\Models\demo\mug.mdl";
        var set = ModelSet.Source(local: input);
        set.Context = SourceContext with { LocalRoot = @"D:\work" };
        using var scene = Entry.Loader(set, new Capture(48)).Load(new(input, "lab"), default);
        Assert.Equal(new Origin(input), scene.Info.Origin);
        Assert.Contains(scene.Info.Dependencies, d => d.Origin == set.Files[Vvd].Origin);
    }

    [Theory]
    [InlineData(@"D:\work\mug.mdl", "mug.mdl", null)]
    [InlineData(@"D:\work\models\other\models\demo\mug.mdl", Mug, null)]
    [InlineData(@"D:\work\models\demo\mug.mdl", "models/other/mug.mdl", @"D:\work")]
    public void CannotGuessAmbiguousOrUnrelatedLocalSourcePaths(string input, string path, string? localRoot)
    {
        var set = new ModelSet(path, StudioFile.Source("mug", version: 48), SourceContext with { LocalRoot = localRoot }, input);
        set.Add(Path.ChangeExtension(path, ".dx90.vtx"), StudioFile.Vtx());
        set.Add(Path.ChangeExtension(path, ".vvd"), StudioFile.Vvd());
        CheckFailure(set, new(input, "lab"), "invalid_model_path", 2);
    }

    [Fact]
    public void AShadowingEntryCannotReplaceTheExplicitLocalSourceModel()
    {
        const string input = @"D:\work\models\demo\mug.mdl";
        var set = ModelSet.Source(local: input);
        set.Context = SourceContext with { LocalRoot = @"D:\work" };
        set.Add(Mug, StudioFile.Source("other", version: 48));
        var adapter = new Capture(48);
        var loader = Entry.Loader(set, adapter);
        var failure = Assert.Throws<ViewerException>(() => loader.Load(new(input, "lab"), default));
        Assert.Contains(failure.Error.Code, new[] { "invalid_model_path", "invalid_model" });
        Assert.Null(adapter.Document);
        Assert.Equal(1, set.Disposals);
    }

    [Fact]
    public void LocalSourceNeedsProfileEvenWithCompleteGeometry()
    {
        const string input = @"D:\work\models\demo\mug.mdl";
        var set = ModelSet.Source(local: input);
        set.Context = LocalContext;
        CheckFailure(set, new(input), "profile_required", 2);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ProfileMustMatchActualHeader(bool source)
    {
        var set = source ? ModelSet.Source() : new ModelSet(Guard, StudioFile.Gold("guard", "coat.bmp"), SourceContext);
        if (source) set.Context = GoldContext;
        CheckFailure(set, new("game:" + set.Root.VirtualPath, set.Context.Profile), "profile_mismatch", 2);
    }

    private static void CheckFailure(ModelSet set, OpenRequest request, string code, int exit)
    {
        var gold = new Capture(10);
        var source = new Capture(48);
        var loader = Entry.Loader(set, gold, source);
        var error = Assert.Throws<ViewerException>(() => loader.Load(request, default)).Error;
        Assert.Equal((code, exit), (error.Code, error.ExitCode));
        Assert.Null(source.Document);
        Assert.Null(gold.Document);
        Assert.Equal(1, set.Disposals);
        Assert.All(set.Streams, stream => Assert.False(stream.CanRead));
    }

    [Fact]
    public void IncludedAnimationOnlyModelUsesSameReaderAndNoMeshCompanions()
    {
        var set = ModelSet.Source(ModelFixtures.Source(include: true));
        var action = set.Add("models/demo/actions.mdl", StudioFile.Source("actions", mesh: false, version: 48));
        var capture = new Capture(48);
        using var scene = Entry.Loader(set, capture).Load(new("game:" + Mug, "lab"), default);
        var root = Assert.IsType<SourceMdlFileData49>(capture.Document!.Mdl);
        var path = Assert.Single(root.theModelGroups).theFileName;
        var included = capture.Resources!.Find(path, default);
        Assert.NotNull(included);
        var doc = capture.Reader!.Read(included, capture.Resources, default);
        Assert.Equal(action.Origin, doc.Info.Origin);
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        Assert.True(mdl.theMdlFileOnlyHasAnimations);
        Assert.Equal("root", Assert.Single(mdl.theBones).theName);
        Assert.Equal("idle", Assert.Single(mdl.theSequenceDescs).theName);
        Assert.Equal(24, Assert.Single(mdl.theAnimationDescs).fps);
        Assert.Null(doc.Vvd);
        Assert.Null(doc.Vtx);
        Assert.DoesNotContain(doc.Info.Dependencies, d => d.Problem != null);
        set.AssertClosed();
    }

    [Fact]
    public void AnimationOnlyModelCannotOpenAsRenderableRoot()
    {
        var set = new ModelSet(Mug, StudioFile.Source("actions", mesh: false, version: 48), SourceContext);
        CheckFailure(set, new("game:" + Mug, "lab"), "invalid_model", 1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ZeroOrMultipleMatchingAdaptersFailBeforeCreatingAnyScene(bool duplicate)
    {
        var set = ModelSet.Source();
        var a = new Capture(duplicate ? 48 : 10);
        var b = new Capture(duplicate ? 48 : 49);
        var loader = Entry.Loader(set, a, b);
        var error = Assert.Throws<ViewerException>(() => loader.Load(new("game:" + Mug, "lab"), default)).Error;
        if (!duplicate) Assert.Equal("unsupported_mdl_version", error.Code);
        Assert.Null(a.Document);
        Assert.Null(b.Document);
        Assert.Equal(1, set.Disposals);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AdapterFailureOrCancellationReleasesTheSet(bool cancel)
    {
        var set = ModelSet.Source();
        Exception failure = cancel ? new OperationCanceledException() : new ViewerException(new("invalid_model", "adapter"));
        var adapter = new Capture(48) { Error = failure };
        var loader = Entry.Loader(set, adapter);
        var actual = Record.Exception(() => loader.Load(new("game:" + Mug, "lab"), default));
        Assert.NotNull(adapter.Document);
        if (cancel) Assert.IsAssignableFrom<OperationCanceledException>(actual);
        else Assert.Equal("invalid_model", Assert.IsType<ViewerException>(actual).Error.Code);
        set.AssertClosed();
        Assert.Equal(1, set.Disposals);
    }
}
