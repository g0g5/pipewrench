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
    private readonly Dictionary<Material, SourceTextureInfo[]> metadata = new(ReferenceEqualityComparer.Instance);

    // Expose the source assets, not the implementation's GPU atlases or padding.
    internal IReadOnlyList<SourceTextureInfo> Describe(Material material) =>
        metadata.TryGetValue(material, out var info) ? info : [];

    internal Material Resolve(int index, string name, IReadOnlyList<string> directories, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var key = (index, name, string.Join('\0', directories));
        if (materials.TryGetValue(key, out var existing)) return existing;
        var binding = new Binding(this, resources, baseline, token);
        Material result = binding.Resolve(index, name, directories);
        token.ThrowIfCancellationRequested();
        materials.Add(key, result);
        metadata.Add(result, binding.Textures.Distinct().ToArray());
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
                bool standard = unlit || doc.Is("VertexLitGeneric") || doc.Is("Teeth") ||
                    doc.Is("Eyes") || doc.Is("EyeRefract") || doc.Is("Refract");

                var albedo = Map("$basetexture", "$frame", !unlit || !parameters.Flag("$gammacolorread"));
                if (albedo == null && problems.Count == 0) problems.Add("No base texture specified.");
                if (!standard)
                {
                    problems.Add($"Unsupported shader '{shader}'.");
                    return Fallback(index, name, string.Join(" ", problems), albedo);
                }
                if (!unlit && !doc.Is("VertexLitGeneric")) parameters.Unsupported.Add(shader);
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
            Textures.Add(new(path, image.Top.Width / (cube ? 3 : 1), image.Top.Height / (cube ? 2 : 1),
                image.Flags, image.Frames, image.Levels, image.Top.Srgb, cube));
            return image;
        }

        private VtfTexture? Map(string key, string frameKey, bool srgb, bool cube = false, bool bind = true)
        {
            string? path = parameters.Get(key);
            int frame = (int)parameters.Number(frameKey);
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

        private Material Standard(int index, string name, VtfTexture? albedo, bool unlit)
        {
            var p = parameters;
            var surface = new GenericSurface(albedo, unlit);
            if (unlit)
            {
                int mode = (int)p.Number("$detailblendmode");
                if (mode is < 0 or > 9)
                    p.Unsupported.Add("$detailblendmode");
                else
                {
                    surface.Detail = Map("$detail", "$detailframe", mode != 0, bind: albedo != null);
                    surface.DetailMode = mode;
                }
                if (p.Get("$envmap") is { Length: > 0 } env)
                {
                    surface.UsePreview = env.Equals("env_cubemap", StringComparison.OrdinalIgnoreCase);
                    if (surface.UsePreview) p.Get("$envmapframe");
                    else surface.Cube = Map("$envmap", "$envmapframe", true, cube: true, bind: albedo != null);
                }
                surface.Mask = Map("$envmapmask", "$envmapmaskframe", false,
                    bind: albedo != null && (surface.UsePreview || surface.Cube != null));
            }

            var material = surface.Build(index, name, shader, p);
            string[] unsupported = p.Unhandled();
            foreach (string key in unsupported)
            {
                if (key.ToLowerInvariant() is not ("$bumpmap" or "$normalmap" or "$envmap" or "$envmapmask"
                    or "$phongexponenttexture" or "$phongwarptexture" or "$detail" or "$lightwarptexture"
                    or "$selfillummask" or "$iris" or "$corneatexture" or "$ambientoccltexture")) continue;
                if (p.Get(key) is not { Length: > 0 } path || path.Equals("env_cubemap", StringComparison.OrdinalIgnoreCase))
                    continue;
                try { Require(PathFor(path, ".vtf")); }
                catch (Exception ex) when (AssetError(ex)) { problems.Add(ex.Message); }
            }
            if (unsupported.Length != 0) problems.Add("Unsupported: " + string.Join(", ", unsupported) + ".");
            string code = albedo == null ? "material_fallback" : "material_incomplete";
            return material with
            {
                Unsupported = unsupported,
                Missing = missing.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                Warnings = problems.Count == 0 ? [] :
                    [new(code, string.Join(" ", problems), 1, missing.FirstOrDefault())]
            };
        }

        private Material Fallback(int index, string name, string reason, VtfTexture? albedo = null)
        {
            var material = albedo == null
                ? GenericSurface.Neutral(index, name, shader)
                : new GenericSurface(albedo, false).Build(index, name, shader, new());
            return material with
            {
                Unsupported = albedo == null ? parameters.Unhandled() : [shader, .. parameters.Unhandled()],
                Missing = missing.ToArray(),
                Warnings = [new("material_fallback", reason, 1, missing.FirstOrDefault())]
            };
        }
    }
}
