using System.Text;
using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Models;

internal sealed class ModelReader : IModelReader
{
    private static readonly string[] SdkVtx = [".dx90.vtx"];
    private static readonly string[] PreviewVtx = [".dx90.vtx", ".dx11.vtx", ".dx80.vtx", ".sw.vtx", ".vtx"];

    public ModelDocument Read(Resource model, IResourceSet resources, CancellationToken token) =>
        Read(model, resources, null, token);

    internal ModelDocument ReadRoot(OpenRequest request, IResourceSet resources, CancellationToken token) =>
        Read(resources.Root, resources, request, token);

    private static ModelDocument Read(Resource model, IResourceSet resources, OpenRequest? request, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var context = resources.Context;
        Dictionary<string, Origin> origins = new(StringComparer.OrdinalIgnoreCase);
        Stream? Open(string path)
        {
            try
            {
                var found = resources.Find(path, token);
                if (found == null) return null;
                origins[path] = found.Origin;
                return found.Open(token);
            }
            catch (ViewerException ex)
            {
                // A failed package entry is diagnosed like a failed loose file.
                // The shared reader knows whether this particular companion is required.
                throw new InvalidDataException(ex.Error.Message, ex);
            }
        }

        string path = model.VirtualPath;
        StudioModel data;
        int version;
        try
        {
            using var reader = new BinaryReader(model.Open(token), Encoding.ASCII);
            token.ThrowIfCancellationRequested();
            version = StudioReader.ReadVersion(reader) ?? throw Invalid(path, "Expected an IDST model header.");
            if (version is not (10 or >= 44 and <= 49))
                throw new ViewerException(new("unsupported_mdl_version", $"Unsupported MDL version {version}.", Path: path, Stage: "open"));
            if (request != null) SceneLoader.ValidateContext(request, resources, version == 10 ? "goldsrc" : "source", token);
            data = StudioReader.Read(reader, version, path, Open, token, version == 49 ? PreviewVtx : SdkVtx,
                resolveAnimationPath: true) ?? throw Invalid(path, $"No reader for MDL {version}.");
        }
        catch (Exception ex) when (StudioReader.IsReadError(ex))
        {
            throw Invalid(path, ex.Message);
        }

        bool gold = version == 10;
        string engine = gold ? "goldsrc" : "source";
        if (!data.ContainsMesh && (request != null || gold || !data.Mdl.theMdlFileOnlyHasAnimations))
            throw Invalid(path, "No renderable mesh in the selected model.");

        List<Dependency> dependencies = [];
        List<Warning> warnings = [.. resources.Warnings];
        if (version == 49)
            warnings.Add(new("unverified_format", $"MDL {version} is a preview format.", Path: path));
        foreach (var dep in data.Dependencies)
        {
            if (dep.Problem != null)
            {
                var code = dep.Missing ? "missing_dependency" : "invalid_model";
                if (dep.Geometry) throw new ViewerException(new(code, dep.Problem, Path: dep.Path, Stage: "open"));
                warnings.Add(new(dep.Missing ? "missing_dependency" : "invalid_dependency", dep.Problem, Path: dep.Path));
            }
            dependencies.Add(new(dep.Path, dep.Path == path ? model.Origin : origins.GetValueOrDefault(dep.Path), dep.Problem));
        }

        string baseline = gold ? "hl25" : string.Equals(context.Template, "sdk2013sp", StringComparison.OrdinalIgnoreCase)
            ? "sdk2013sp" : "sdk2013mp";
        token.ThrowIfCancellationRequested();
        request ??= new(model.Origin.Entry == null && context.Profile == null ? model.Origin.Path : "game:" + path,
            context.Profile, context.GameDir);
        var info = new ModelInfo(request, context, model.Origin, version, engine, engine + "-managed", baseline,
            dependencies, warnings);
        return new ModelDocument(info, data.Mdl, data.Vtx, data.Vvd, data.Ani, data.Phy, data.Texture, data.Groups);
    }

    private static ViewerException Invalid(string path, string message) =>
        new(new Failure("invalid_model", message, Path: path, Stage: "open"));
}
