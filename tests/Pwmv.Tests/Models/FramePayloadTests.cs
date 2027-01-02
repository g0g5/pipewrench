using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using static Pwmv.Tests.Models.ModelSet;

namespace Pwmv.Tests.Models;

public sealed class FramePayloadTests
{
    [Theory]
    [InlineData(16, false)]
    [InlineData(18, true)]
    [InlineData(20, true)]
    public void StrideIncludesAllBonesAndAllowsConstantsAfterFrames(int stride, bool valid)
    {
        // Two bones share each row. Position needs 12 bytes and rotation needs 6.
        const int start = 408;
        var bytes = new byte[start + 80];
        ModelFixtures.Ints(bytes, start, 68, 28, stride);
        bytes[start + 24] = SourceAniFrameAnim49.STUDIO_FRAME_FULLANIMPOS;
        bytes[start + 25] = SourceAniFrameAnim49.STUDIO_FRAME_ANIMROT | SourceAniFrameAnim49.STUDIO_FRAME_CONST_POS2;
        ModelFixtures.Ints(bytes, start + 28 + stride, BitConverter.SingleToInt32Bits(7));
        ModelFixtures.Ints(bytes, start + 68, BitConverter.SingleToInt32Bits(3));
        var section = new SourceAniFrameAnim49();
        using var reader = new BinaryReader(new MemoryStream(bytes, writable: false));
        void Read() => SourceFrameAnimation49.Read(reader, section, 2, 2, start, bytes.Length);
        if (!valid)
        {
            Assert.Throws<InvalidDataException>(Read);
            return;
        }
        Read();
        Assert.Equal(7, section.theBoneFrameDataInfos[1][0].theFullAnimPosition.x);
        Assert.NotNull(section.theBoneFrameDataInfos[1][1].theAnimRotation);
        Assert.Equal(3, section.theBoneConstantInfos[1].theConstantPosition2.x);
    }

    [Theory]
    [InlineData(0x7e00)]
    [InlineData(0xfc00)]
    public void NonFinitePackedPositionsCannotBeSilentlyConverted(int bits)
    {
        var mdl = ModelFixtures.Source();
        ModelFixtures.Ints(mdl, 640 + 12, 0x40);
        Array.Clear(mdl, 1696, 80);
        ModelFixtures.Ints(mdl, 1696, 0, 28, 6);
        mdl[1720] = SourceAniFrameAnim49.STUDIO_FRAME_ANIMPOS;
        ModelFixtures.Ints(mdl, 1724, bits);
        using var set = ModelSet.Source(mdl);
        var error = Assert.Throws<ViewerException>(() => new ModelReader().Read(set.Root, set, default));
        Assert.Equal("invalid_model", error.Error.Code);
        set.AssertClosed();
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void DecompileHonorsPaddingAndKeepsGeometryIfExternalSamplesAreInvalid(bool invalid, bool dryRun)
    {
        var mdl = ModelFixtures.Source(external: true);
        ModelFixtures.Ints(mdl, 640 + 12, 0x40);
        var ani = ModelFixtures.Ani();
        Array.Resize(ref ani, 468);
        Array.Clear(ani, 408, 60);
        ModelFixtures.Ints(ani, 76, ani.Length);
        ModelFixtures.Ints(mdl, 1448, 408, ani.Length);
        ModelFixtures.Ints(ani, 408, 0, invalid ? 4 : 28, 16);
        ani[432] = SourceAniFrameAnim49.STUDIO_FRAME_FULLANIMPOS;
        ModelFixtures.Ints(ani, 436, BitConverter.SingleToInt32Bits(1));
        ModelFixtures.Ints(ani, 448, 0x7fc00000, BitConverter.SingleToInt32Bits(7)); // padding then X1

        using var cli = new PipewrenchCli();
        void Put(string name, byte[] bytes) => File.WriteAllBytes(Path.Combine(cli.Root, name), bytes);
        Put("mug.mdl", mdl);
        Put("mug.ani", ani);
        Put("mug.dx90.vtx", StudioFile.Vtx());
        Put("mug.vvd", StudioFile.Vvd());
        string[] args = ["decompile", "-i", "mug.mdl", "-o", "out", "--json"];
        var result = cli.Run(dryRun ? [.. args, "--dry-run"] : args);
        var item = Assert.Single(result.Json.GetProperty("items").EnumerateArray());
        Assert.Equal(invalid ? 1 : 0, result.ExitCode);
        Assert.Equal(invalid ? "partial" : dryRun ? "planned" : "succeeded", item.GetProperty("status").GetString());
        if (invalid)
        {
            var problem = Assert.Single(item.GetProperty("diagnostics").EnumerateArray());
            Assert.Equal("invalid_mdl_dependency", problem.GetProperty("code").GetString());
            Assert.Equal("mug.ani", problem.GetProperty("path").GetString());
        }
        if (dryRun)
        {
            var plans = item.GetProperty("plannedOutputs").EnumerateArray().Select(p => p.GetString()).ToArray();
            Assert.Contains("cup.smd", plans);
            Assert.Equal(!invalid, plans.Contains(@"mug_anims\idle.smd"));
            return;
        }
        Assert.Contains("triangles", File.ReadAllText(Path.Combine(cli.Root, "out", "cup.smd")));
        var path = Path.Combine(cli.Root, "out", "mug_anims", "idle.smd");
        if (invalid) Assert.False(File.Exists(path));
        else Assert.Contains("-7.000000", File.ReadAllText(path));
    }
}
