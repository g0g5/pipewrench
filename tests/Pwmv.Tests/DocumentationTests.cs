using System.Text.RegularExpressions;

namespace Pwmv.Tests;

public sealed class DocumentationTests
{
    private const string GitHub = "https://github.com/g0g5/pipewrench/blob/main/";
    private const string ViewerReadme = "src/Pwmv.Cli/README.md";

    [Theory]
    [InlineData("en", "README.md", "zh-CN", "README_zhcn.md")]
    [InlineData("zh-CN", "README_zhcn.md", "en", "README.md")]
    public void GuidesLinkToTheirHomeAndTranslation(string language, string home, string other, string translation)
    {
        var links = CheckLinks(home);
        Assert.Contains(translation, links);
        var guides = Directory.GetFiles(Path.Combine(Repository.Root, "docs", language), "*.md");
        Assert.NotEmpty(guides);
        foreach (string guide in guides)
        {
            string name = Path.GetFileName(guide);
            string path = $"docs/{language}/{name}";
            Assert.Contains(path, links);
            var targets = CheckLinks(path);
            Assert.Contains(home, targets);
            Assert.Contains($"docs/{other}/{name}", targets);
        }
    }

    [Theory]
    [InlineData(ViewerReadme)]
    [InlineData("docs/design/pwmv-cli-design.md")]
    [InlineData("docs/design/pwmv-implementation-design.md")]
    [InlineData("src/Pipewrench.Cli/Models/README.md")]
    [InlineData("src/Pipewrench.Core/Models/README.md")]
    [InlineData("src/Pipewrench.Core/Models/Decompilation/README.md")]
    public void RepositoryLinksResolve(string file) => CheckLinks(file);

    private static HashSet<string> CheckLinks(string file)
    {
        string path = Path.Combine(Repository.Root, file);
        HashSet<string> links = [];
        foreach (Match link in Regex.Matches(File.ReadAllText(path), @"\]\(([^)\s]+)\)"))
        {
            string target = link.Groups[1].Value.Split('#')[0];
            if (target.Length == 0) continue;
            string folder = Path.GetDirectoryName(path)!;
            if (target.StartsWith(GitHub, StringComparison.Ordinal))
            {
                target = target[GitHub.Length..];
                folder = Repository.Root;
            }
            else if (Uri.TryCreate(target, UriKind.Absolute, out _)) continue;
            else Assert.False(file is "README.md" or ViewerReadme, $"Package README {file} uses relative link {target}");

            string resolved = Path.GetFullPath(Uri.UnescapeDataString(target), folder);
            Assert.True(Path.Exists(resolved), $"{file} links to missing {target}");
            links.Add(Path.GetRelativePath(Repository.Root, resolved).Replace('\\', '/'));
        }
        return links;
    }
}
