using System.Diagnostics;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace Pipewrench.Tests.Pwmv.Architecture;

public sealed class ProjectTests(ProjectBuilds builds) : IClassFixture<ProjectBuilds>
{
    private const string Shared = "Shared/Pipewrench.Core.csproj";
    private const string Viewer = "pwmv/Pwmv.Core";
    private const string ViewerCli = "pwmv/Pwmv.Cli";
    private const string OriginalCli = "pipewrench.csproj";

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
            Assert.Equal(command, project.ToolCommandName);
        }

        if (dependency != null)
            Assert.True(project.References(dependency), $"{path} must reference {dependency}.");
        foreach (string forbidden in new[] { OriginalCli, ViewerCli, Viewer })
        {
            if (forbidden != dependency)
                Assert.False(project.References(forbidden), $"{path} must not reference {forbidden}.");
        }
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
    public async Task CommandReportsAndFileWritersStayOutOfSharedCore()
    {
        var shared = await builds.Build(Shared);
        foreach (string type in new[]
        {
            "AssetTask", "AssetCommand", "AssetReport", "AssetJson", "ToolJson", "PackageListing", "OutputPaths", "BitmapFile"
        })
            Assert.DoesNotContain(type, shared.Types);
        Assert.DoesNotContain("SourceModel.Decompile", shared.Methods);
        Assert.DoesNotContain("PackageArchive.Extract", shared.Methods);
        foreach (string type in shared.Types)
            Assert.DoesNotMatch(@"^Source(Qc|Smd|Vta|Vrd)File\d*$", type);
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
            Assert.Equal(File.ReadAllBytes(Path.Combine(ProjectBuilds.Root, "Native", file)), File.ReadAllBytes(output));
        }
    }

    [Fact]
    public void OriginalCliStillAdvertisesItsCommands()
    {
        using var cli = new Cli();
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
    internal static readonly string Root = RepositoryRoot();
    private readonly DirectoryInfo artifacts = Directory.CreateTempSubdirectory("pipewrench-build-");
    private readonly Dictionary<string, Task<Project>> projects = new();

    private static string RepositoryRoot([CallerFilePath] string file = "") =>
        Path.GetFullPath("../../..", Path.GetDirectoryName(file)!);

    public void Dispose() => artifacts.Delete(recursive: true);

    internal Task<Project> Build(string path)
    {
        if (!projects.TryGetValue(path, out var build))
            projects[path] = build = BuildProject(path);
        return build;
    }

    private async Task<Project> BuildProject(string path)
    {
        string project = Path.Combine(Root, path);
        if (!path.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
        {
            Assert.True(Directory.Exists(project), $"Missing viewer project directory {path}. See pwmv implementation design §2.1.");
            var files = Directory.GetFiles(project, "*.csproj");
            Assert.True(files.Length == 1, $"Expected one viewer project in {path}, found {files.Length}.");
            project = files[0];
        }
        Assert.True(File.Exists(project), $"Missing required project {path}. See pwmv implementation design §2.1.");

        string output = Path.Combine(artifacts.FullName, "result.json");
        var start = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = Root,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            ArgumentList =
            {
                "msbuild", project, "-nologo", "-restore", "-target:Build", $"-property:ArtifactsPath={artifacts.FullName}",
                "-getProperty:OutputType,PackAsTool,ToolCommandName,TargetPath", "-getItem:ProjectReference",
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
        private readonly string[] references;
        public string OutputType { get; }
        public bool PackAsTool { get; }
        public string ToolCommandName { get; }
        public string OutputDirectory { get; }
        public HashSet<string> Types { get; } = [];
        public HashSet<string> QualifiedTypes { get; } = [];
        public HashSet<string> Methods { get; } = [];

        public Project(JsonElement result)
        {
            string Property(string key) => result.GetProperty("Properties").GetProperty(key).GetString()!;
            OutputType = Property("OutputType");
            PackAsTool = string.Equals(Property("PackAsTool"), "true", StringComparison.OrdinalIgnoreCase);
            ToolCommandName = Property("ToolCommandName");
            references = result.GetProperty("Items").GetProperty("ProjectReference").EnumerateArray()
                .Select(item => item.GetProperty("FullPath").GetString()!).ToArray();
            string assembly = Property("TargetPath");
            OutputDirectory = Path.GetDirectoryName(assembly)!;
            using var pe = new PEReader(File.OpenRead(assembly));
            var metadata = pe.GetMetadataReader();
            foreach (var handle in metadata.TypeDefinitions)
            {
                var type = metadata.GetTypeDefinition(handle);
                if (type.IsNested) continue;
                string name = metadata.GetString(type.Name);
                Types.Add(name);
                if (name is "PackageArchive" or "SourceModel")
                    foreach (var method in type.GetMethods())
                        Methods.Add($"{name}.{metadata.GetString(metadata.GetMethodDefinition(method).Name)}");
                string ns = metadata.GetString(type.Namespace);
                if (ns.StartsWith("Pipewrench.", StringComparison.Ordinal)) QualifiedTypes.Add($"{ns}.{name}");
            }
        }

        public bool References(string path)
        {
            string full = Path.GetFullPath(path, Root);
            return references.Any(file => string.Equals(file, full, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(Path.GetDirectoryName(file), full, StringComparison.OrdinalIgnoreCase));
        }
    }
}
