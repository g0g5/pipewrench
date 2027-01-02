using System.Runtime.CompilerServices;

namespace Pipewrench.Testing;

internal static class Repository
{
    internal static readonly string Root = FindRoot();

    private static string FindRoot([CallerFilePath] string file = "") =>
        Path.GetFullPath("../..", Path.GetDirectoryName(file)!);
}
