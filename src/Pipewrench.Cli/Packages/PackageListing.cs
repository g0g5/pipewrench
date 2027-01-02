using System.Text;
using System.Text.Json;

namespace Pipewrench.Assets;

internal readonly record struct ListedEntry(string Path, string Kind);
internal sealed record ListedPackage(string Input, string Format, string Status, ListedEntry[] Entries,
    List<Diagnostic> Diagnostics);
internal sealed record ListingSummary(int Total, int Succeeded, int Failed, long Entries);

internal sealed record PackageListing(string Command, bool List, string Input, ListingSummary Summary,
    ListedPackage[] Items, List<Diagnostic> Diagnostics)
{
    public static void Print(string input, List<AssetItem> items, List<Diagnostic> diagnostics, bool json)
    {
        foreach (var issue in diagnostics.Concat(items.SelectMany(i => i.Diagnostics)))
            Console.Error.WriteLine($"{issue.Code}: {Display(issue.Path)}: {Display(issue.Message)}");

        int failed = items.Count(i => i.Status == "failed");
        var summary = new ListingSummary(items.Count, items.Count - failed, failed, items.Sum(i => i.Entries.LongLength));
        var packages = items.Select(i => new ListedPackage(i.Input.Replace('\\', '/'), i.Format ?? "unknown",
            i.Status, i.Entries, i.Diagnostics)).ToArray();
        if (json)
        {
            var report = new PackageListing("upack", true, input, summary, packages, diagnostics);
            JsonSerializer.Serialize(Console.OpenStandardOutput(), report, AssetJson.Default.PackageListing);
            Console.WriteLine();
            return;
        }

        foreach (var package in packages)
        {
            Console.WriteLine($"{Display(package.Input)}  {package.Format}  {package.Status}");
            PrintTree(package.Entries);
        }
        Console.WriteLine($"{summary.Succeeded} succeeded · {failed} failed · {summary.Entries} entries");
    }

    // Sorting by component keeps each subtree contiguous. Emit only new prefixes,
    // without building a recursive tree or retaining every directory path.
    private static void PrintTree(ListedEntry[] entries)
    {
        string previous = "";
        foreach (var entry in entries.OrderBy(e => e.Path, Comparer<string>.Create(ComparePaths)))
        {
            string path = Display(entry.Path);
            int common = previous.AsSpan().CommonPrefixLength(path);
            int indent = 2;
            for (int i = 0; i < path.Length; i++)
            {
                if (path[i] != '/') continue;
                if (i >= common) Console.WriteLine($"{new string(' ', indent)}{path.AsSpan(0, i + 1)}");
                indent += 2;
            }
            string label = entry.Kind == "generated" ? " [generated]" : "";
            Console.WriteLine($"{new string(' ', indent)}{path}{label}");
            previous = path;
        }
    }

    private static int ComparePaths(string left, string right)
    {
        ReadOnlySpan<char> a = left, b = right;
        while (true)
        {
            int x = a.IndexOf('/'), y = b.IndexOf('/');
            if (x < 0 && y >= 0) return 1;
            if (y < 0 && x >= 0) return -1;
            var first = x < 0 ? a : a[..x];
            var second = y < 0 ? b : b[..y];
            int order = first.CompareTo(second, StringComparison.OrdinalIgnoreCase);
            if (order == 0) order = first.SequenceCompareTo(second);
            if (order != 0 || x < 0) return order;
            a = a[(x + 1)..];
            b = b[(y + 1)..];
        }
    }

    private static string Display(string value)
    {
        if (!value.Any(char.IsControl)) return value;
        var text = new StringBuilder();
        foreach (char c in value)
        {
            if (char.IsControl(c)) text.Append($"\\u{(int)c:X4}");
            else text.Append(c);
        }
        return text.ToString();
    }
}
