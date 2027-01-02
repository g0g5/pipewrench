using System.Numerics;
using Pwmv.Core.Contracts;
using static Pwmv.Core.Rendering.SceneRenderer;

namespace Pwmv.Core.Rendering;

internal readonly record struct CameraTransform(Matrix4x4 ViewProjection, Vector3 Eye, Vector3 Right,
    Vector3 Up, Vector3 Back)
{
    internal static Camera Fit(SceneFrame initial, ImageSize size)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var mesh in initial.Meshes)
        {
            ValidateGeometry(mesh, default);
            foreach (int i in mesh.Indices.Span)
            {
                var point = mesh.Vertices.Span[i].Position;
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }
        }

        // Include only vertices referenced by the current body groups and LOD.
        Vector3 center = min * .5f + max * .5f;
        if (!Finite(center)) throw Failed("Cannot fit a camera without visible geometry.");
        float radiusSquared = 0;
        foreach (var mesh in initial.Meshes)
            foreach (int i in mesh.Indices.Span)
                radiusSquared = Math.Max(radiusSquared, Vector3.DistanceSquared(center, mesh.Vertices.Span[i].Position));
        if (!float.IsFinite(radiusSquared)) throw Failed("Geometry is too large to frame.");

        double radius = radiusSquared > 0 ? Math.Sqrt(radiusSquared) : 1;
        double tangent = Math.Tan(Math.PI / 6) * Math.Min(1, (double)size.Height / size.Width);
        double distance = radius * 1.1 / Math.Sin(Math.Atan(tangent));
        return new(center, distance, -45, 35.264, 0);
    }

    internal static CameraTransform Create(Camera camera, ImageSize size)
    {
        if (camera.Projection != "perspective")
            throw Unsupported("projection", camera.Projection);
        float distance = (float)camera.Distance;
        if (!Finite(camera.Target) || !float.IsFinite(distance) || distance <= 0 ||
            !double.IsFinite(camera.Yaw) || !double.IsFinite(camera.Pitch) || !double.IsFinite(camera.Roll) ||
            !(camera.Fov > 0 && camera.Fov < 180))
            throw Failed("Invalid camera parameters.");

        // Define right from yaw directly so looking straight up or down stays well-defined.
        var (sy, cy) = Angles(camera.Yaw);
        var (sp, cp) = Angles(camera.Pitch);
        var (sr, cr) = Angles(camera.Roll);
        Vector3 back = new(cp * cy, cp * sy, sp);
        Vector3 horizontal = new(-sy, cy, 0);
        Vector3 vertical = Vector3.Cross(back, horizontal);
        Vector3 right = cr * horizontal - sr * vertical;
        Vector3 up = sr * horizontal + cr * vertical;
        Vector3 eye = camera.Target + distance * back;
        Matrix4x4 view = new(
            right.X, up.X, back.X, 0,
            right.Y, up.Y, back.Y, 0,
            right.Z, up.Z, back.Z, 0,
            -Vector3.Dot(right, eye), -Vector3.Dot(up, eye), -Vector3.Dot(back, eye), 1);

        // Infinite reverse-Z with D32_FLOAT keeps precision even when the user orbits
        // inside the fitted sphere. Clip depth is near / distance along the view ray.
        float x = (float)(1 / Math.Tan(camera.Fov * Math.PI / 360));
        float y = x * size.Width / size.Height;
        float near = distance * 1e-5f;
        if (!Finite(eye) || !Finite(view.Translation) || !float.IsFinite(y) || near <= 0)
            throw Failed("Camera is outside the renderable range.");
        Matrix4x4 projection = new(x, 0, 0, 0, 0, y, 0, 0, 0, 0, 0, -1, 0, 0, near, 0);
        return new(view * projection, eye, right, up, back);
    }

    internal Matrix4x4 RasterProjection(ImageSize size, bool integerPixelCenters)
    {
        if (!integerPixelCenters) return ViewProjection;

        // Row vectors: add (w / width, -w / height) in clip space, shifting all depths
        // half a pixel right and down. Overlays measure lengths with the unshifted matrix.
        return ViewProjection * Matrix4x4.CreateTranslation(1f / size.Width, -1f / size.Height, 0);
    }

    private static (float Sin, float Cos) Angles(double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees % 360 * Math.PI / 180);
        return ((float)sin, (float)cos);
    }
}
