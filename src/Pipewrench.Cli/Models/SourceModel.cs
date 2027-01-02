namespace Pipewrench.Assets.Studio;

internal abstract partial class SourceModel
{
    private AssetTask task = null!;
    protected bool animationDataAvailable = true;

    internal void Decompile(AssetTask conversion, StudioModel model)
    {
        task = conversion;
        StudioDefaults.SmdFileNames.Clear();
        bool meshReady = model.ContainsMesh;
        foreach (var dependency in model.Dependencies)
        {
            if (dependency.Path != task.Source) task.Dependency(dependency.Path);
            if (dependency.Problem == null) continue;
            task.Error(dependency.Kind == CompanionKind.Vtx ? "invalid_vtx" : "invalid_mdl_dependency",
                dependency.Path, dependency.Problem);
            if (dependency.Geometry) meshReady = false;
            if (dependency.Kind == CompanionKind.Animation) animationDataAvailable = false;
        }
        if (model.Mdl is SourceMdlFileData10 && model.Dependencies.Any(d => d.Problem != null)) return;
        theMdlFileDataGeneric = model.Mdl;
        thePhyFileDataGeneric = model.Phy;
        Bind(model);

        WriteQcFile(Name + ".qc");
        if (meshReady && HasMeshData) WriteReferenceMeshFiles("");
        if (meshReady && HasLodMeshData) WriteLodMeshFiles("");
        if (HasPhysicsMeshData) WritePhysicsMeshSmdFile("");
        if (HasProceduralBonesData) WriteVrdFile(SourceFileNamesModule.GetVrdFileName(Name));
        if (meshReady && HasVertexAnimationData) WriteVertexAnimationVtaFiles("");
        if (HasBoneAnimationData) WriteBoneAnimationSmdFiles("");
        if (HasTextureFileData) WriteTextureFiles("");
    }

    protected void WriteOutput(string path, Action<Stream> write) => task.Write(path, write);

    protected void Render(string path, Action write)
    {
        void RenderText(Stream stream)
        {
            using var writer = new StreamWriter(stream, leaveOpen: true);
            theOutputFileTextWriter = writer;
            write();
        }

        // QC allocates shared mesh and animation names. Do this even during preview.
        if (task.DryRun && path == theQcPathFileName) RenderText(Stream.Null);
        WriteOutput(path, RenderText);
    }
}
