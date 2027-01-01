using System.Numerics;
using Pwmv.Core.Contracts;
using static Pwmv.Core.Rendering.SceneRenderer;

namespace Pwmv.Core.Rendering;

internal static class Overlays
{
    internal static List<Vertex> Create(SceneFrame frame, CameraTransform camera, ImageSize size,
        CancellationToken token)
    {
        List<Vertex> lines = [];
        var overlay = frame.State.Overlay;
        bool bones = overlay.Contains("bones");
        bool attachments = overlay.Contains("attachments");
        bool boxes = overlay.Contains("hitboxes");
        if (!bones && !attachments && !boxes) return lines;

        var pose = frame.Pose;
        if (bones && pose.Bones.Count == 0) throw Unsupported("overlay", "bones", "model_missing");
        if (attachments && pose.Attachments.Count == 0) throw Unsupported("overlay", "attachments", "model_missing");
        if (boxes && pose.Hitboxes.Count == 0) throw Unsupported("overlay", "hitboxes", "model_missing");

        var transforms = new Dictionary<int, Matrix4x4>();
        foreach (var bone in pose.Bones)
            if (!transforms.TryAdd(bone.Index, bone.ToModel))
                throw Failed($"Duplicate bone index {bone.Index}.");
        Matrix4x4 BoneMatrix(int index) => transforms.TryGetValue(index, out var matrix)
            ? matrix : throw Failed($"Overlay references missing bone {index}.");

        var m = camera.ViewProjection;
        float projection = new Vector3(m.M11, m.M21, m.M31).Length();
        float UnitsPerPixel(Vector3 p) => 2 * Vector3.Dot(camera.Eye - p, camera.Back) / (size.Width * projection);

        if (bones)
        {
            Vector4 yellow = new(1, .7f, .05f, 1);
            foreach (var bone in pose.Bones)
            {
                token.ThrowIfCancellationRequested();
                var point = bone.ToModel.Translation;
                if (bone.Parent is int parent) Line(BoneMatrix(parent).Translation, point, yellow);
                float radius = 3 * UnitsPerPixel(point);
                Line(point - radius * camera.Right, point + radius * camera.Right, yellow);
                Line(point - radius * camera.Up, point + radius * camera.Up, yellow);
            }
        }

        if (attachments)
        {
            foreach (var attachment in pose.Attachments)
            {
                token.ThrowIfCancellationRequested();
                var matrix = attachment.ToModel;
                var origin = matrix.Translation;
                float length = 10 * UnitsPerPixel(origin);
                Axis(Vector3.UnitX, new(1, .05f, .05f, 1));
                Axis(Vector3.UnitY, new(.05f, 1, .05f, 1));
                Axis(Vector3.UnitZ, new(.1f, .35f, 1, 1));

                void Axis(Vector3 axis, Vector4 color) =>
                    Line(origin, origin + Vector3.TransformNormal(axis * length, matrix), color);
            }
        }

        if (boxes)
        {
            Span<Vector3> corners = stackalloc Vector3[8];
            foreach (var box in pose.Hitboxes)
            {
                token.ThrowIfCancellationRequested();
                var matrix = BoneMatrix(box.Bone);
                for (int i = 0; i < 8; i++)
                {
                    Vector3 local = new((i & 1) == 0 ? box.Min.X : box.Max.X,
                        (i & 2) == 0 ? box.Min.Y : box.Max.Y, (i & 4) == 0 ? box.Min.Z : box.Max.Z);
                    corners[i] = Vector3.Transform(local, matrix);
                    for (int bit = 1; bit <= 4; bit <<= 1)
                        if ((i & bit) != 0) Line(corners[i ^ bit], corners[i], new(1, .15f, .75f, 1));
                }
            }
        }
        return lines;

        void Line(Vector3 a, Vector3 b, Vector4 color)
        {
            if (!Finite(a) || !Finite(b)) throw Failed("Non-finite overlay position.");
            lines.Add(new(a, default, default, default, color));
            lines.Add(new(b, default, default, default, color));
        }
    }
}
