using System.Numerics;
using System.Runtime.InteropServices;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using static Pwmv.Core.Source.Materials.MaterialParameters;

namespace Pwmv.Core.Source.Materials;

internal sealed class FaceSurface
{
    internal VtfTexture? Iris, Glint, Bump, Occlusion, Warp, Cube;
    internal bool UsePreview;

    // Vector offsets in the source_face.hlsl constant block.
    private const int Origin = 2, Up = 3, IrisU = 4, IrisV = 5, GlintU = 6, GlintV = 7, Mouth = 11;

    internal Material Build(int index, string name, string shader, MaterialParameters p,
        VtfTexture? primary, bool refract, bool teeth)
    {
        var slots = new TextureSlots();
        slots.Set(0, primary);
        slots.Set(1, Iris);
        slots.Set(2, Glint);
        slots.Set(3, Bump);
        slots.Set(4, Occlusion);
        slots.Set(5, Warp);
        slots.Set(9, Cube);
        var data = new Vector4[13];
        data[0] = slots.Sampling;
        data[1] = new(teeth ? 2 : refract ? 1 : 0, Bit(p.Flag("$halflambert")),
            Bump == null ? 0 : Bump.NormalXY ? 2 : 1, TextureSlots.Environment(UsePreview, Cube));
        if (teeth)
        {
            string? client = p.Get("$clientshader");
            bool driven = string.Equals(client, "MouthShader", StringComparison.OrdinalIgnoreCase);
            if (client != null && !driven) p.Unsupported.Add("$clientshader");
            bool closed = driven && p.Get("$illumfactor") == null;
            if (closed) p.Unsupported.Add("$clientshader/MouthShader (mouth flex)");
            data[Mouth] = new(p.Vector("$forward", Vector3.UnitX), p.Number("$illumfactor", closed ? 0 : 1));
            data[12] = new(p.Number("$phongexponent", 100), Bit(driven && p.Get("$forward") == null), 0, 0);
        }
        else
        {
            data[Origin] = new(p.Vector("$eyeorigin", default), refract ? p.Number("$eyeballradius", .5f) : .5f);
            data[Up] = new(p.Vector("$eyeup", Vector3.UnitZ), Bit(Iris != null));
            data[IrisU] = p.Plane("$irisu", Vector4.UnitY);
            data[IrisV] = p.Plane("$irisv", Vector4.UnitZ);
            if (refract)
            {
                data[8] = new(p.Number("$dilation", .5f), p.Number("$glossiness", 1),
                    p.Number("$parallaxstrength", .25f), p.Number("$corneabumpstrength", 1));
                data[9] = new(p.Vector("$ambientocclcolor", new(.33f)), Bit(Occlusion != null));
                data[10] = new(Bit(p.Flag("$raytracesphere")), Bit(p.Flag("$spheretexkillcombo")), Bit(Warp != null), 0);
            }
            else
            {
                data[GlintU] = p.Plane("$glintu", Vector4.UnitY);
                data[GlintV] = p.Plane("$glintv", Vector4.UnitZ);
                data[10].W = Bit(Glint != null);
                p.Number("$dilation"); // Inactive on the DX9 Eyes path.
            }
        }
        bool noCull = p.Flag("$nocull");
        if (primary == null) return GenericSurface.Neutral(index, name, shader);
        return new(index, name, shader, "source_face", BlendMode.Opaque, noCull, 0,
            Vector4.One, slots.Images, MemoryMarshal.AsBytes(data.AsSpan()).ToArray(), [], [], []);
    }

    // Only the projection constants are per draw. Do not retain posed
    // materials in the scene cache or mutate a frame already used in a sheet.
    internal static Material Bind(Material material, SourceMdlFileData49 mdl, SourceGeometry.Mesh key, Pose pose)
    {
        var body = mdl.theBodyParts[key.Part].theModels[key.Model];
        var mesh = body.theMeshes[key.MeshIndex];
        byte[] constants = material.Constants.ToArray();
        Span<Vector4> data = MemoryMarshal.Cast<byte, Vector4>(constants);
        if (data[1].X == 2)
        {
            if (data[12].Y == 0 || mdl.theMouths is not { Count: > 0 } mouths) return material;
            var mouth = mouths[mesh.materialType == 2 && (uint)mesh.materialParam < mouths.Count ? mesh.materialParam : 0];
            if ((uint)mouth.boneIndex >= pose.Bones.Count) return material;
            var direction = Vector3.TransformNormal(Xyz(mouth.forward), pose.Bones[mouth.boneIndex].ToModel);
            data[Mouth] = new(Unit(direction, Vector3.UnitX), data[Mouth].W);
        }
        else
        {
            if (mesh.materialType != 1 || body.theEyeballs == null || (uint)mesh.materialParam >= body.theEyeballs.Count)
                return material;
            var eye = body.theEyeballs[mesh.materialParam];
            if ((uint)eye.boneIndex >= pose.Bones.Count) return material;
            var transform = pose.Bones[eye.boneIndex].ToModel;
            Vector3 center = Vector3.Transform(Xyz(eye.org), transform);
            if (!float.IsFinite(center.LengthSquared())) return material;
            Vector3 up = Unit(Vector3.TransformNormal(Xyz(eye.up), transform), Vector3.UnitZ);
            Vector3 forward = Unit(Vector3.TransformNormal(Xyz(eye.forward), transform), Vector3.UnitX);
            Vector3 left = Unit(Vector3.Cross(up, forward), Vector3.UnitY);
            forward = Unit(forward + (float)eye.zOffset * left, forward);
            left = Unit(Vector3.Cross(up, forward), left);
            up = Unit(Vector3.Cross(forward, left), up);
            float scale = eye.irisScale > 0 && double.IsFinite(eye.irisScale) ? (float)eye.irisScale : 1;
            float diameter = eye.radius > 0 && double.IsFinite(eye.radius) ? (float)(eye.radius * 2) : 1;
            Vector4 Project(Vector3 axis) => new(axis, .5f - Vector3.Dot(axis, center));
            data[Origin] = new(center, data[Origin].W);
            data[Up] = new(up, data[Up].W);
            data[IrisU] = Project(-left * scale);
            data[IrisV] = Project(-up * scale);
            data[GlintU] = Project(-left / diameter);
            data[GlintV] = Project(-up / diameter);
        }
        return material with { Constants = constants };
    }

    private static Vector3 Xyz(SourceVector v) => new((float)v.x, (float)v.y, (float)v.z);
    private static Vector3 Unit(Vector3 value, Vector3 fallback) =>
        float.IsFinite(value.LengthSquared()) && value.LengthSquared() > 1e-12f ? Vector3.Normalize(value) : fallback;
}
