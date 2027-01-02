using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Tests.Models;
using static Pwmv.Tests.Models.ModelFixtures;
using static Pwmv.Tests.Source.Panels;

namespace Pwmv.Tests.Source;

public sealed class PoseTests
{
    [Theory]
    [InlineData(false, 0, 1)]
    [InlineData(false, .5, 2)]
    [InlineData(false, 1, 3)]
    [InlineData(true, .5, 2)]
    [InlineData(true, 1, 3)]
    public void EmbeddedAndExternalSamplesUseBindOffsetAndScale(bool external, double frame, float x)
    {
        var set = ModelSet.Source(ModelFixtures.Source(external: external));
        if (external) set.Add(ModelSet.Ani, Ani());
        using var scene = SourceEntry.Load(set);
        Assert.Equal(0, scene.Initial.Sequence);
        Assert.Equal(0, scene.Initial.Frame);
        var sequence = Assert.Single(scene.Describe(scene.Initial).Sequences);
        Assert.True(sequence.Item.Status.Available);
        Assert.Equal(2, sequence.FrameCount);
        Assert.Equal(1, sequence.MaxFrame);
        Assert.Equal(24, sequence.Fps);
        Assert.Equal(1d / 24, sequence.Duration, 6);
        var sample = scene.Evaluate(scene.Initial with { Frame = frame }, default);
        Assert.Equal(x, Assert.Single(sample.Pose.Bones).ToModel.M41, 5);
        Assert.Equal(x + 6.5f, Assert.Single(sample.Pose.Attachments).ToModel.M41, 5);
        Assert.Equal(7, Assert.Single(sample.Pose.Hitboxes).Max.Z);
        Assert.Contains(SourceEntry.Corners(sample), v => v.Position == new Vector3(x - 1.5f, 2, 0));
    }

    [Fact]
    public void SectionedAnimationUsesTerminalFrameAndInterpolatesAcrossBoundary()
    {
        using var scene = SourceEntry.Load(ModelSet.Source(SectionedSource()));
        Assert.Equal(2, Assert.Single(scene.Describe(scene.Initial).Sequences).MaxFrame);
        foreach (var (frame, x) in new[] { (2d, 4f), (1.5, 3.5f), (0, 1f), (1, 3f) })
        {
            var sample = scene.Evaluate(scene.Initial with { Frame = frame }, default);
            Assert.Equal(x, Assert.Single(sample.Pose.Bones).ToModel.M41, 5);
        }
    }

    // Sequence 0 uses the missing ANI. Sequence 1 references a separate
    // two-frame MDL block, so it remains playable with its original index.
    private static ModelSet MixedAnimations()
    {
        var mdl = ModelFixtures.Source(external: true);
        const int anims = 1800, sequences = anims + 200, keys = sequences + 424, label = keys + 20;
        Array.Resize(ref mdl, label + 28);
        Ints(mdl, 76, mdl.Length);
        Ints(mdl, 180, 2, anims, 2, sequences);
        Text(mdl, label, "local");
        for (int i = 0; i < 2; i++)
        {
            int anim = anims + 100 * i, seq = sequences + 212 * i, name = i == 0 ? 1332 : label;
            mdl.AsSpan(640, 100).CopyTo(mdl.AsSpan(anim));
            Ints(mdl, anim, -anim, name - anim);
            mdl.AsSpan(752, 212).CopyTo(mdl.AsSpan(seq));
            Ints(mdl, seq, -seq, name - seq, 1336 - seq);
            Ints(mdl, seq + 60, keys + 2 * i - seq);
            Ints(mdl, seq + 156, keys + 4 - seq);
        }
        Ints(mdl, anims + 100 + 52, 0, label + 8 - (anims + 100));
        Shorts(mdl, keys, 0, 1);
        Float(mdl, keys + 4, 1);
        ModelFixtures.Source().AsSpan(1696, 20).CopyTo(mdl.AsSpan(label + 8));
        return ModelSet.Source(mdl);
    }

    [Fact]
    public void MissingAniDisablesOnlyTheAffectedSequence()
    {
        using var scene = SourceEntry.Load(MixedAnimations());
        Assert.Equal(1, scene.Initial.Sequence);
        var choices = scene.Describe(scene.Initial).Sequences;
        Assert.Equal(new[] { 0, 1 }, choices.Select(s => s.Item.Index));
        Assert.False(choices[0].Item.Status.Available);
        Assert.Equal("missing_dependency", choices[0].Item.Status.Reason);
        Assert.Equal(ModelSet.Ani, choices[0].Item.Status.Path);
        Assert.True(choices[1].Item.Status.Available);
        Assert.Equal("local", choices[1].Item.Name);
        var last = scene.Evaluate(scene.Initial with { Frame = 1 }, default);
        Assert.Equal(3, Assert.Single(last.Pose.Bones).ToModel.M41);
    }

    [Fact]
    public void BindOnlyModelHasNoInventedTimeline()
    {
        var mdl = ModelFixtures.Source();
        Ints(mdl, 180, 0, 0, 0, 0);
        using var scene = SourceEntry.Load(ModelSet.Source(mdl));
        Assert.Null(scene.Initial.Sequence);
        Assert.Null(scene.Initial.Frame);
        Assert.Empty(scene.Describe(scene.Initial).Sequences);
        var sample = scene.Evaluate(scene.Initial, default);
        Assert.Equal(1.5f, Assert.Single(sample.Pose.Bones).ToModel.M41);
        Assert.Contains(SourceEntry.Corners(sample), v => v.Position == Vector3.Zero);
    }

    // Three bones at (1.5,0,0), (1.5,1,0) and (1.5,3,0) in bind space.
    // The root moves +X, the hinge turns through 90 degrees about Z and
    // the tip slides two units along its own Z. Each channel has two keys.
    internal static ModelSet Arm()
    {
        const int bones = 1800, weights = bones + 3 * 216, samples = weights + 12, evt = samples + 48;
        var mdl = ModelFixtures.Source();
        Array.Resize(ref mdl, evt + 128);
        Ints(mdl, 76, mdl.Length);
        Ints(mdl, 156, 3, bones);
        for (int i = 0; i < 3; i++)
        {
            int b = bones + i * 216;
            mdl.AsSpan(408, 216).CopyTo(mdl.AsSpan(b));
            Ints(mdl, b, evt + 80 + i * 8 - b, i - 1);
            Text(mdl, evt + 80 + i * 8, i switch { 0 => "base", 1 => "hinge", _ => "slide" });
            Float(mdl, b + 32, i == 0 ? 1.5f : 0, i, 0);
            Float(mdl, b + 80, .25f); // position scale Z
            Float(mdl, b + 92, MathF.PI / 4); // rotation scale Z
            Float(mdl, b + 124, i == 2 ? -3 : -i); // inverse bind Y
            int channel = samples + i * 16;
            mdl[channel] = (byte)i;
            mdl[channel + 1] = (byte)(i == 1 ? 8 : 4);
            Shorts(mdl, channel + 2, (short)(i == 2 ? 0 : 16));
            Shorts(mdl, channel + (i == 0 ? 4 : 8), 6);
            Shorts(mdl, channel + 10, 0x0202, 0, (short)(i == 1 ? 2 : i == 2 ? 8 : 4));
        }
        Ints(mdl, 640 + 56, samples - 640);
        Ints(mdl, 752 + 156, weights - 752);
        Float(mdl, weights, 1, 1, 1);
        Ints(mdl, 752 + 24, 1, evt - 752);
        Float(mdl, evt, .5f);
        Ints(mdl, evt + 4, 101);
        Text(mdl, evt + 12, "release");
        Ints(mdl, 1552 + 8, 2); // attachment on slide
        Ints(mdl, 1472 + 12, 1); // hitbox on hinge

        var vvd = StudioFile.Vvd();
        Float(vvd, 64, .25f, .25f, .5f);
        vvd[77] = 1;
        vvd[78] = 2;
        vvd[79] = 3;
        Float(vvd, 80, 2.5f, 1, 0, 1, 0, 0, .75f, .25f);
        Float(vvd, 208, 0, 1, 0, -1);
        var vtx = StudioFile.Vtx();
        foreach (int group in new[] { 101, 195 })
        {
            vtx[group + 26] = 1;
            vtx[group + 27] = 2;
            vtx[group + 28] = 3;
            vtx[group + 32] = 1;
            vtx[group + 33] = 2;
            Shorts(vtx, group + 74, 3);
        }
        var files = new ModelSet(ModelSet.Mug, mdl, ModelSet.SourceContext);
        files.Add(ModelSet.Vvd, vvd);
        files.Add(ModelSet.Vtx, vtx);
        return files;
    }

    [Fact]
    public void ArmChannelsAndEventArePresentInTheParsedDocument()
    {
        using var files = Arm();
        var doc = new global::Pwmv.Core.Models.ModelReader().Read(files.Root, files, default);
        var mdl = Assert.IsType<SourceMdlFileData49>(doc.Mdl);
        Assert.Equal(new[] { "base", "hinge", "slide" }, mdl.theBones.Select(b => b.theName));
        var channels = Assert.Single(Assert.Single(mdl.theAnimationDescs).theSectionsOfAnimations);
        Assert.Equal(2, channels[1].theRotV.theAnimZValues[2].value);
        Assert.Equal(8, channels[2].thePosV.theAnimZValues[2].value);
        Assert.Equal(101, Assert.Single(Assert.Single(mdl.theSequenceDescs).theEvents).eventIndex);
        Assert.Equal(3, Assert.IsType<SourceVvdFileData04>(doc.Vvd).theVertexes[0].boneWeight.boneCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(.5)]
    [InlineData(1)]
    public void ThreeBoneSkinningAndAttachmentUseTheSameAnimatedHierarchy(float t)
    {
        using var scene = SourceEntry.Load(Arm());
        var frame = scene.Evaluate(scene.Initial with { Frame = t }, default);
        var pose = frame.Pose;
        var (s, c) = MathF.SinCos(t * MathF.PI / 2);
        var hinge = new Vector3(1.5f + t, 1, 0);
        var slide = hinge + new Vector3(-2 * s, 2 * c, 2 * t);
        Assert.Equal(1, pose.Bones[2].Parent);
        Near(hinge, pose.Bones[1].ToModel.Translation);
        Near(slide, pose.Bones[2].ToModel.Translation);
        var tip = Assert.Single(pose.Attachments);
        Assert.Equal(2, tip.Bone);
        Near(slide + 6.5f * new Vector3(c, s, 0), tip.ToModel.Translation);
        var box = Assert.Single(pose.Hitboxes);
        Assert.Equal((0, 1, 7f), (box.Set, box.Bone, box.Max.Z));

        var vertex = Assert.Single(SourceEntry.Corners(frame), v => v.Uv == new Vector2(.75f, .25f));
        // 1/4 root + 1/4 hinge + 1/2 slide. Only the slide contributes Z.
        var normal = new Vector3(.25f + .75f * c, .75f * s, 0);
        Near(hinge + normal + t * Vector3.UnitZ, vertex.Position);
        Near(Vector3.Normalize(normal), Vector3.Normalize(vertex.Normal));
        Near(Vector3.Normalize(new(-normal.Y, normal.X, 0)),
            Vector3.Normalize(new(vertex.Tangent.X, vertex.Tangent.Y, vertex.Tangent.Z)));
        Assert.Equal(-1, vertex.Tangent.W);
    }

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < .0001f, $"Expected {expected}, got {actual}");
}
