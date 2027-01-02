using Pipewrench.Assets.Studio;

namespace Pipewrench.Assets;

// MDL describes the meshes; VTX indexes their vertices. Check their correspondence
// before attaching a VTX to the model, including during preview.
internal static class VtxIntegrity
{
    internal static void Validate(SourceVtxFileData07 data, List<SourceMdlBodyPart> parts, SourceMdlFileData49? header = null)
    {
        if (header != null)
        {
            foreach (var list in data.theVtxMaterialReplacementLists ?? [])
            {
                if (list.replacementCount != (list.theVtxMaterialReplacements?.Count ?? 0))
                    throw new InvalidDataException("Incomplete VTX material replacement list.");
                foreach (var replacement in list.theVtxMaterialReplacements ?? [])
                    if ((uint)replacement.materialIndex >= header.textureCount)
                        throw new InvalidDataException("Invalid VTX material replacement index.");
            }
        }
        foreach (var (part, source) in Pair(data.theVtxBodyParts, parts, "body parts"))
        foreach (var (model, mdl) in Pair(part.theVtxModels, source.theModels, "models"))
        {
            var levels = Levels(model.theVtxModelLods, mdl.meshCount,
                lod => lod.theVtxMeshes?.Any(mesh => mesh.theVtxStripGroups is { Count: > 0 }) == true);
            if (header != null && mdl.meshCount > 0 && levels.Count != data.lodCount)
                throw new InvalidDataException("Inconsistent VTX LOD count.");
            for (int i = 0; i < levels.Count; i++)
            foreach (var (mesh, reference) in Pair(levels[i].theVtxMeshes, mdl.theMeshes, "meshes"))
            {
                if (mesh.stripGroupCount != (mesh.theVtxStripGroups?.Count ?? 0))
                    throw new InvalidDataException("Incomplete VTX strip group table.");
                foreach (var group in mesh.theVtxStripGroups ?? [])
                {
                    int count = header == null ? reference.vertexCount : reference.vertexData.lodVertexCount[i];
                    ValidateGroup(group.theVtxIndexes, group.theVtxVertexes, group.theVtxStrips,
                        count, vertex => vertex.originalMeshVertexIndex);
                    if (header == null) continue;
                    foreach (var vertex in group.theVtxVertexes)
                        if (vertex.boneCount > SourceConstants.MAX_NUM_BONES_PER_VERT)
                            throw new InvalidDataException("Invalid VTX bone count.");
                    foreach (var strip in group.theVtxStrips)
                    foreach (var change in strip.theVtxBoneStateChanges ?? [])
                        if ((uint)change.newBoneId >= header.boneCount || (uint)change.hardwareId >= data.maxBonesPerStrip)
                            throw new InvalidDataException("Invalid VTX bone state.");
                }
            }
        }
    }

    internal static void Validate(SourceVtxFileData06 data, List<SourceMdlBodyPart37> parts)
    {
        foreach (var (part, source) in Pair(data.theVtxBodyParts, parts, "body parts"))
        foreach (var (model, mdl) in Pair(part.theVtxModels, source.theModels, "models"))
        foreach (var level in Levels(model.theVtxModelLods, mdl.meshCount,
                     lod => lod.theVtxMeshes?.Any(mesh => mesh.theVtxStripGroups is { Count: > 0 }) == true))
        foreach (var (mesh, reference) in Pair(level.theVtxMeshes, mdl.theMeshes, "meshes"))
            ValidateMesh06(mesh, reference.vertexCount);
    }

    internal static void Validate(SourceVtxFileData06 data, List<SourceMdlBodyPart31> parts)
    {
        foreach (var (part, source) in Pair(data.theVtxBodyParts, parts, "body parts"))
        foreach (var (model, mdl) in Pair(part.theVtxModels, source.theModels, "models"))
        foreach (var level in Levels(model.theVtxModelLods, mdl.meshCount,
                     lod => lod.theVtxMeshes?.Any(mesh => mesh.theVtxStripGroups is { Count: > 0 }) == true))
        foreach (var (mesh, reference) in Pair(level.theVtxMeshes, mdl.theMeshes, "meshes"))
            ValidateMesh06(mesh, reference.vertexCount);
    }

    private static void ValidateMesh06(SourceVtxMesh06 mesh, int vertexCount)
    {
        foreach (var group in mesh.theVtxStripGroups ?? [])
            ValidateGroup(group.theVtxIndexes, group.theVtxVertexes, group.theVtxStrips,
                vertexCount, vertex => vertex.originalMeshVertexIndex);
    }

    internal static void Validate(SourceVtxFileData107 data, List<SourceMdlBodyPart2531> parts)
    {
        foreach (var (part, source) in Pair(data.theVtxBodyParts, parts, "body parts"))
        foreach (var (model, mdl) in Pair(part.theVtxModels, source.theModels, "models"))
        foreach (var level in Levels(model.theVtxModelLods, mdl.meshCount,
                     lod => lod.theVtxMeshes?.Any(mesh => mesh.theVtxStripGroups is { Count: > 0 }) == true))
        foreach (var (mesh, reference) in Pair(level.theVtxMeshes, mdl.theMeshes, "meshes"))
        foreach (var group in mesh.theVtxStripGroups ?? [])
        {
            if ((group.flags & SourceVtxStripGroup107.STRIPGROUP_USES_STATIC_PROP_VERTEXES) != 0)
                ValidateGroup(group.theVtxIndexes, group.theVtxVertexesForStaticProp, group.theVtxStrips,
                    reference.vertexCount, index => index);
            else
                ValidateGroup(group.theVtxIndexes, group.theVtxVertexes, group.theVtxStrips,
                    reference.vertexCount, vertex => vertex.originalMeshVertexIndex);
        }
    }

    private static List<T> Levels<T>(List<T>? levels, int meshCount, Func<T, bool> hasGeometry)
    {
        if (meshCount == 0) return []; // blank bodygroup option
        if (levels is not { Count: > 0 } || !hasGeometry(levels[0]))
            throw new InvalidDataException("Missing VTX reference mesh.");
        return levels;
    }

    private static IEnumerable<(T, U)> Pair<T, U>(List<T>? actual, List<U>? expected, string table)
    {
        if ((actual?.Count ?? 0) != (expected?.Count ?? 0))
            throw new InvalidDataException($"VTX and MDL have different numbers of {table}.");
        if (actual is null) yield break;
        for (int i = 0; i < actual.Count; i++) yield return (actual[i], expected![i]);
    }

    private static void ValidateGroup<T, U>(List<ushort>? indices, List<T>? vertices, List<U>? strips,
        int meshVertices, Func<T, int> originalIndex)
    {
        if (indices is not { Count: >= 3 } || vertices is null || strips is not { Count: > 0 })
            throw new InvalidDataException("Incomplete VTX strip group.");
        foreach (T vertex in vertices)
            if ((uint)originalIndex(vertex) >= meshVertices)
                throw new InvalidDataException("VTX vertex index outside its mesh.");
        foreach (int index in indices)
            if (index >= vertices.Count)
                throw new InvalidDataException("VTX index outside its strip group.");
        foreach (var strip in strips)
        {
            var (start, count, first, length, flags) = strip switch
            {
                SourceVtxStrip07 s => (s.indexMeshIndex, s.indexCount, s.vertexMeshIndex, s.vertexCount, s.flags),
                SourceVtxStrip06 s => (s.indexMeshIndex, s.indexCount, s.vertexMeshIndex, s.vertexCount, s.flags),
                SourceVtxStrip107 s => ((int)s.indexMeshIndex, (int)s.indexCount, (int)s.vertexMeshIndex, (int)s.vertexCount, s.flags),
                _ => throw new InvalidDataException("Unknown VTX strip format.")
            };
            if (!ValidStripRange(start, count, first, length, flags, indices.Count, vertices.Count))
                throw new InvalidDataException("Invalid VTX strip range or primitive type.");
        }
    }

    // Some v49 compilers leave the primitive bits at zero for triangle lists.
    internal static bool ValidStripRange(int start, int count, int first, int length, byte flags, int indices, int vertices) =>
        start >= 0 && count >= 3 && start <= indices - count &&
        first >= 0 && length >= 3 && first <= vertices - length &&
        (flags & 3) != 3 && ((flags & 2) != 0 || count % 3 == 0);
}
