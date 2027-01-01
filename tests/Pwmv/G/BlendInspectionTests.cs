using System.Text.Json;
using Pipewrench.Tests.Pwmv.A;
using Pipewrench.Tests.Pwmv.D;
using Pipewrench.Tests.Pwmv.F;
using static Pipewrench.Tests.Pwmv.D.Models;
using static Pipewrench.Tests.Pwmv.F.Panels;
using static Pipewrench.Tests.Pwmv.G.Rig;

namespace Pipewrench.Tests.Pwmv.G;

public sealed class BlendInspectionTests
{
    private static ModelSet Grid()
    {
        var set = ModelSet.Source(Source(include: true));
        var file = Pair();
        Ints(file, 232, 0, 0);
        Array.Resize(ref file, 2656);
        Ints(file, 76, file.Length);
        // Local order lift, aim. Root already defines aim, so master
        // indices must be 1, 0. Both rows use travel then raise.
        Ints(file, 300, 2, 2560);
        Ints(file, 2560, 40);
        Float(file, 2568, 2, 6);
        Ints(file, 2580, 28);
        Float(file, 2588, -15, 30);
        Text(file, 2600, "lift");
        Text(file, 2608, "aim");
        Ints(file, Seq + 56, 4, 2616 - Seq, 0, 2, 2, 0, 1);
        Float(file, Seq + 84, 2, -3, 6, 9);
        Shorts(file, 2616, 0, 1, 0, 1);
        Ints(file, Seq + 160, 2624 - Seq);
        Float(file, 2624, 2, 6, -3, 9);
        set.Add("models/demo/actions.mdl", file);
        return set;
    }

    private static void CheckAxes(JsonElement row)
    {
        Assert.Equal(4, row.GetProperty("blends").GetInt32());
        Assert.True(row.TryGetProperty("blendAxes", out var axes),
            $"inspect sequences reports a blend count without the two axes: {row}");
        Assert.Equal(2, axes.GetArrayLength());
        Check(axes[0], 0, 1, 2, 6);
        Check(axes[1], 1, 0, -3, 9);

        static void Check(JsonElement axis, int index, int master, int start, int end)
        {
            Assert.Equal(index, axis.GetProperty("index").GetInt32());
            Assert.Equal(master, axis.GetProperty("pose").GetInt32());
            Assert.Equal(start, axis.GetProperty("start").GetDouble());
            Assert.Equal(end, axis.GetProperty("end").GetDouble());
            Assert.Equal(new double[] { start, end }, axis.GetProperty("keys").EnumerateArray().Select(k => k.GetDouble()));
        }
    }

    [Fact]
    public void ImportedGridUsesMasterPoseIdsAndSequenceLocalRanges()
    {
        using var scene = SourceEntry.Load(Grid());
        var frame = scene.Evaluate(scene.Initial with { Sequence = 1, Frame = 0 }, default);
        var poses = scene.Inspect("poses", frame, default).Rows;
        Assert.Equal(new[] { "aim", "lift" }, poses.Select(p => p.Name));
        Assert.Equal(4, poses[1].Fields.GetProperty("default").GetDouble());
        // Lift defaults to 4, midway between 2 and 6. Either row then
        // contributes the midpoint of X=1 and X=5. Aim has a narrower
        // sequence range (-3..9) than its global pose range (-15..30).
        Assert.Equal(3, frame.Pose.Bones[0].ToModel.M41, 5);
        var row = scene.Inspect("sequences", frame, default).Rows[1];
        Assert.Equal("travel", row.Name);
        CheckAxes(row.Fields);
    }

    [Fact]
    public async Task CliIncludesBothAxesWhenInspectingANonSelectedSequence()
    {
        using var files = Grid();
        await using var cli = new SourceCli();
        (await cli.Open(files)).Json();
        var rows = (await cli.Ok("inspect", "sequences", "--filter", "travel")).GetProperty("items");
        var row = Assert.Single(rows.EnumerateArray());
        Assert.Equal(1, row.GetProperty("index").GetInt32());
        Assert.Equal(0, row.GetProperty("localIndex").GetInt32());
        CheckAxes(row);
    }
}
