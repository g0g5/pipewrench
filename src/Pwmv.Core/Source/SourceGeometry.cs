using System.Numerics;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source;

// VTX references the post-fixup, mesh-local vertex array. Cache just the topology
// and raw VVD indices so normals, UVs and tangents always use the same mapping.
internal sealed class SourceGeometry
{
    internal sealed record Mesh(int Part, int Model, int MeshIndex, int SkinRef, int[] RawVertices, int[] Indices);
    internal sealed record Level(float SwitchPoint, IReadOnlyList<Mesh> Meshes);

    private readonly SourceVvdFileData04 vertices;
    private readonly Matrix4x4[] inverseBind;
    internal Level[] Levels { get; }

    internal SourceGeometry(SourceMdlFileData49 mdl, SourceVtxFileData07 vtx, SourceVvdFileData04 vvd,
        CancellationToken token)
    {
        vertices = vvd;
        inverseBind = mdl.theBones.Select(InverseBind).ToArray();
        Levels = new Level[vtx.lodCount];
        for (int lod = 0; lod < Levels.Length; lod++)
        {
            token.ThrowIfCancellationRequested();
            var map = VertexMap(vvd, lod);
            int start = 0;
            float? switchPoint = null;
            List<Mesh> meshes = [];
            for (int part = 0; part < mdl.bodyPartCount; part++)
            for (int model = 0; model < mdl.theBodyParts[part].modelCount; model++)
            {
                var body = mdl.theBodyParts[part].theModels[model];
                if (body.meshCount == 0) continue;
                var level = vtx.theVtxBodyParts[part].theVtxModels[model].theVtxModelLods[lod];
                switchPoint ??= level.switchPoint;
                for (int index = 0; index < body.meshCount; index++)
                {
                    token.ThrowIfCancellationRequested();
                    var mesh = body.theMeshes[index];
                    int count = mesh.vertexData.lodVertexCount[lod];
                    var topology = Triangles(level.theVtxMeshes[index], token);
                    if (topology.Length > 0)
                        meshes.Add(new(part, model, index, mesh.materialIndex, map[start..(start + count)], topology));
                    // Even unselected models and meshes omitted at this LOD occupy their share of VVD.
                    start += count;
                }
            }
            if (start != map.Length || !float.IsFinite(switchPoint ?? 0))
                throw SourceAdapter.Invalid("Invalid Source LOD layout.");
            Levels[lod] = new(switchPoint ?? 0, meshes);
        }
        if (Levels[0].Meshes.Count == 0) throw SourceAdapter.Invalid("No Source triangles.");
    }

    private static int[] VertexMap(SourceVvdFileData04 data, int lod)
    {
        int[] map = new int[data.lodVertexCount[lod]];
        if (data.fixupCount == 0)
        {
            for (int i = 0; i < map.Length; i++) map[i] = i;
            return map;
        }
        int next = 0;
        foreach (var range in data.theFixups)
        {
            if (range.lodIndex < lod) continue;
            if (range.vertexCount < 0 || range.vertexCount > map.Length - next || range.vertexIndex < 0 ||
                range.vertexIndex > data.theVertexes.Count - range.vertexCount)
                throw SourceAdapter.Invalid("VVD fixup outside the vertex array.");
            for (int i = 0; i < range.vertexCount; i++) map[next++] = range.vertexIndex + i;
        }
        if (next != map.Length) throw SourceAdapter.Invalid("Incomplete VVD fixups.");
        return map;
    }

    private static int[] Triangles(SourceVtxMesh07 mesh, CancellationToken token)
    {
        List<int> indices = [];
        foreach (var group in mesh.theVtxStripGroups ?? [])
        {
            int VertexAt(int i) => group.theVtxVertexes[group.theVtxIndexes[i]].originalMeshVertexIndex;
            foreach (var strip in group.theVtxStrips)
            {
                token.ThrowIfCancellationRequested();
                bool band = (strip.flags & SourceVtxStrip07.SourceStripTriStrip) != 0;
                for (int i = 0; i + 2 < strip.indexCount; i += band ? 1 : 3)
                {
                    if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
                    int first = strip.indexMeshIndex + i;
                    int a = VertexAt(first), b = VertexAt(first + 1), c = VertexAt(first + 2);
                    if (a == b || b == c || c == a) continue;
                    // Convert Source clockwise faces to the renderer's counter-clockwise front face.
                    // Degenerate connectors still advance strip parity. Zero flags denote a list.
                    if (band && (i & 1) != 0) (a, b) = (b, a);
                    indices.Add(a);
                    indices.Add(c);
                    indices.Add(b);
                }
            }
        }
        return indices.ToArray();
    }

    internal IEnumerable<Mesh> Visible(ModelState state) =>
        Levels[state.Lod!.Value].Meshes.Where(mesh => state.Bodygroups[mesh.Part] == mesh.Model);

    internal IReadOnlyList<DrawMesh> Draw(ModelState state, Pose pose, ISourceMaterials materials, CancellationToken token)
    {
        Matrix4x4[] transforms = new Matrix4x4[inverseBind.Length];
        for (int i = 0; i < transforms.Length; i++)
            transforms[i] = inverseBind[i] * pose.Bones[i].ToModel;
        List<DrawMesh> result = [];
        foreach (var mesh in Visible(state))
        {
            token.ThrowIfCancellationRequested();
            var material = materials.Bind(mesh, state, pose, token);
            bool packed = state.Mode == "textured" && material.Program == "source_lit";
            Vertex[] output = new Vertex[mesh.RawVertices.Length];
            for (int i = 0; i < output.Length; i++)
            {
                if ((i & 2047) == 0) token.ThrowIfCancellationRequested();
                int raw = mesh.RawVertices[i];
                output[i] = Skin(vertices.theVertexes[raw], vertices.theTangents[raw], transforms, packed);
            }
            result.Add(new(output, mesh.Indices, material));
        }
        return result;
    }

    private static Vertex Skin(SourceVertex vertex, SourceVector4D tangent, Matrix4x4[] transforms, bool packed)
    {
        var weights = vertex.boneWeight;
        var skin = transforms[weights.bone[0]] * weights.weight[0];
        for (int i = 1; i < weights.boneCount; i++)
            skin += transforms[weights.bone[i]] * weights.weight[i];
        Vector3 p = new((float)vertex.positionX, (float)vertex.positionY, (float)vertex.positionZ);
        Vector3 n = new((float)vertex.normalX, (float)vertex.normalY, (float)vertex.normalZ);
        Vector3 t = new((float)tangent.x, (float)tangent.y, (float)tangent.z);
        if (packed)
        {
            n = Materials.SourceVertexEncoding.Direction(n);
            t = Materials.SourceVertexEncoding.Direction(t, (float)tangent.w);
        }
        p = Vector3.Transform(p, skin);
        n = Direction(n, skin);
        t = Direction(t, skin);
        if (!float.IsFinite(p.LengthSquared()) || !float.IsFinite((float)tangent.w))
            throw SourceAdapter.Invalid("Non-finite skinned vertex.");
        return new(p, n, new(t, (float)tangent.w), new((float)vertex.texCoordX, (float)vertex.texCoordY), Vector4.One);
    }

    private static Vector3 Direction(Vector3 value, Matrix4x4 matrix)
    {
        var vector = Vector3.TransformNormal(value, matrix);
        float length = vector.Length();
        if (!float.IsFinite(length)) throw SourceAdapter.Invalid("Non-finite skinned direction.");
        return length > 0 ? vector / length : Vector3.Zero;
    }

    private static Matrix4x4 InverseBind(SourceMdlBone bone)
    {
        var x = bone.poseToBoneColumn0;
        var y = bone.poseToBoneColumn1;
        var z = bone.poseToBoneColumn2;
        var p = bone.poseToBoneColumn3;
        return new((float)x.x, (float)x.y, (float)x.z, 0,
            (float)y.x, (float)y.y, (float)y.z, 0,
            (float)z.x, (float)z.y, (float)z.z, 0,
            (float)p.x, (float)p.y, (float)p.z, 1);
    }
}
