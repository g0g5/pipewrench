using System.Numerics;
using System.Runtime.InteropServices;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.GoldSrc;

internal sealed partial class GoldScene
{
    private const int FlatShade = 1, Chrome = 2, FullBright = 4, Additive = 0x20, Masked = 0x40;

    private static Material Decode(SourceMdlTexture10 texture, int index, CancellationToken token)
    {
        if (texture.width > 16384 || texture.height > 16384)
            throw Invalid($"Texture {texture.theFileName} exceeds the renderer size limit.");
        int w = (int)texture.width, h = (int)texture.height;
        var source = CollectionsMarshal.AsSpan(texture.theData);
        var palette = source[(w * h)..];
        var rgba = new byte[4 * w * h];
        bool masked = (texture.flags & Masked) != 0;
        for (int i = 0; i < w * h; i++)
        {
            if ((i & 65535) == 0) token.ThrowIfCancellationRequested();
            int entry = source[i];
            if (masked && entry == 255) continue;
            palette.Slice(3 * entry, 3).CopyTo(rgba.AsSpan(4 * i));
            rgba[4 * i + 3] = 255;
        }

        // Keep palette colors encoded through mip generation, lighting and blending.
        Texture image = new(w, h, rgba, Srgb: false)
        {
            GenerateMips = true,
            Filter = TextureFilter.Anisotropic
        };
        var blend = (texture.flags & Additive) != 0 ? BlendMode.Additive :
            masked ? BlendMode.Masked : BlendMode.Opaque;
        int[] constants = [texture.flags, w, h, 0];
        return new(index, texture.theFileName, "studio", "goldsrc", blend, false, .5f, Vector4.One, [image],
            MemoryMarshal.AsBytes(constants.AsSpan()).ToArray(), [], [], []);
    }

    private List<DrawMesh> Draw(ModelState state, Pose pose, CancellationToken token)
    {
        List<DrawMesh> output = [];
        var skin = textures?.theSkinFamilies[state.Skin ?? 0];
        for (int i = 0; i < main.bodyPartCount; i++)
        {
            var part = main.theBodyParts[i];
            var model = part.theModels[state.Bodygroups.GetValueOrDefault(i)];
            foreach (var mesh in model.theMeshes ?? [])
            {
                token.ThrowIfCancellationRequested();
                var material = skin == null ? White(mesh.skinref) : materials[skin[mesh.skinref]];
                var image = material.Textures.FirstOrDefault();
                var size = new Vector2(image?.Width ?? 1, image?.Height ?? 1);
                var vertices = new Vertex[mesh.theStripsAndFans.Sum(strip => strip.theVertexInfos.Count)];
                var indices = new int[mesh.faceCount * 3];
                int vertex = 0, index = 0;
                foreach (var primitive in mesh.theStripsAndFans)
                {
                    int start = vertex;
                    foreach (var corner in primitive.theVertexInfos)
                    {
                        if ((vertex & 4095) == 0) token.ThrowIfCancellationRequested();
                        int v = corner.vertexIndex, n = corner.normalIndex;
                        var pointBone = pose.Bones[model.theVertexBoneInfos[v]].ToModel;
                        var normalBone = pose.Bones[model.theNormalBoneInfos[n]].ToModel;
                        var position = Vector3.Transform(Vector(model.theVertexes[v]), pointBone);
                        var normal = Vector3.TransformNormal(Vector(model.theNormals[n]), normalBone);
                        var uv = new Vector2(corner.s, corner.t) / size;
                        // Studio has no mesh tangents. Carry the normal bone's origin
                        // in this stream so a single chrome mesh can use many bones.
                        vertices[vertex] = new(position, normal, new(normalBone.Translation, 1), uv, Vector4.One);
                        int k = vertex - start;
                        if (k >= 2)
                        {
                            // v10 winds clockwise. Reverse each face, alternating
                            // the shared edge of a strip but keeping a fan's center.
                            bool strip = primitive.theFacesAreStoredAsTriangleStrips;
                            int a = strip ? vertex - 2 : start, b = vertex - 1;
                            if (strip && (k & 1) != 0) (a, b) = (b, a);
                            indices[index++] = a;
                            indices[index++] = vertex;
                            indices[index++] = b;
                        }
                        vertex++;
                    }
                }
                output.Add(new(vertices, indices, material));
            }
        }
        return output;
    }

    private Material White(int slot) => new(slot, $"skinref {slot}", "studio", "untextured", BlendMode.Opaque,
        false, 0, Vector4.One, [], default, [], [textureStatus.Path!], []);
}
