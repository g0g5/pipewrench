using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.Json;

namespace Pwmv.Tests.Architecture;

public sealed class ProjectTests(ProjectBuilds builds) : IClassFixture<ProjectBuilds>
{
    private const string Shared = "src/Pipewrench.Core/Pipewrench.Core.csproj";
    private const string Viewer = "src/Pwmv.Core/Pwmv.Core.csproj";
    private const string ViewerCli = "src/Pwmv.Cli/Pwmv.Cli.csproj";
    private const string OriginalCli = "src/Pipewrench.Cli/Pipewrench.Cli.csproj";

    [Theory]
    [InlineData(Shared, null, null)]
    [InlineData(Viewer, Shared, null)]
    [InlineData(ViewerCli, Viewer, "pwmv")]
    [InlineData(OriginalCli, Shared, "pipewrench")]
    public async Task ProjectsRespectDependencyDirectionAndToolNames(string path, string? dependency, string? command)
    {
        var project = await builds.Build(path);
        Assert.Equal(command == null ? "Library" : "Exe", project.OutputType, ignoreCase: true);
        if (command != null)
        {
            Assert.True(project.PackAsTool, $"{path} must be packable as a .NET tool.");
            Assert.Equal(command, project.AssemblyName);
            Assert.Equal(command, project.PackageId);
            Assert.Equal(command, project.ToolCommandName);
        }

        Assert.Equal(command != null, project.IsPackable);
        if (dependency == null) Assert.Empty(project.References);
        else Assert.Equal(Path.GetFullPath(dependency, Repository.Root), Assert.Single(project.References), ignoreCase: true);

        if (path is Shared or OriginalCli)
        {
            Assert.Empty(project.Shaders);
            Assert.DoesNotContain(project.Packages, name =>
                name.StartsWith("Vortice.") || name.StartsWith("Microsoft.Windows.SDK.CPP"));
        }
    }

    [Theory]
    [InlineData("Pipewrench", Shared)]
    [InlineData("Pwmv", Viewer)]
    public async Task ConsumersBuildAgainstOnlyTheirPublicCore(string product, string core)
    {
        string name = product + ".Consumer";
        var consumer = await builds.Build($"tests/Consumers/{name}/{name}.csproj");
        Assert.Equal(Path.GetFullPath(core, Repository.Root), Assert.Single(consumer.References), ignoreCase: true);
        Assert.DoesNotContain(name, (await builds.Build(core)).Friends);
    }

    [Fact]
    public async Task ViewerCliOwnsWorkerStartupAndTerminalOutput()
    {
        var core = await builds.Build(Viewer);
        var cli = await builds.Build(ViewerCli);
        foreach (string type in new[] { "Arguments", "CommandHost", "WorkerProcess" })
        {
            Assert.Contains(type, cli.Types);
            Assert.DoesNotContain(type, core.Types);
        }
        Assert.DoesNotContain("System.Console", core.AssemblyReferences);
        Assert.DoesNotContain(core.PublicTypes, name => name.StartsWith("Pwmv.Core.Rendering."));
        Assert.DoesNotContain("pwmv", (await builds.Build(Shared)).Friends);
    }

    [Fact]
    public async Task OnlySharedCoreDefinesTheProfilePackageAndModelReaders()
    {
        var shared = await builds.Build(Shared);
        // Sample the existing readers on both sides of the GoldSrc/Source split.
        foreach (string reader in new[] { "Profile", "Game", "PackageArchive", "Vpk", "SourceMdlFile10", "SourceMdlFile49" })
            Assert.Contains(reader, shared.Types);

        foreach (string path in new[] { OriginalCli, Viewer, ViewerCli })
        {
            var consumer = await builds.Build(path);
            foreach (string duplicate in shared.QualifiedTypes.Intersect(consumer.QualifiedTypes))
                Assert.Fail($"{duplicate} is compiled into both {Shared} and {path}.");
        }
    }

    [Fact]
    public async Task CoreOwnsOperationsAndOnlyTheCliOwnsTerminalReporting()
    {
        var shared = await builds.Build(Shared);
        var cli = await builds.Build(OriginalCli);
        foreach (string type in new[]
        {
            "AssetOperations", "AssetTask", "AssetBatch", "OutputPaths", "PackageExtraction", "PackageSelection",
            "BitmapFile", "SourceQcFile49", "SourceSmdFile49", "SourceVtaFile49", "SourceVrdFile49",
            "ProfileStore", "Launch", "ScanPlan"
        })
        {
            Assert.Contains(type, shared.Types);
            Assert.DoesNotContain(type, cli.Types);
        }
        Assert.Contains("SourceModel.Decompile", shared.Methods);
        Assert.Contains("PackageExtraction.Extract", shared.Methods);
        foreach (string type in new[]
        {
            "AssetCommand", "AssetReport", "AssetJson", "ToolCommand", "ToolJson", "PackageListing",
            "Terminal", "CommandHelp", "InstallSkillCommand"
        })
        {
            Assert.Contains(type, cli.Types);
            Assert.DoesNotContain(type, shared.Types);
        }
        Assert.DoesNotContain("System.Console", shared.AssemblyReferences);
        Assert.DoesNotContain(shared.PublicTypes, name => name.StartsWith("Pipewrench.Assets.Studio."));
        foreach (var project in new[] { shared, cli })
            Assert.DoesNotContain(project.AssemblyReferences, name =>
                name.StartsWith("Pwmv", StringComparison.OrdinalIgnoreCase) || name.StartsWith("Vortice."));
    }

    [Theory]
    [InlineData(Shared)]
    [InlineData(OriginalCli)]
    [InlineData(ViewerCli)]
    public async Task BuildOutputIncludesLzhamAndItsLicense(string path)
    {
        var project = await builds.Build(path);
        foreach (string file in new[] { "lzham_alpha8.dll", "LZHAM-LICENSE.txt" })
        {
            string output = Path.Combine(project.OutputDirectory, file);
            Assert.True(File.Exists(output), $"{path} did not copy {file} to {project.OutputDirectory}.");
            Assert.Equal(File.ReadAllBytes(Path.Combine(Repository.Root, "Native", file)), File.ReadAllBytes(output));
        }
    }

    [Fact]
    public void OriginalCliStillAdvertisesItsCommands()
    {
        using var cli = new PipewrenchCli();
        var result = cli.Run("--help");
        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Stderr);
        foreach (string command in new[] { "profile", "tool", "run", "upack", "decompile" })
            Assert.Contains($"pipewrench {command}", result.Stdout);
    }
}

// Build each project once in a clean tree, including projects outside the test project's reference graph.
public sealed class ProjectBuilds : IDisposable
{
    private readonly DirectoryInfo artifacts = Directory.CreateTempSubdirectory("pipewrench-build-");
    private readonly Dictionary<string, Task<Project>> projects = new();

    public void Dispose() => artifacts.Delete(recursive: true);

    internal Task<Project> Build(string path)
    {
        if (!projects.TryGetValue(path, out var build))
            projects[path] = build = BuildProject(path);
        return build;
    }

    private async Task<Project> BuildProject(string path)
    {
        string project = Path.Combine(Repository.Root, path);
        Assert.True(File.Exists(project), $"Missing required project {path}. See pwmv implementation design §2.1.");
        Assert.Single(Directory.GetFiles(Path.GetDirectoryName(project)!, "*.csproj"));

        string output = Path.Combine(artifacts.FullName, "result.json");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Repository.Root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList =
            {
                "msbuild", project, "-nologo", "-restore", "-target:Build", $"-property:ArtifactsPath={artifacts.FullName}",
                // The SDK otherwise adds transitive references to ProjectReference during Build.
                "-property:DisableTransitiveProjectReferences=true",
                "-getProperty:OutputType,PackAsTool,IsPackable,AssemblyName,PackageId,ToolCommandName,TargetPath",
                "-getItem:ProjectReference,PackageReference,PwmvShader,InternalsVisibleTo",
                $"-getResultOutputFile:{output}"
            }
        };
        using var process = Process.Start(start)!;
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try { await process.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"MSBuild timed out for {path}.");
        }
        Assert.True(process.ExitCode == 0, $"MSBuild failed for {path}.\n{await stdout}\n{await stderr}");
        using var result = JsonDocument.Parse(File.ReadAllBytes(output));
        return new Project(result.RootElement);
    }

    internal sealed class Project
    {
        public string[] References { get; }
        public string[] Packages { get; }
        public string[] Shaders { get; }
        public string[] Friends { get; }
        public bool IsPackable { get; }
        public string OutputType { get; }
        public bool PackAsTool { get; }
        public string AssemblyName { get; }
        public string PackageId { get; }
        public string ToolCommandName { get; }
        public string OutputDirectory { get; }
        public HashSet<string> Types { get; } = [];
        public HashSet<string> QualifiedTypes { get; } = [];
        public HashSet<string> Methods { get; } = [];
        public HashSet<string> AssemblyReferences { get; } = [];
        public HashSet<string> PublicTypes { get; } = [];

        public Project(JsonElement result)
        {
            string Property(string key) => result.GetProperty("Properties").GetProperty(key).GetString()!;
            OutputType = Property("OutputType");
            PackAsTool = string.Equals(Property("PackAsTool"), "true", StringComparison.OrdinalIgnoreCase);
            AssemblyName = Property("AssemblyName");
            PackageId = Property("PackageId");
            ToolCommandName = Property("ToolCommandName");
            IsPackable = bool.Parse(Property("IsPackable"));
            string[] Items(string name, string key = "Identity") => result.GetProperty("Items").GetProperty(name)
                .EnumerateArray().Select(item => item.GetProperty(key).GetString()!).ToArray();
            References = Items("ProjectReference", "FullPath");
            Packages = Items("PackageReference");
            Shaders = Items("PwmvShader");
            Friends = Items("InternalsVisibleTo");
            string assembly = Property("TargetPath");
            OutputDirectory = Path.GetDirectoryName(assembly)!;
            using var pe = new PEReader(File.OpenRead(assembly));
            var metadata = pe.GetMetadataReader();
            foreach (var reference in metadata.AssemblyReferences)
                AssemblyReferences.Add(metadata.GetString(metadata.GetAssemblyReference(reference).Name));
            foreach (var handle in metadata.TypeDefinitions)
            {
                var type = metadata.GetTypeDefinition(handle);
                if (type.IsNested) continue;
                string name = metadata.GetString(type.Name);
                Types.Add(name);
                if (name is "PackageExtraction" or "SourceModel")
                    foreach (var method in type.GetMethods())
                        Methods.Add($"{name}.{metadata.GetString(metadata.GetMethodDefinition(method).Name)}");
                string ns = metadata.GetString(type.Namespace);
                if (type.Attributes.HasFlag(System.Reflection.TypeAttributes.Public)) PublicTypes.Add($"{ns}.{name}");
                if (ns.StartsWith("Pipewrench.", StringComparison.Ordinal)) QualifiedTypes.Add($"{ns}.{name}");
            }
        }
    }
}
