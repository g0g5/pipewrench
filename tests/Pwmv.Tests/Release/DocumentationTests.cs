using System.Text.RegularExpressions;

namespace Pwmv.Tests.Release;

public sealed class DocumentationTests
{
    [Theory]
    [InlineData("README.md")]
    [InlineData("README_zhcn.md")]
    public void ReadmeIntroducesTheViewerAndDirectsReadersToItsDocumentation(string file)
    {
        string text = File.ReadAllText(Path.Combine(Repository.Root, file));
        Assert.Contains("pwmv", text, StringComparison.OrdinalIgnoreCase);
        Assert.Matches(@"(?i)\]\([^)]*pwmv[^)]*\.md", text);
        Assert.Contains("pipewrench", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("PublishAot", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("docs/design/pwmv-cli-design.md")]
    [InlineData("docs/design/pwmv-implementation-design.md")]
    public void ViewerScopeDistinguishesPreviewFromDecompilation(string file)
    {
        string text = File.ReadAllText(Path.Combine(Repository.Root, file));
        Assert.DoesNotContain("模型版本与 `decompile` 一致", text);
        Assert.Contains("unverified_format", text);
        Assert.Contains("49", text);
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("README_zhcn.md")]
    [InlineData("docs/design/pwmv-cli-design.md")]
    [InlineData("docs/design/pwmv-implementation-design.md")]
    [InlineData("src/Pipewrench.Cli/Models/README.md")]
    [InlineData("src/Pipewrench.Core/Models/README.md")]
    [InlineData("src/Pipewrench.Core/Models/Decompilation/README.md")]
    [InlineData("src/Pwmv.Cli/README.md")]
    public void LocalLinksResolveAfterSharedCodeMoves(string file)
    {
        string path = Path.Combine(Repository.Root, file);
        foreach (Match link in Regex.Matches(File.ReadAllText(path), @"\]\(([^)\s]+)\)"))
        {
            string target = link.Groups[1].Value.Split('#')[0];
            if (target.Length == 0 || Uri.TryCreate(target, UriKind.Absolute, out _)) continue;
            string resolved = Path.GetFullPath(Uri.UnescapeDataString(target), Path.GetDirectoryName(path)!);
            Assert.True(Path.Exists(resolved), $"{file} links to missing {target}");
        }
    }
}
