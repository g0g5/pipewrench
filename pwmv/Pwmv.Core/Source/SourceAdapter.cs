using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;

namespace Pwmv.Core.Source;

internal sealed partial class SourceAdapter : IModelAdapter
{
    public bool Supports(int version) => version is >= 44 and <= 49;

    public IScene Create(ModelDocument model, IResourceSet resources, IModelReader reader, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Supports(model.Info.Version))
            throw new ViewerException(new("unsupported_mdl_version", $"Unsupported MDL version {model.Info.Version}."));
        if (model.Mdl is not SourceMdlFileData49 mdl || model.Vtx is not SourceVtxFileData07 vtx ||
            model.Vvd is not SourceVvdFileData04 vvd || mdl.boneCount <= 0 || mdl.skinFamilyCount <= 0)
            throw Invalid("Incomplete Source model.");

        var geometry = new SourceGeometry(mdl, vtx, vvd, token);
        var library = SourceLibrary.Load(model, resources, reader, token);
        var pose = CreatePoseSampler(library);
        var materials = CreateMaterials(resources, model.Info.Baseline, mdl, vtx, geometry, token);
        var info = model.Info with
        {
            Dependencies = library.Dependencies.Concat(materials.Dependencies).Distinct().ToArray(),
            Warnings = library.Warnings.Distinct().ToArray()
        };
        token.ThrowIfCancellationRequested();
        return new SourceScene(resources, info, library, geometry, pose, materials);
    }

    internal static ViewerException Invalid(string message) => new(new("invalid_model", message, Stage: "model"));
}
