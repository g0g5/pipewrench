using System.Buffers.Binary;
using System.Reflection;
using System.Text;
using Pipewrench.Tools;
using Pwmv.Core.Contracts;
using static Pipewrench.Testing.Packages;

namespace Pwmv.Tests.Resources;

internal sealed class ResourceFixture : IDisposable
{
    internal readonly PipewrenchCli Files = new();
    internal readonly Store Store = new();
    internal readonly Dictionary<int, string> Apps = [];
    internal Profile Demo => Store.Profiles["demo"];
    internal string At(string path) => Path.GetFullPath(path, Files.Root);
    public void Dispose() => Files.Dispose();

    internal ResourceFixture()
    {
        Store.Profiles["demo"] = new Profile
        {
            Id = "demo", Template = "sdk2013sp",
            Snapshot = new Settings { Name = "Test", Engine = "source", InstallDir = At("install") }
        };
    }

    internal string Put(string path, byte[] bytes)
    {
        var full = At(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllBytes(full, bytes);
        return full;
    }

    internal string Text(string path, string value) => Put(path, Encoding.UTF8.GetBytes(value));

    internal void GameInfo(string paths, string mod = "install/hl2") =>
        Text(mod + "/gameinfo.txt", "GameInfo\n{\n FileSystem\n {\n SearchPaths\n {\n" + paths + "\n }\n }\n}\n");

    internal IResourceResolver Resolver(bool addons = false, bool hd = false, bool downloads = false,
        string? language = null,
        long limit = 1024 * 1024)
    {
        Demo.Validate();
        var type = typeof(IResourceResolver).Assembly.GetType("Pwmv.Core.Resources.ResourceResolver", throwOnError: true)!;
        var ctor = type.GetConstructor(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            [typeof(Store), typeof(IReadOnlyDictionary<int, string>), typeof(bool), typeof(bool),
             typeof(bool), typeof(string), typeof(long)])
            ?? throw new MissingMethodException(type.FullName, ".ctor(Store, steamApps, addons, hd, downloads, language, limit)");
        return Assert.IsAssignableFrom<IResourceResolver>(ctor.Invoke([Store, Apps, addons, hd, downloads, language, limit]));
    }

    internal static void Verify(Resource? resource, string path, byte[] expected, string? entry = null)
    {
        Assert.NotNull(resource);
        Assert.True(Path.IsPathFullyQualified(resource.Origin.Path));
        Assert.Equal(path, resource.Origin.Path, ignoreCase: true);
        Assert.Equal(entry, resource.Origin.Entry?.Replace('\\', '/'), ignoreCase: true);
        using var first = resource.Open(default);
        using var second = resource.Open(default);
        Assert.NotSame(first, second);
        Assert.True(first.CanRead && first.CanSeek && !first.CanWrite);
        Assert.Equal(0, first.Position);
        Assert.Equal(expected.Length, first.Length);
        Assert.Equal(expected[0], first.ReadByte());
        Assert.Equal(0, second.Position);
        first.Seek(0, SeekOrigin.Begin);
        using var copy = new MemoryStream();
        first.CopyTo(copy);
        Assert.Equal(expected, copy.ToArray());
        first.Dispose();
        Assert.Equal(expected[0], second.ReadByte());
    }

    internal void Expect(IResourceSet set, string name, string location, string expected, string? entry = null) =>
        Verify(set.Find(name, default), At(location), Encoding.UTF8.GetBytes(expected), entry);

    internal const string MaterialText = "UnlitGeneric { \"$basetexture\" \"props/glaze\" }";

    // VTF 7.2, 1x1 RGBA8888, one frame and one mip, no thumbnail.
    internal static byte[] Glaze()
    {
        byte[] bytes = new byte[84];
        "VTF\0"u8.CopyTo(bytes);
        bytes[4] = 7;
        bytes[8] = 2;
        bytes[12] = 80;
        bytes[16] = bytes[18] = bytes[24] = bytes[56] = bytes[63] = 1;
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(48), 1f);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(57), -1);
        bytes[81] = 180;
        bytes[82] = bytes[83] = 255;
        return bytes;
    }

    // One split archive used both as a real CLI input and as a viewer mount.
    internal string MakeSplitModel(byte[] mdl, byte[] vvd, byte[] vtx)
    {
        var dir = At("install/hl2/pak01_dir.vpk");
        var texture = Glaze();
        Put("install/hl2/pak01_003.vpk", [.. mdl[4..], .. vvd, .. vtx, .. texture]);
        Vpk(dir, 2, MaterialText,
            new Entry("models/cup.mdl", mdl.Length - 4, 0, 3, "IDST"),
            new Entry("models/cup.vvd", vvd.Length, mdl.Length - 4, 3),
            new Entry("models/cup.dx90.vtx", vtx.Length, mdl.Length - 4 + vvd.Length, 3),
            new Entry("materials/props/ceramic.vmt", MaterialText.Length),
            new Entry("materials/props/glaze.vtf", texture.Length, mdl.Length - 4 + vvd.Length + vtx.Length, 3));
        return dir;
    }
}
