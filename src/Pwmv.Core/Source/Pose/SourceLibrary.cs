using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using static Pipewrench.Assets.Studio.SourceMdlAnimationDesc49;

namespace Pwmv.Core.Source;

// Inclusion gives a sequence its own animation table and local bone numbering.
// Skinning always uses the root skeleton. A -1 mapping means the included bone
// has no counterpart in this model.
internal sealed record SourceGroup(string Path, ModelDocument Document, int[] Bones)
{
    internal int[] Sequences { get; } = new int[((SourceMdlFileData49)Document.Mdl).localSequenceCount];
    internal int[] Poses { get; } = new int[((SourceMdlFileData49)Document.Mdl).localPoseParamaterCount];
    internal int PoseIndex(int local) => (uint)local < Poses.Length ? Poses[local] : -1;
    internal SourceMdlFileData49 Mdl => (SourceMdlFileData49)Document.Mdl;
}

internal sealed record SourceClip(SourceGroup Group, int LocalIndex, SourceMdlSequenceDesc Sequence);

internal sealed class SourceLibrary
{
    internal SourceMdlFileData49 Root => Groups[0].Mdl;
    internal List<SourceGroup> Groups { get; } = [];
    internal List<SourceClip> Clips { get; } = [];
    internal List<SourceMdlPoseParamDesc> Parameters { get; } = [];
    internal List<(SourceMdlAttachment Data, int Bone)> Attachments { get; } = [];
    internal List<SourceMdlIkLock> AutoplayLocks { get; } = [];
    internal Vector3[] Bends { get; private init; } = [];
    internal List<Dependency> Dependencies { get; } = [];
    internal List<Warning> Warnings { get; } = [];
    internal string? MissingInclude { get; private set; }

    internal static SourceLibrary Load(ModelDocument document, IResourceSet resources, IModelReader reader,
        CancellationToken token)
    {
        var root = (SourceMdlFileData49)document.Mdl;
        SourceLibrary result = new() { Bends = new Vector3[root.ikChainCount] };
        var boneNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < root.boneCount; i++) boneNames.TryAdd(root.theBones[i].theName, i);
        Dictionary<string, int> parameters = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> attachments = new(StringComparer.OrdinalIgnoreCase);
        HashSet<int> locks = [];
        bool multiplayer = document.Info.Baseline == "sdk2013mp";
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
            foreach (var a in mdl.theAttachments ?? [])
            {
                int bone = map[a.localBoneIndex];
                if (bone < 0 || (!attachments.Add(a.theName) && !main)) continue;
                result.Attachments.Add((a, bone));
            }
            // Animation includes can supply a preferred bend omitted by
            // the root skeleton. Chain indices are shared for matching tables.
            if (mdl.ikChainCount == result.Bends.Length)
                for (int i = 0; i < mdl.ikChainCount; i++)
                    if (result.Bends[i] == Vector3.Zero && mdl.theIkChains[i].theLinks is { Count: > 0 } links)
                        result.Bends[i] = LocalTransform.Vector(links[0].idealBendingDirection);
            foreach (var item in mdl.theIkLocks ?? [])
                if (locks.Add(item.chainIndex)) result.AutoplayLocks.Add(item);

            // The master range can grow as includes load. Never change a
            // descriptor owned by the model reader or an earlier sampler.
            for (int i = 0; i < group.Poses.Length; i++)
            {
                var p = mdl.thePoseParamDescs[i];
                if (parameters.TryGetValue(p.theName, out int master))
                {
                    var existing = result.Parameters[master];
                    float lo = Math.Min(existing.startingValue, existing.endingValue);
                    float hi = Math.Max(existing.startingValue, existing.endingValue);
                    existing.startingValue = Math.Min(lo, Math.Min(p.startingValue, p.endingValue));
                    existing.endingValue = Math.Max(hi, Math.Max(p.startingValue, p.endingValue));
                }
                // MP 93cc9fd limits virtualmodel pose slots to MAXSTUDIOPOSEPARAM.
                else if (multiplayer && result.Parameters.Count >= 24)
                    master = -1;
                else
                {
                    master = result.Parameters.Count;
                    parameters.Add(p.theName, master);
                    result.Parameters.Add(new()
                    {
                        theName = p.theName, flags = p.flags, loopingRange = p.loopingRange,
                        startingValue = p.startingValue, endingValue = p.endingValue
                    });
                }
                group.Poses[i] = master;
            }

            for (int i = 0; i < mdl.localSequenceCount; i++)
            {
                var desc = mdl.theSequenceDescs[i];
                SourceClip clip = new(group, i, desc);
                // Keep all original root indices, including duplicate labels. An
                // imported implementation can fill a declared override in place.
                if (!main && labels.TryGetValue(desc.theName, out int slot))
                {
                    group.Sequences[i] = slot;
                    if ((result.Clips[slot].Sequence.flags & STUDIO_OVERRIDE) != 0 && (desc.flags & STUDIO_OVERRIDE) == 0)
                        result.Clips[slot] = clip;
                    continue;
                }
                group.Sequences[i] = result.Clips.Count;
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
