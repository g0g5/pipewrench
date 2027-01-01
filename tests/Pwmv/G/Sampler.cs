using System.Reflection;
using Pipewrench.Tests.Pwmv.D;
using Pwmv.Core.Contracts;
using Pwmv.Core.Models;
using Pwmv.Core.Source;

namespace Pipewrench.Tests.Pwmv.G;

// Keep the test assembly runnable before the internal controlled-input
// overload exists. Both paths use the production sampler factory.
internal static class Sampler
{
    internal static readonly ModelState State = new(0, .5, 0, 0,
        new Dictionary<int, int> { [0] = 0 }, "untextured", []);

    internal static ISourcePoseSampler Create(ModelSet files)
    {
        var reader = new ModelReader();
        var library = SourceLibrary.Load(reader.Read(files.Root, files, default), files, reader, default);
        var factory = typeof(SourceAdapter).GetMethod("CreatePoseSampler", BindingFlags.NonPublic | BindingFlags.Static,
            [typeof(SourceLibrary)]);
        Assert.NotNull(factory);
        return Assert.IsAssignableFrom<ISourcePoseSampler>(factory.Invoke(null, [library]));
    }

    internal static ISourcePoseSampler WithInputs(ISourcePoseSampler sampler,
        IReadOnlyDictionary<string, float> values, float groundOffsetZ)
    {
        var method = typeof(ISourcePoseSampler).GetMethod("WithInputs",
            [typeof(IReadOnlyDictionary<string, float>), typeof(float)]);
        Assert.True(method != null, "Expected ISourcePoseSampler.WithInputs(poseValues, groundOffsetZ).");
        return Assert.IsAssignableFrom<ISourcePoseSampler>(method.Invoke(sampler, [values, groundOffsetZ]));
    }
}
