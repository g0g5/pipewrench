using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source.Materials;

internal sealed record SourceTextureInfo(string Path, int Width, int Height, int Flags,
    int Frames, int Levels, bool Srgb, bool IsCube);

// One instance per scene. A LOD substitution can change the name without
// changing the skin's texture index. Distinct indices can share image data.
internal sealed class SourceMaterials(IResourceSet resources, string baseline)
{
    private readonly Dictionary<(int, string, string), Material> materials = [];
    private readonly Dictionary<(string, int, bool), VtfTexture> images = [];
    private readonly Dictionary<IReadOnlyList<Texture>, SourceTextureInfo[]> metadata = new(ReferenceEqualityComparer.Instance);

    // Pose-dependent draws share the original texture list and its inspect rows.
    internal IReadOnlyList<SourceTextureInfo> Describe(Material material) =>
        metadata.TryGetValue(material.Textures, out var info) ? info : [];

    internal Material Resolve(int index, string name, IReadOnlyList<string> directories, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var key = (index, name, string.Join('\0', directories));
        if (materials.TryGetValue(key, out var existing)) return existing;
        var binding = new Binding(this, resources, baseline, token);
        Material result = binding.Resolve(index, name, directories);
        token.ThrowIfCancellationRequested();
        materials.Add(key, result);
        if (result.Textures.Count > 0) metadata.Add(result.Textures, binding.Textures.Distinct().ToArray());
        return result;
    }

    private static string PathFor(string name, string extension)
    {
        string path = string.Join('/', name.Trim().Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries));
        if (path.Length == 0 || path.Contains(':') || path.Split('/').Any(s => s is "." or ".."))
            throw new InvalidDataException($"Invalid material path '{name}'.");
        if (!path.StartsWith("materials/", StringComparison.OrdinalIgnoreCase)) path = "materials/" + path;
        return path.EndsWith(extension, StringComparison.OrdinalIgnoreCase) ? path : path + extension;
    }

    private static bool AssetError(Exception ex) => ex is IOException or InvalidDataException
        or UnauthorizedAccessException or NotSupportedException or OverflowException
        or ViewerException { Error.Code: "resource_read_failed" };

    private sealed class Binding(SourceMaterials owner, IResourceSet resources, string baseline, CancellationToken token)
    {
        internal readonly List<SourceTextureInfo> Textures = [];
        private readonly List<string> missing = [];
        private readonly List<string> problems = [];
        private string shader = "";
        private MaterialParameters parameters = new();

        internal Material Resolve(int index, string name, IReadOnlyList<string> directories)
        {
            var reader = new Vmt(path => Require(PathFor(path, ".vmt")), baseline, token);
            try
            {
                var file = Locate(name, directories);
                var doc = reader.Read(file);
                shader = doc.Key;
                parameters = new(doc);
                bool unlit = doc.Is("UnlitGeneric");
                if (doc.Is("Eyes") || doc.Is("EyeRefract") || doc.Is("Teeth"))
                    return Face(index, name, doc);
                var albedo = Map("$basetexture", "$frame", !unlit || !parameters.Flag("$gammacolorread"));
                if (albedo == null && problems.Count == 0) problems.Add("No base texture specified.");
                if (!unlit && !doc.Is("VertexLitGeneric") && !doc.Is("Refract"))
                {
                    problems.Add($"Unsupported shader '{shader}'.");
                    return Fallback(index, name, string.Join(" ", problems), albedo);
                }
                if (doc.Is("Refract")) parameters.Unsupported.Add(shader);
                return Standard(index, name, albedo, unlit);
            }
            catch (Exception ex) when (AssetError(ex))
            {
                shader = reader.Shader;
                return Fallback(index, name, ex.Message);
            }
        }

        private Resource Locate(string name, IReadOnlyList<string> directories)
        {
            var tried = new List<string>();
            foreach (string dir in directories.DefaultIfEmpty(""))
            {
                string path = PathFor(dir + "/" + name, ".vmt");
                if (resources.Find(path, token) is { } hit) return hit;
                tried.Add(path);
            }
            missing.AddRange(tried.Distinct(StringComparer.OrdinalIgnoreCase));
            throw new InvalidDataException($"Material '{name}' not found.");
        }

        private Resource Require(string path)
        {
            if (resources.Find(path, token) is { } hit) return hit;
            missing.Add(path);
            throw new InvalidDataException($"Resource '{path}' not found.");
        }

        private VtfTexture Load(string name, int frame, bool srgb, bool cube)
        {
            string path = PathFor(name, ".vtf");
            var key = (path.ToLowerInvariant(), frame, srgb);
            if (!owner.images.TryGetValue(key, out var image))
            {
                var file = Require(path);
                using var stream = file.Open(token);
                try { image = VtfTexture.Read(stream, frame, srgb, token); }
                catch (Exception ex) when (AssetError(ex))
                {
                    throw new InvalidDataException($"Cannot decode '{path}'. {ex.Message}", ex);
                }
                owner.images.Add(key, image);
            }
            if (image.IsCube != cube)
                throw new InvalidDataException($"Invalid texture type for '{path}'.");
            Textures.Add(new(path, image.Top.Width, image.Top.Height,
                image.Flags, image.Frames, image.Levels, image.Top.Srgb, cube));
            return image;
        }

        private VtfTexture? Map(string key, string? frameKey, bool srgb, bool cube = false, bool bind = true)
        {
            string? path = parameters.Get(key);
            int frame = frameKey == null ? 0 : (int)parameters.Number(frameKey);
            if (string.IsNullOrWhiteSpace(path)) return null;
            try
            {
                if (bind) return Load(path, frame, srgb, cube);
                // Even when a prerequisite failed, record missing sibling maps
                // without decoding or reporting them as bound textures.
                Require(PathFor(path, ".vtf"));
                return null;
            }
            catch (Exception ex) when (AssetError(ex))
            {
                problems.Add(ex.Message);
                return null;
            }
        }

        private VtfTexture? Environment(bool bind, out bool preview)
        {
            preview = parameters.Get("$envmap")?.Trim().Equals("env_cubemap",
                StringComparison.OrdinalIgnoreCase) == true;
            if (!preview) return Map("$envmap", "$envmapframe", true, cube: true, bind: bind);
            parameters.Get("$envmapframe");
            // Prefer the viewer's own studio environment from mounted content.
            // No map dependency is required and a scene override still wins.
            const string studio = "materials/hlmv/cubemap.vtf";
            try
            {
                if (bind && resources.Find(studio, token) != null)
                    return Load(studio, 0, true, true);
            }
            catch (Exception ex) when (AssetError(ex)) { problems.Add(ex.Message); }
            return null;
        }

        private Material Standard(int index, string name, VtfTexture? albedo, bool unlit)
        {
            var p = parameters;
            bool bind = albedo != null;
            bool mp = !unlit && baseline.Equals("sdk2013mp", StringComparison.OrdinalIgnoreCase);
            var surface = new GenericSurface(unlit, mp);
            if (!unlit)
            {
                surface.Bump = Map("$bumpmap", "$bumpframe", false, bind: bind);
                if (bind && p.Get("$bumpmap") is { Length: > 0 } && surface.Bump == null)
                    p.Unsupported.Add("$bumpmap");
                if (surface.Bump != null && p.Get("$albedo") is { Length: > 0 })
                {
                    if (Map("$albedo", "$frame", true) is { } alternative)
                    {
                        albedo = alternative;
                        // The replacement, not the disabled base image, occupies t0.
                        Textures[0] = Textures[^1];
                        Textures.RemoveAt(Textures.Count - 1);
                    }
                }
                surface.Warp = Map("$lightwarptexture", null, false, bind: bind);
                surface.BasePhong = p.Flag("$basemapalphaphongmask");
                if (p.Flag("$phong"))
                {
                    surface.Phong = surface.Bump != null || surface.BasePhong || surface.Warp != null;
                    if (!surface.Phong) p.Unsupported.Add("$phong");
                    surface.Exponent = Map("$phongexponenttexture", null, false, bind: bind && surface.Phong);
                    surface.SpecWarp = Map("$phongwarptexture", null, false, bind: bind && surface.Phong);
                }
                surface.GlowMask = Map("$selfillummask", null, false, bind: bind);
                if (mp)
                {
                    surface.Baked = Map("$lightmap", null, false, bind: bind);
                    surface.Tree = (int)p.Number("$treesway");
                    if (surface.Tree is < 0 or > 2)
                    {
                        p.Unsupported.Add("$treesway");
                        surface.Tree = 0;
                    }
                }
            }

            int mode = (int)p.Number("$detailblendmode");
            int maxMode = surface.Phong || surface.Bump != null ? 6 : 9;
            if (mode < 0 || mode > maxMode)
                p.Unsupported.Add("$detailblendmode");
            else
            {
                surface.Detail = Map("$detail", "$detailframe", mode != 0, bind: bind);
                surface.DetailMode = mode;
            }
            surface.Cube = Environment(bind, out surface.UsePreview);
            surface.Mask = Map("$envmapmask", "$envmapmaskframe", false,
                bind: bind && (surface.UsePreview || surface.Cube != null));
            return Report(surface.Build(index, name, shader, p, albedo), albedo == null);
        }

        private Material Face(int index, string name, VmtEntry doc)
        {
            bool refract = doc.Is("EyeRefract"), teeth = doc.Is("Teeth");
            var primary = refract ? Map("$iris", "$irisframe", true) : Map("$basetexture", "$frame", true);
            bool bind = primary != null;
            if (!bind && problems.Count == 0) problems.Add(refract ? "No iris specified." : "No base texture specified.");
            var face = new FaceSurface();
            if (teeth)
                face.Bump = Map("$bumpmap", "$bumpframe", false, bind: bind);
            else if (refract)
            {
                face.Bump = Map("$corneatexture", null, false, bind: bind);
                face.Occlusion = Map("$ambientoccltexture", null, true, bind: bind);
                face.Warp = Map("$lightwarptexture", null, false, bind: bind);
                face.Cube = Environment(bind, out face.UsePreview);
            }
            else
            {
                face.Iris = Map("$iris", "$irisframe", true, bind: bind);
                face.Glint = Map("$glint", "$glintframe", false, bind: bind);
            }
            return Report(face.Build(index, name, shader, parameters, primary, refract, teeth), !bind);
        }

        private Material Report(Material material, bool fallback)
        {
            var p = parameters;
            string[] unsupported = p.Unhandled();
            foreach (string key in unsupported)
            {
                if (key.ToLowerInvariant() is not ("$bumpmap" or "$normalmap" or "$envmap" or "$envmapmask"
                    or "$phongexponenttexture" or "$phongwarptexture" or "$detail" or "$lightwarptexture"
                    or "$selfillummask" or "$iris" or "$corneatexture" or "$ambientoccltexture"
                    or "$ambientocclusiontexture" or "$lightmap" or "$albedo" or "$glint")) continue;
                if (p.Get(key) is not { Length: > 0 } path || path.Equals("env_cubemap", StringComparison.OrdinalIgnoreCase))
                    continue;
                try { Require(PathFor(path, ".vtf")); }
                catch (Exception ex) when (AssetError(ex)) { problems.Add(ex.Message); }
            }
            if (unsupported.Length != 0) problems.Add("Unsupported: " + string.Join(", ", unsupported) + ".");
            string code = fallback ? "material_fallback" : "material_incomplete";
            return material with
            {
                Unsupported = unsupported,
                Missing = missing.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                Warnings = problems.Count == 0 ? [] :
                    [new(code, string.Join(" ", problems.Distinct()), 1, missing.FirstOrDefault())]
            };
        }

        private Material Fallback(int index, string name, string reason, VtfTexture? albedo = null)
        {
            var material = albedo == null
                ? GenericSurface.Neutral(index, name, shader)
                : new GenericSurface(false, false).Build(index, name, shader, new(), albedo);
            return material with
            {
                Unsupported = albedo == null ? parameters.Unhandled() : [shader, .. parameters.Unhandled()],
                Missing = missing.ToArray(),
                Warnings = [new("material_fallback", reason, 1, missing.FirstOrDefault())]
            };
        }
    }
}
