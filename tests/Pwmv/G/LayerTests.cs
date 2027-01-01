using System.Numerics;
using Pipewrench.Tests.Models;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;
using static Pipewrench.Tests.Pwmv.B.RenderFixture;
using static Pipewrench.Tests.Pwmv.D.Models;
using static Pipewrench.Tests.Pwmv.F.Panels;
using static Pipewrench.Tests.Pwmv.G.Rig;

namespace Pipewrench.Tests.Pwmv.G;

public sealed class LayerTests
{
    // At 3/8 the layer clock is 1/4 and the weight is 1/2.
    // The result is the midpoint between X=1.75 and X=5.5.
    [Theory]
    [InlineData(.25, 1.5)]
    [InlineData(.375, 3.625)]
    [InlineData(.5, 6)]
    [InlineData(.625, 4.375)]
    [InlineData(.75, 2.5)]
    public void LayerUsesItsOwnCycleAndHalfOpenEnvelope(double frame, float x)
    {
        using var scene = SourceEntry.Load(ModelSet.Source(Layered()));
        var sample = scene.Evaluate(scene.Initial with { Frame = frame }, default);
        Assert.Equal(x, Assert.Single(sample.Pose.Bones).ToModel.M41, 5);
    }

    [Fact]
    public void PoseDrivenSplineUsesModelUnitsWithoutRemappingTheClock()
    {
        var file = Layered();
        Shorts(file, Layer + 2, 0);
        Ints(file, Layer + 4, 0x4000 | 0x40); // STUDIO_AL_POSE | STUDIO_AL_SPLINE
        Float(file, Layer + 8, -1, 3, 3, 4);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        // aim defaults to 0 degrees, 1/4 up the ramp. Smoothstep(1/4)
        // is 5/32. Both channels are sampled at half-cycle.
        var sample = scene.Evaluate(scene.Initial with { Frame = .5 }, default);
        Assert.Equal(2.625f, sample.Pose.Bones[0].ToModel.M41, 5);
    }

    [Theory]
    [InlineData(44, "sdk2013sp")]
    [InlineData(45, "sdk2013mp")]
    [InlineData(46, "sdk2013sp")]
    [InlineData(47, "sdk2013mp")]
    [InlineData(48, "sdk2013mp")]
    [InlineData(49, "sdk2013mp")]
    public void LayerReachesSkinAttachmentAndInspectedHitbox(int version, string template)
    {
        var set = ModelSet.Source(Layered(version));
        set.Context = set.Context with { Template = template };
        using var scene = SourceEntry.Load(set);
        Assert.Equal(template, scene.Info.Baseline);
        Assert.Equal(version == 49, scene.Info.Warnings.Any(w => w.Code == "unverified_format"));
        var sample = scene.Evaluate(scene.Initial with { Frame = .5 }, default);
        float InspectedX(string section) =>
            Assert.Single(scene.Inspect(section, sample, default).Rows).Fields.GetProperty("toModel")[12].GetSingle();

        Assert.Equal(4.5f, SourceEntry.Corners(sample).Min(v => v.Position.X)); // X=6 minus inverse bind
        Assert.Equal(12.5f, Assert.Single(sample.Pose.Attachments).ToModel.M41);
        Assert.Equal(12.5f, InspectedX("attachments"));
        Assert.Equal(6, InspectedX("hitboxes"));
        Assert.Equal(6, InspectedX("bones"));
        Assert.True(scene.Describe(scene.Initial).Features["autoLayers"].Status.Available);
        Assert.DoesNotContain(sample.Pose.Warnings, w => w.Code == "pose_incomplete");
    }

    [Fact, Trait("Category", "PwmvWarp")]
    public void WarpShowsRaisedTriangleAtLayerPeakAndReturnsToStart()
    {
        var set = ModelSet.Source(Layered());
        var vtx = StudioFile.Vtx();
        foreach (int group in new[] { 101, 195 }) Shorts(vtx, group + 52, 0, 2, 1);
        set.Add(ModelSet.Vtx, vtx);
        using var scene = SourceEntry.Load(set);
        using var renderer = Warp();
        // +Z camera, 16 px/unit, origin projects at y=24. Triangle spans
        // [-.5,.75] in X initially and [4.5,5.75] at the peak.
        Pixels DrawAt(double t, int sequence = 0)
        {
            var frame = scene.Evaluate(scene.Initial with { Frame = t, Sequence = sequence }, default);
            return renderer.Draw(new(frame, new(new Vector3(2.5f, .5f, 0), 4, 0, 90, 0, 90),
                Background, new(128, 128)));
        }
        var start = DrawAt(0);
        Assert.NotEqual(Background, start.Rgb(64, 22));
        start.Expect(64, 102, Background);
        // Sampling the layer directly verifies the second screen location.
        Assert.NotEqual(Background, DrawAt(.5, 1).Rgb(64, 102));
        var peak = DrawAt(.5);
        Assert.NotEqual(Background, peak.Rgb(64, 102));
        peak.Expect(64, 22, Background);
        Assert.Equal(start.Rgba.ToArray(), DrawAt(0).Rgba.ToArray());
    }

    [Fact]
    public void DeltaAutoplayUsesAbsoluteSecondsAndWrapsIndependently()
    {
        var file = Pair();
        Float(file, Anim + 8, 2); // duration 0.5 seconds
        Float(file, Anim + 108, 4); // two cycles during travel
        Ints(file, Anim + 112, STUDIO_DELTA | STUDIO_LOOPING);
        Ints(file, Second + 12, STUDIO_AUTOPLAY | STUDIO_DELTA | STUDIO_LOOPING);
        file[Samples + 21] |= 0x10; // STUDIO_ANIM_DELTA
        Shorts(file, Samples + 32, 0, 16); // additive 0..4
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        foreach (var (frame, x) in new[] { (.5, 2f), (.75, 4.5f), (.25, 3.5f), (1, 3f), (.75, 4.5f) })
        {
            var pose = scene.Evaluate(scene.Initial with { Frame = frame }, default).Pose;
            Assert.Equal(x, pose.Bones[0].ToModel.M41, 5);
        }
    }

    private static ModelSet Included()
    {
        var set = ModelSet.Source(Source(include: true));
        var file = Layered();
        Ints(file, 232, 0, 0); // animation-only include
        const int bones = 2560;
        Array.Resize(ref file, 3024);
        Ints(file, 76, file.Length);
        Ints(file, 156, 2, bones);
        Text(file, 3000, "extra");
        for (int i = 0; i < 2; i++)
        {
            int b = bones + 216 * i;
            file.AsSpan(408, 216).CopyTo(file.AsSpan(b));
            Ints(file, b, (i == 0 ? 3000 : 1324) - b);
            file[Samples + i * 20] = 1; // local bone 1 maps to master 0
        }
        Float(file, Keys + 4, 0, 1);
        Ints(file, 1552 + 8, 1);
        Float(file, 1552 + 24, 2.5f);
        Text(file, 1644, "probe");
        set.Add("models/demo/actions.mdl", file);
        return set;
    }

    [Fact]
    public void ImportedAttachmentUsesTheMasterBoneAndRetainsItsOwnOffset()
    {
        using var scene = SourceEntry.Load(Included());
        // Directly sample the imported second clip to isolate attachment mapping.
        var sample = scene.Evaluate(scene.Initial with { Sequence = 2, Frame = .5 }, default);
        Assert.Equal(new[] { "tip", "probe" }, sample.Pose.Attachments.Select(a => a.Name));
        var probe = sample.Pose.Attachments[1];
        Assert.Equal(0, probe.Bone);
        Assert.Equal(8.5f, probe.ToModel.M41);
        Assert.Equal(12.5f, sample.Pose.Attachments[0].ToModel.M41);
    }

    [Fact]
    public void LayerReferencesUseIncludeLocalIndicesAndReorderedBones()
    {
        using var scene = SourceEntry.Load(Included());
        Assert.Equal(new[] { "idle", "travel", "raise" }, scene.Describe(scene.Initial).Sequences.Select(x => x.Item.Name));
        var state = scene.Initial with { Frame = .5 };
        float X(int index) => Assert.Single(scene.Evaluate(state with { Sequence = index }, default).Pose.Bones).ToModel.M41;
        Assert.Equal(2, X(0));
        Assert.Equal(6, X(2));
        Assert.Equal(6, X(1)); // layer local 1 -> master 2
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ForwardDeclaredClipKeepsItsSlotWhenAnIncludeIsMissingOrResolved(bool present)
    {
        var root = Pair();
        Ints(root, 336, 1, 1720);
        Ints(root, 1720, 0, 8);
        Text(root, 1728, "models/demo/actions.mdl");
        Ints(root, Seq + 12, STUDIO_OVERRIDE);
        var set = ModelSet.Source(root);
        if (present)
        {
            var included = Pair();
            Ints(included, 232, 0, 0);
            Shorts(included, Samples + 12, 26, 34); // replacement X=8..10
            set.Add("models/demo/actions.mdl", included);
        }
        using var scene = SourceEntry.Load(set);
        var clips = scene.Describe(scene.Initial).Sequences;
        Assert.Equal(new[] { "travel", "raise" }, clips.Select(c => c.Item.Name));
        Assert.Equal(new[] { 0, 1 }, clips.Select(c => c.Item.Index));
        Assert.Equal(present ? 0 : 1, scene.Initial.Sequence);
        if (!present) Assert.Equal("missing_dependency", clips[0].Item.Status.Reason);
        var sample = scene.Evaluate(scene.Initial with { Frame = .5 }, default);
        Assert.Equal(present ? 9f : 6f, sample.Pose.Bones[0].ToModel.M41);
    }

    [Fact]
    public void InvalidLayerIndexIsRejectedBeforeSampling()
    {
        var file = Layered();
        Shorts(file, Layer, 2);
        var error = Assert.Throws<ViewerException>(() => SourceEntry.Load(ModelSet.Source(file)));
        Assert.Equal("invalid_model", error.Error.Code);
    }
}
