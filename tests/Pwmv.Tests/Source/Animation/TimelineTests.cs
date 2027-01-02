using Pwmv.Tests.Models;
using Pwmv.Core.Contracts;
using Pwmv.Core.Source;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;
using static Pwmv.Tests.Models.ModelFixtures;
using static Pwmv.Tests.Source.Panels;
using static Pwmv.Tests.Source.Animation.Rig;

namespace Pwmv.Tests.Source.Animation;

public sealed class TimelineTests
{
    private static byte[] Blend()
    {
        var file = Pair();
        // 5 keys at 8 FPS and 9 at 24 FPS. RLE holds key 1 to the end.
        Float(file, Anim + 8, 8);
        Float(file, Anim + 108, 24);
        Ints(file, Anim + 16, 5);
        Ints(file, Anim + 116, 9);
        file[Samples + 11] = 5;
        file[Samples + 31] = 9;
        Ints(file, Seq + 56, 2, Keys - Seq, 0, 2, 1, 0, -1);
        Float(file, Seq + 84, -15, 0, 15, 0);
        Ints(file, Seq + 160, Keys + 8 - Seq);
        Float(file, Keys + 8, -15, 15, 0);
        return file;
    }

    [Theory]
    [InlineData("sdk2013sp", 25)]
    [InlineData("sdk2013mp", 24)]
    public void MergedParameterTableHonorsTheBranchLimit(string template, int count)
    {
        // studio_virtualmodel.cpp AppendPoseParameters: MP 93cc9fd caps
        // new master slots at 24. SP 77567eb retains the extra descriptor.
        var root = ModelFixtures.Source(include: true);
        Array.Resize(ref root, 2472);
        Ints(root, 76, root.Length);
        Ints(root, 300, 24, 1800);
        for (int i = 0; i < 24; i++)
        {
            int p = 1800 + 20 * i, name = 2280 + 8 * i;
            Ints(root, p, name - p);
            Float(root, p + 8, 0, 1);
            Text(root, name, $"axis{i}");
        }
        var set = ModelSet.Source(root);
        set.Context = set.Context with { Template = template };
        var included = ModelFixtures.Source();
        Ints(included, 232, 0, 0);
        set.Add("models/demo/actions.mdl", included);
        using var scene = SourceEntry.Load(set);
        var poses = scene.Inspect("poses", scene.Evaluate(scene.Initial, default), default).Rows;
        Assert.Equal(count, poses.Count);
        Assert.Equal("axis23", poses[23].Name);
        if (count > 24) Assert.Equal("aim", poses[24].Name);
    }

    [Fact]
    public void SharedPoseRangeDrivesIncludedBlendAndInspection()
    {
        var root = ModelFixtures.Source(include: true);
        Float(root, 1656 + 8, -15, 0);
        var included = Blend();
        Ints(included, 232, 0, 0);
        Float(included, 1656 + 8, 0, 30);
        Text(included, 1676, "AIM");
        var set = ModelSet.Source(root);
        set.Add("models/demo/actions.mdl", included);
        using var scene = SourceEntry.Load(set);
        var state = scene.Initial with { Sequence = 1, Frame = .75 };
        // Merged range -15..30 defaults to zero. At that value, the
        // -15 and 15 keys each carry half weight, not full weight on 15.
        var sample = scene.Evaluate(state, default);
        var param = Assert.Single(scene.Inspect("poses", sample, default).Rows);
        Assert.Equal(-15, param.Fields.GetProperty("min").GetDouble());
        Assert.Equal(30, param.Fields.GetProperty("max").GetDouble());
        Assert.Equal(0, param.Fields.GetProperty("default").GetDouble());
        Assert.Equal(6, scene.Describe(state).Sequences[1].MaxFrame);
        Assert.Equal(4.5f, sample.Pose.Bones[0].ToModel.M41, 5);
    }

    [Fact]
    public void NonDefaultBlendRecomputesTimelineWithoutMutatingDefaults()
    {
        using var files = ModelSet.Source(Blend());
        var original = Sampler.Create(files);
        var state = Sampler.State;
        void Check(ISourcePoseSampler sampler, int max, double fps, double duration, float x)
        {
            var clip = sampler.Sequences(state)[0];
            Assert.Equal(max + 1, clip.FrameCount);
            Assert.Equal(max, clip.MaxFrame);
            Assert.Equal(fps, clip.Fps, 5);
            Assert.Equal(duration, clip.Duration, 6);
            // Cycle 1/8 samples the first clip at frame .5 (X=2)
            // and the second at frame 1 (X=7).
            var pose = sampler.Sample(state with { Frame = max / 8d }, default);
            Assert.Equal(x, pose.Bones[0].ToModel.M41, 5);
        }
        Check(original, 6, 16, 1d / 2.5, 4.5f);
        var adjusted = Sampler.WithInputs(original, new Dictionary<string, float> { ["aim"] = 7.5f }, 0);
        Check(adjusted, 7, 20, 1d / 2.75, 5.75f);
        Check(original, 6, 16, 1d / 2.5, 4.5f);
    }

    [Fact]
    public void RealtimeUsesFixedSequenceSecondsEvenAtTheLastFrame()
    {
        var file = ModelFixtures.Source();
        Ints(file, 752 + 12, STUDIO_REALTIME);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        // fTime=duration at the endpoint, so the real-time phase wraps
        // to zero while the explicitly selected frame remains one.
        var state = scene.Initial with { Frame = 1 };
        var sample = scene.Evaluate(state, default);
        Assert.Equal(1, sample.State.Frame);
        Assert.Equal(1, sample.Pose.Bones[0].ToModel.M41);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void CyclePoseUsesNormalizedDefaultInsteadOfFrame(double frame)
    {
        var file = ModelFixtures.Source();
        Ints(file, 752 + 12, STUDIO_CYCLEPOSE);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        // aim spans -15..30, default 0 maps to 1/3 of the 1..3 X track.
        var sample = scene.Evaluate(scene.Initial with { Frame = frame }, default);
        Assert.Equal(5f / 3, sample.Pose.Bones[0].ToModel.M41, 5);
    }

    [Theory]
    [InlineData("sdk2013sp", 0)]
    [InlineData("sdk2013mp", 0)]
    [InlineData("sdk2013mp", 100)] // MP 93cc9fd CalcBoneAdj guards inputfield and uses encoded zero.
    public void ControllerAppliesItsStartAtEncodedZero(string template, int input)
    {
        var file = Pair();
        Ints(file, 164, 1, 2560);
        Array.Resize(ref file, 2616);
        Ints(file, 76, file.Length);
        Ints(file, 408 + 16, 0); // root Z controller
        Ints(file, 2560, 0, 4); // STUDIO_Z
        Float(file, 2568, 3, 11);
        Ints(file, 2576, 0, input);
        var set = ModelSet.Source(file);
        set.Context = set.Context with { Template = template };
        using var scene = SourceEntry.Load(set);
        var frame = scene.Evaluate(scene.Initial, default);
        Assert.Equal(3, frame.Pose.Bones[0].ToModel.M43);
        Assert.Equal(3, frame.Pose.Attachments[0].ToModel.M43);
    }

    [Theory]
    [InlineData(3, 3)]
    [InlineData(3.5, 3.50048828125)]
    [InlineData(4, 4)]
    public void FractionalTailUsesOverlappingRleKeyButExactLastFrameUsesPackedTerminal(double frame, float x)
    {
        // Five frames, stride 3. Section 1 contains frames 3 and 4 in
        // RLE. The independent RAWPOS terminal rounds frame 4 to a half.
        // SDK pAnim selects a section once, from the integer frame.
        var file = SectionedSource();
        Ints(file, 640 + 16, 5);
        Ints(file, 640 + 84, 3);
        Float(file, 408 + 72, 1f / 1024);
        file[1696 + 11] = 4;
        Shorts(file, 1696 + 14, 1536); // hold X=3 through the first overlap
        file.AsSpan(1696, 20).CopyTo(file.AsSpan(1720));
        Shorts(file, 1720 + 10, 0x0202, 1536, 2561); // X=3, 4 + 1/1024
        file[1744 + 1] = 1;
        Shorts(file, 1744 + 4, 0x4400, 0, 0); // half X=4
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var sample = scene.Evaluate(scene.Initial with { Frame = frame }, default);
        Assert.Equal(x, sample.Pose.Bones[0].ToModel.M41, 6);
    }

    private static ModelSet Segmented(bool withAni)
    {
        var file = SectionedSource();
        Ints(file, 348, 1400, 2, 1440);
        Text(file, 1400, ModelSet.Ani);
        Ints(file, 1448, 408, 428);
        Ints(file, 1792, 1, 0); // only the terminal section lives in ANI
        var set = ModelSet.Source(file);
        if (withAni)
        {
            var ani = Ani();
            Shorts(ani, 420, 22); // X=7, distinct from both embedded sections
            set.Add(ModelSet.Ani, ani);
        }
        return set;
    }

    [Fact]
    public void FractionalSeekCrossesFromMdlToExternalTerminalSection()
    {
        using var scene = SourceEntry.Load(Segmented(true));
        foreach (var (time, x) in new[] { (2d, 7f), (1.5, 5f), (1, 3f), (1.25, 4f), (0, 1f) })
        {
            var sample = scene.Evaluate(scene.Initial with { Frame = time }, default);
            Assert.Equal(x, sample.Pose.Bones[0].ToModel.M41, 5);
        }
        var error = Assert.Throws<ViewerException>(() => scene.Evaluate(scene.Initial with { Frame = 2.01 }, default));
        Assert.Equal("frame_out_of_range", error.Error.Code);
    }

    [Fact]
    public void AbsentExternalTerminalDoesNotFabricateKeysOrAClock()
    {
        using var scene = SourceEntry.Load(Segmented(false));
        Assert.Null(scene.Initial.Sequence);
        Assert.Null(scene.Initial.Frame);
        var clip = Assert.Single(scene.Describe(scene.Initial).Sequences);
        Assert.Equal(0, clip.Item.Index);
        Assert.Equal(new Availability(false, "missing_dependency", ModelSet.Ani), clip.Item.Status);
        Assert.Equal(1.5f, scene.Evaluate(scene.Initial, default).Pose.Bones[0].ToModel.M41);
        var error = Assert.Throws<ViewerException>(() =>
            scene.Evaluate(scene.Initial with { Sequence = 0, Frame = 2 }, default));
        Assert.Equal("missing_dependency", error.Error.Code);
    }
}
