using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;
using System.Xml.Linq;

namespace Pwmv.Tests.Release;

// Release tests consume real, isolated artifacts built by Test-Release.ps1.
internal sealed class ReleaseTheoryAttribute : TheoryAttribute
{
    public ReleaseTheoryAttribute()
    {
        if (Environment.GetEnvironmentVariable("PWMV_RELEASE_ROOT") is null)
            Skip = "Run scripts/Test-Release.ps1 to prepare and test the distributions.";
    }
}

internal static class Release
{
    internal static string Root => Environment.GetEnvironmentVariable("PWMV_RELEASE_ROOT")!;
    internal const string Tool = "本地 工具", DirectoryBuild = "独立 目录", Zip = "解包 目录", Aot = "原生 工具", Framework = "框架依赖";
    internal static string Folder(string kind) => Path.Combine(Root, kind);
    internal static string Payload(string kind, string id) => kind != Tool ? Folder(kind) :
        Path.GetDirectoryName(Assert.Single(Directory.GetFiles(Path.Combine(Folder(kind), ".store", id),
            "DotnetToolSettings.xml", SearchOption.AllDirectories)))!;

    internal static void CheckDependency(string file)
    {
        Assert.DoesNotMatch(@"(?i)^(?:steam(?:_api|client)?(?:64)?|tier[0-9]+(?:_s)?|vstdlib(?:_s)?|materialsystem|studiorender|engine|client|server|filesystem_stdio|shaderapi\w*|vphysics|hlmv|hl2|hl|hw|sw|vguimatsurface|datacache|modelviewer|pwmv-source-host)\.(?:dll|exe)$", Path.GetFileName(file));
        Assert.DoesNotMatch(@"(?i)[\\/](?:steamapps|source sdk[^\\/]*|sourcemods)[\\/]", file);
    }
}

public sealed class PackageTests
{
    // A module snapshot alone would miss delayed P/Invokes and unused assembly references.
    private static void CheckImports(string path)
    {
        using var pe = new PEReader(File.OpenRead(path));
        var metadata = pe.GetMetadataReader();
        foreach (var handle in metadata.AssemblyReferences)
            Release.CheckDependency(metadata.GetString(metadata.GetAssemblyReference(handle).Name) + ".dll");
        foreach (var handle in metadata.MethodDefinitions)
        {
            var method = metadata.GetMethodDefinition(handle);
            if (!method.Attributes.HasFlag(MethodAttributes.PinvokeImpl)) continue;
            string module = metadata.GetString(metadata.GetModuleReference(method.GetImport().Module).Name);
            Release.CheckDependency(Path.HasExtension(module) ? module : module + ".dll");
        }
    }

    [ReleaseTheory]
    [InlineData("pwmv")]
    [InlineData("pipewrench")]
    public void NugetMetadataDescribesTheInstalledTool(string id)
    {
        string file = Assert.Single(Directory.GetFiles(Release.Folder("feed"), id + ".*.nupkg"));
        using var package = ZipFile.OpenRead(file);
        string Read(string path)
        {
            var entry = package.GetEntry(path);
            Assert.True(entry != null, $"Missing {path} in {file}");
            using var reader = new StreamReader(entry.Open());
            return reader.ReadToEnd();
        }
        var spec = XDocument.Parse(Read(id + ".nuspec")).Root!;
        var ns = spec.Name.Namespace;
        var metadata = spec.Element(ns + "metadata")!;
        Assert.Equal(id, metadata.Element(ns + "id")?.Value);
        string project = id == "pwmv" ? "Pwmv.Cli" : "Pipewrench.Cli";
        string version = XDocument.Load(Path.Combine(Repository.Root, "src", project, project + ".csproj"))
            .Descendants("VersionPrefix").Single().Value;
        Assert.Equal(version, metadata.Element(ns + "version")?.Value);
        Assert.Equal("DotnetTool", metadata.Descendants(ns + "packageType").Single().Attribute("name")?.Value);
        var license = metadata.Element(ns + "license")!;
        Assert.Equal("file", license.Attribute("type")?.Value);
        Assert.Equal(File.ReadAllText(Path.Combine(Repository.Root, "LICENSE.txt")), Read(license.Value));
        var settings = XDocument.Parse(Read(package.Entries.Single(e => e.Name == "DotnetToolSettings.xml").FullName));
        var command = settings.Descendants("Command").Single();
        Assert.Equal(id, command.Attribute("Name")?.Value);
        Assert.Equal(id + ".dll", command.Attribute("EntryPoint")?.Value);
        foreach (var e in package.Entries) Release.CheckDependency(e.FullName);
        string? readme = metadata.Element(ns + "readme")?.Value;
        string? description = metadata.Element(ns + "description")?.Value;
        Assert.True(!string.IsNullOrWhiteSpace(readme) && !string.IsNullOrWhiteSpace(description) &&
            description != "Package Description", $"{id} nuspec readme='{readme}', description='{description}'");
        Assert.Contains(id, Read(readme), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(id == "pwmv" ? ViewerReadme : File.ReadAllText(Path.Combine(Repository.Root, "README.md")), Read(readme));
    }

    private static string ViewerReadme => File.ReadAllText(Path.Combine(Repository.Root, "src/Pwmv.Cli/README.md"));

    [ReleaseTheory]
    [InlineData(Release.Tool, "pipewrench")]
    [InlineData(Release.Framework, "pipewrench")]
    [InlineData(Release.Tool, "pwmv")]
    [InlineData(Release.DirectoryBuild, "pwmv")]
    [InlineData(Release.Zip, "pwmv")]
    public void PayloadIncludesLicensesNativeLibraryAndCompiledShaders(string kind, string id)
    {
        string dir = Release.Payload(kind, id);
        void Match(string source)
        {
            string target = Path.Combine(dir, Path.GetFileName(source));
            Assert.Equal(File.ReadAllBytes(Path.Combine(Repository.Root, source)), File.ReadAllBytes(target));
        }
        Match("LICENSE.txt");
        Match("Native/LZHAM-LICENSE.txt");
        Match("Native/lzham_alpha8.dll");
        var files = Directory.GetFiles(dir, "*", SearchOption.AllDirectories);
        foreach (string file in files) Release.CheckDependency(file);
        CheckImports(Path.Combine(dir, id + ".dll"));
        CheckImports(Path.Combine(dir, "Pipewrench.Core.dll"));
        if (id == "pipewrench")
        {
            foreach (string file in files)
                Assert.DoesNotMatch(@"(?i)^(pwmv|vortice|sharpgen|fxc\.|dxc\.|d3d|dxgi|coreclr\.)|\.(hlsl|hlsli|cso)$", Path.GetFileName(file));
            return;
        }
        CheckImports(Path.Combine(dir, "Pwmv.Core.dll"));
        string notices = File.ReadAllText(Path.Combine(dir, "THIRD-PARTY-NOTICES.txt"));
        Assert.Contains(File.ReadAllText(Path.Combine(Repository.Root, "src/Pwmv.Core/Rendering/THIRD-PARTY-NOTICES.txt")).Trim(), notices);
        Assert.DoesNotContain(files, f => Path.GetExtension(f).ToLowerInvariant() is ".hlsl" or ".hlsli" or ".cso" or ".mdl" or ".vpk"
            || Path.GetFileName(f).ToLowerInvariant() is "fxc.exe" or "dxc.exe" or "d3dcompiler_47.dll");
        var assembly = Assembly.Load(File.ReadAllBytes(Path.Combine(dir, "Pwmv.Core.dll")));
        foreach (string shader in new[] { "debug", "lit", "unlit", "untextured", "wireframe", "goldsrc", "source_face", "source_lit", "source_unlit" })
        foreach (string stage in new[] { "vs", "ps" })
        {
            string name = $"pwmv.{shader}.{stage}.cso";
            using var stream = assembly.GetManifestResourceStream(name);
            Assert.True(stream != null && stream.Length > 32, $"Missing compiled {name}");
            var header = new byte[4];
            stream.ReadExactly(header);
            Assert.Equal("DXBC"u8.ToArray(), header);
        }
    }

    [ReleaseTheory]
    [InlineData(Release.DirectoryBuild)]
    [InlineData(Release.Zip)]
    public void SelfContainedRuntimeShipsWithItsNotices(string kind)
    {
        string dir = Release.Folder(kind);
        Assert.Equal(ViewerReadme, File.ReadAllText(Path.Combine(dir, "README.md")));
        var config = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(Path.Combine(dir, "pwmv.runtimeconfig.json")));
        var frameworks = config.GetProperty("runtimeOptions").GetProperty("includedFrameworks");
        Assert.Contains(frameworks.EnumerateArray(), f => f.GetProperty("name").GetString() == "Microsoft.NETCore.App");
        foreach (string name in new[] { "coreclr.dll", "hostfxr.dll", "hostpolicy.dll", "pwmv.exe" })
            Assert.True(File.Exists(Path.Combine(dir, name)), name);
        string notices = string.Join('\n', Directory.GetFiles(dir, "*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f).ToLowerInvariant() is ".txt" or ".md" or "").Select(File.ReadAllText));
        Assert.True(notices.Contains("Copyright (c) .NET Foundation and Contributors") &&
            notices.Contains(".NET Runtime uses third-party libraries"), $"Missing .NET runtime license or notices in {dir}");
    }
}
