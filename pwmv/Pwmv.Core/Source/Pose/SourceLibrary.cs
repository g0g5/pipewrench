using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;

namespace Pwmv.Core.Source;

// Inclusion gives a sequence its own animation table and local bone numbering.
// Skinning always uses the root skeleton. A -1 mapping means the included bone
// has no counterpart in this model.
internal sealed record SourceGroup(string Path, ModelDocument Document, int[] Bones)
{
    internal SourceMdlFileData49 Mdl => (SourceMdlFileData49)Document.Mdl;
}

internal sealed record SourceClip(SourceGroup Group, int LocalIndex, SourceMdlSequenceDesc Sequence);

internal sealed class SourceLibrary
{
    internal SourceMdlFileData49 Root => Groups[0].Mdl;
    internal List<SourceGroup> Groups { get; } = [];
    internal List<SourceClip> Clips { get; } = [];
    internal List<SourceMdlPoseParamDesc> Parameters { get; } = [];
    internal List<Dependency> Dependencies { get; } = [];
    internal List<Warning> Warnings { get; } = [];
    internal string? MissingInclude { get; private set; }

    internal static SourceLibrary Load(ModelDocument document, IResourceSet resources, IModelReader reader,
        CancellationToken token)
    {
        SourceLibrary result = new();
        var root = (SourceMdlFileData49)document.Mdl;
        var boneNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < root.boneCount; i++) boneNames.TryAdd(root.theBones[i].theName, i);
        HashSet<string> parameters = new(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> labels = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> visited = new(StringComparer.OrdinalIgnoreCase);
        Stack<string> pending = new();
        pending.Push(resources.Root.VirtualPath.Replace('\\', '/'));
        while (pending.TryPop(out var path))
        {
            token.ThrowIfCancellationRequested();
            if (!visited.Add(path)) continue;
            bool main = result.Groups.Count == 0;
            ModelDocument current = document;
            if (!main)
            {
                Resource? resource = null;
                try
                {
                    resource = resources.Find(path, token);
                    if (resource == null) throw new InvalidDataException("Included model not found.");
                    current = reader.Read(resource, resources, token);
                    if (current.Mdl is not SourceMdlFileData49)
                        throw new InvalidDataException("Expected a Source animation model.");
                }
                catch (Exception ex) when (ex is ViewerException or IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    result.MissingInclude ??= path;
                    result.Dependencies.Add(new(path, resource?.Origin, ex.Message));
                    result.Warnings.Add(new("missing_dependency", $"Cannot load included model: {ex.Message}", Path: path));
                    continue;
                }
            }

            var mdl = (SourceMdlFileData49)current.Mdl;
            int[] map = new int[mdl.boneCount];
            for (int i = 0; i < map.Length; i++)
                map[i] = main ? i : boneNames.GetValueOrDefault(mdl.theBones[i].theName, -1);
            SourceGroup group = new(path, current, map);
            result.Groups.Add(group);
            if (!main) result.Dependencies.Add(new(path, current.Info.Origin));
            result.Dependencies.AddRange(current.Info.Dependencies);
            result.Warnings.AddRange(current.Info.Warnings.Where(w => main || w.Code != "unverified_format"));
            foreach (var parameter in mdl.thePoseParamDescs ?? [])
                if (main || !parameters.Contains(parameter.theName))
                {
                    parameters.Add(parameter.theName);
                    result.Parameters.Add(parameter);
                }

            for (int i = 0; i < mdl.localSequenceCount; i++)
            {
                var desc = mdl.theSequenceDescs[i];
                SourceClip clip = new(group, i, desc);
                // Keep all original root indices, including duplicate labels. An
                // imported implementation can fill a declared override in place.
                if (!main && labels.TryGetValue(desc.theName, out int slot))
                {
                    if ((result.Clips[slot].Sequence.flags & STUDIO_OVERRIDE) != 0 && (desc.flags & STUDIO_OVERRIDE) == 0)
                        result.Clips[slot] = clip;
                    continue;
                }
                labels.TryAdd(desc.theName, result.Clips.Count);
                result.Clips.Add(clip);
            }
            for (int i = (mdl.theModelGroups?.Count ?? 0) - 1; i >= 0; i--)
            {
                string include = mdl.theModelGroups![i].theFileName.Replace('\\', '/');
                pending.Push(include);
            }
        }
        return result;
    }
}
