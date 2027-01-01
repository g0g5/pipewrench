using System.Reflection;
using System.Text;
using Pipewrench.Tests.Pwmv.D;
using Pwmv.Core.Contracts;

namespace Pipewrench.Tests.Pwmv.FM;

internal sealed class MaterialFixture(string baseline = "sdk2013mp") : IDisposable
{
    internal readonly ModelSet Files = new(ModelSet.Mug, [], ModelSet.SourceContext with { Template = baseline });
    private delegate Material ResolveMaterial(int index, string name, IReadOnlyList<string> directories,
        CancellationToken token);
    private ResolveMaterial? resolve;

    // Bind only the agreed entry point. Production exceptions (including cancellation)
    // from Resolve must reach the tests without TargetInvocationException wrapping.
    private ResolveMaterial Bind()
    {
        const string name = "Pwmv.Core.Source.Materials.SourceMaterials";
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var type = typeof(Material).Assembly.GetType(name);
        Assert.True(type != null, $"Missing {name} in Pwmv.Core.");
        var ctor = type.GetConstructor(flags, null, [typeof(IResourceSet), typeof(string)], null);
        Assert.NotNull(ctor);
        var method = type.GetMethod("Resolve", flags, null,
            [typeof(int), typeof(string), typeof(IReadOnlyList<string>), typeof(CancellationToken)], null);
        Assert.NotNull(method);
        return method.CreateDelegate<ResolveMaterial>(ctor.Invoke([Files, baseline]));
    }

    internal Material Resolve(string name, int index = 0, string[]? directories = null,
        CancellationToken token = default) =>
        (resolve ??= Bind())(index, name, directories ?? ["models/cards/"], token);

    internal void Vmt(string name, string text) =>
        Files.Add($"materials/models/cards/{name}.vmt", Encoding.UTF8.GetBytes(text));

    internal void Texture(string name, byte[] bytes) => Files.Add($"materials/ink/{name}.vtf", bytes);

    internal void Card(string name, byte[] bytes, string options = "", string shader = "UnlitGeneric")
    {
        Texture(name, bytes);
        Vmt(name, $$"""{{shader}} { "$basetexture" "ink/{{name}}" {{options}} }""");
    }

    internal static Texture Albedo(Material material)
    {
        Assert.Empty(material.Warnings);
        Assert.Empty(material.Missing);
        Assert.Empty(material.Unsupported);
        Assert.NotEmpty(material.Textures);
        Assert.True(material.Textures[0].Srgb);
        return material.Textures[0];
    }

    public void Dispose() => Files.Dispose();
}
