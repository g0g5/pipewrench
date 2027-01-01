namespace Pipewrench.Assets;

internal static class OutputPaths
{
    // Resolve the deepest link, even when it is above the supplied root.
    // On Windows the final target is the resolved path of the opened handle.
    public static string ResolveDirectory(string directory)
    {
        for (var dir = new DirectoryInfo(directory); dir != null; dir = dir.Parent)
        {
            if (!dir.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            if (dir.ResolveLinkTarget(returnFinalTarget: true) is { } target)
            {
                string suffix = Path.GetRelativePath(dir.FullName, directory);
                return Path.TrimEndingDirectorySeparator(Path.GetFullPath(suffix, target.FullName));
            }
        }
        return directory;
    }

    // Reject redirects even when they lie above a not-yet-created output directory.
    public static void CheckDirectory(string directory, HashSet<string>? inputs = null)
    {
        for (var dir = new DirectoryInfo(directory); dir != null; dir = dir.Parent)
        {
            if (inputs?.Contains(dir.FullName) == true)
                throw new IOException($"Cannot use an input file as a directory: {dir.FullName}");
            var attributes = Attributes(dir.FullName);
            if (attributes != null && (!attributes.Value.HasFlag(FileAttributes.Directory) ||
                                        attributes.Value.HasFlag(FileAttributes.ReparsePoint)))
                throw new IOException($"Expected a regular directory: {dir.FullName}");
        }
    }

    private static FileAttributes? Attributes(string path)
    {
        try { return File.GetAttributes(path); }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }

    public static void ValidateRelative(string relative)
    {
        if (Path.IsPathRooted(relative)) throw new InvalidDataException("Absolute output path.");
        foreach (var part in relative.Split(['/', '\\']))
        {
            if (part.Length == 0 || part[^1] is '.' or ' ' || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                throw new InvalidDataException($"Invalid output path component: {part}");
            var stem = part.Split('.')[0].TrimEnd().ToUpperInvariant();
            if (stem is "NUL" or "CON" or "AUX" or "PRN" or "CONIN$" or "CONOUT$" ||
                (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) &&
                 "0123456789¹²³".Contains(stem[3])))
                throw new InvalidDataException($"Reserved device name: {part}");
        }
    }

    public static string Target(string root, string relative, HashSet<string> inputs)
    {
        ValidateRelative(relative);
        string target = Path.GetFullPath(relative, root);
        if (inputs.Contains(target)) throw new IOException("Cannot overwrite an input file.");
        CheckDirectory(Path.GetDirectoryName(target)!, inputs);
        if ((Attributes(target) & (FileAttributes.Directory | FileAttributes.ReparsePoint)) is > 0)
            throw new IOException("Target is a directory or link.");
        return target;
    }
}
