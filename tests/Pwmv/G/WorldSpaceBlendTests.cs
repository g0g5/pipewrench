using System.Numerics;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;
using static Pipewrench.Tests.Pwmv.D.Models;
using static Pipewrench.Tests.Pwmv.F.Panels;
using static Pipewrench.Tests.Pwmv.G.Rig;

namespace Pipewrench.Tests.Pwmv.G;

public sealed class WorldSpaceBlendTests
{
    // Same track and bone weights for both sequences. Only the first
    // uses STUDIO_WORLD. Root turns 0..90 degrees around Z, the child
    // extends 2..4 along local X without changing its local rotation.
    private static ModelSet Arm(float childWeight)
    {
        const int bones = 2560, name = bones + 432, track = name + 8;
        var file = Pair();
        Array.Resize(ref file, track + 32);
        Ints(file, 76, file.Length);
        Ints(file, 156, 2, bones);
        Text(file, name, "arm");
        for (int i = 0; i < 2; i++)
        {
            int b = bones + i * 216;
            file.AsSpan(408, 216).CopyTo(file.AsSpan(b));
            Ints(file, b, (i == 0 ? 1324 : name) - b, i - 1);
        }
        Float(file, bones + 92, MathF.PI / 4);
        Float(file, bones + 216 + 32, 2);
        Float(file, bones + 216 + 108, -3.5f);
        Ints(file, 1552 + 8, 1);
        Ints(file, Seq + 12, STUDIO_WORLD);
        Shorts(file, Keys, 0, 0);
        Float(file, Keys + 4, .5f, childWeight);
        Ints(file, Anim + 56, track - Anim);
        file[track + 1] = 8; // ANIMROT, Z channel
        Shorts(file, track + 2, 16, 0, 0, 6, 0x0202, 0, 2);
        file[track + 16] = 1;
        file[track + 17] = 4; // ANIMPOS, X channel
        Shorts(file, track + 18, 0, 6, 0, 0, 0x0202, 0, 8);
        return ModelSet.Source(file);
    }

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < .0001f, $"Expected {expected}, got {actual}");

    [Theory]
    [InlineData(0, 1.5f, 0, true)]
    [InlineData(1, 1.5f, 0, true)]
    [InlineData(0, 1, -.5f, false)]
    [InlineData(1, 3, 1.5f, false)]
    public void RootTranslationAndSkinUseTheSameDestination(double frame, float rootX, float vertexX, bool world)
    {
        var file = Source();
        if (world) Ints(file, 752 + 12, STUDIO_WORLD);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var sample = scene.Evaluate(scene.Initial with { Frame = frame }, default);
        Assert.Equal(rootX, sample.Pose.Bones[0].ToModel.M41, 5);
        Assert.Equal(rootX + 6.5f, sample.Pose.Attachments[0].ToModel.M41, 5);
        Assert.Contains(SourceEntry.Corners(sample), v => v.Position == new Vector3(vertexX, 2, 0));
    }

    [Theory]
    [InlineData(1, 1, 45, 90, 4)]
    [InlineData(1, .25, 45, 22.5, 2.5)]
    [InlineData(.5, 1, 22.5, 45, 3)]
    public void ChildBlendsAbsoluteOrientationButExtendsAlongTheBlendedParent(
        double frame, float weight, float parentDegrees, float childDegrees, float length)
    {
        using var scene = SourceEntry.Load(Arm(weight));
        static Vector3 Direction(float degrees)
        {
            var (sin, cos) = MathF.SinCos(degrees * MathF.PI / 180);
            return new(cos, sin, 0);
        }
        var parent = Direction(parentDegrees);
        var child = Direction(childDegrees);
        var joint = new Vector3(1.5f, 0, 0) + length * parent;

        // Local-space control inherits the parent's rotation unchanged.
        var state = scene.Initial with { Frame = frame };
        var local = scene.Evaluate(state with { Sequence = 1 }, default).Pose;
        Near(joint, local.Bones[1].ToModel.Translation);
        Near(parent, Vector3.TransformNormal(Vector3.UnitX, local.Bones[1].ToModel));

        // SDK WorldSpaceSlerp blends the two absolute orientations with
        // this bone's own weight before converting back to parent space.
        var world = scene.Evaluate(state, default).Pose;
        Near(parent, Vector3.TransformNormal(Vector3.UnitX, world.Bones[0].ToModel));
        Near(joint, world.Bones[1].ToModel.Translation);
        Near(child, Vector3.TransformNormal(Vector3.UnitX, world.Bones[1].ToModel));
        Near(joint + 6.5f * child, Assert.Single(world.Attachments).ToModel.Translation);
    }

    [Fact]
    public void MissingLayerDataOnlyMarksFramesWhereItContributes()
    {
        // Base animation stays in the MDL. Only its optional layer
        // needs the absent ANI, with influence on (.25, .75).
        var file = Layered();
        Ints(file, 348, 1400, 2, 1440);
        Text(file, 1400, ModelSet.Ani);
        Ints(file, 1448, 408, 428);
        Ints(file, Anim + 100 + 52, 1, 0);
        using var scene = SourceEntry.Load(ModelSet.Source(file));
        var clips = scene.Describe(scene.Initial).Sequences;
        Assert.True(clips[0].Item.Status.Available);
        Assert.Equal(new Availability(false, "missing_dependency", ModelSet.Ani), clips[1].Item.Status);
        Assert.DoesNotContain(scene.Info.Warnings, w => w.Code == "pose_incomplete");

        Pose At(double frame) => scene.Evaluate(scene.Initial with { Frame = frame }, default).Pose;
        var affected = At(.5);
        Assert.Contains(affected.Warnings, w => w.Code == "pose_incomplete");
        Assert.Equal(2, affected.Bones[0].ToModel.M41);
        foreach (var t in new[] { .75, .25, 0, 1 })
        {
            var clean = At(t);
            Assert.DoesNotContain(clean.Warnings, w => w.Code == "pose_incomplete");
            Assert.Equal(1 + 2 * t, clean.Bones[0].ToModel.M41, 5);
        }
        Assert.Contains(affected.Warnings, w => w.Code == "pose_incomplete");
        Assert.DoesNotContain(scene.Info.Warnings, w => w.Code == "pose_incomplete");
    }
}
