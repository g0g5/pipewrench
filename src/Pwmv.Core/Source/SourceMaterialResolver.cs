using Pipewrench.Assets.Studio;
using Pwmv.Core.Contracts;
using Pwmv.Core.Source.Materials;

namespace Pwmv.Core.Source;

internal sealed partial class SourceAdapter
{
    private static ISourceMaterials CreateMaterials(IResourceSet resources, string baseline, SourceMdlFileData49 mdl,
        SourceVtxFileData07 vtx, SourceGeometry geometry, CancellationToken token) =>
        new SourceMaterialResolver(resources, baseline, mdl, vtx, geometry, token);
}

internal interface ISourceMaterials : IMaterialResolver
{
    IReadOnlyList<Dependency> Dependencies { get; }
    Material Bind(SourceGeometry.Mesh mesh, ModelState state, Pose pose, CancellationToken token);
    IReadOnlyList<SourceTextureInfo> Describe(Material material);
}

// Resolve each reachable texture slot once per LOD replacement. Opening all skins
// here keeps dependencies frozen across state changes and speculative sheet cells.
internal sealed class SourceMaterialResolver : ISourceMaterials
{
    private readonly SourceMdlFileData49 mdl;
    private readonly SourceMaterials resolver;
    private readonly Dictionary<(int Lod, int Index), Material> bindings = [];
    public IReadOnlyList<Dependency> Dependencies { get; }

    internal SourceMaterialResolver(IResourceSet resources, string baseline, SourceMdlFileData49 mdl,
        SourceVtxFileData07 vtx, SourceGeometry geometry, CancellationToken token)
    {
        this.mdl = mdl;
        var inputs = new MaterialInputs(resources);
        resolver = new SourceMaterials(inputs, baseline);
        for (int lod = 0; lod < geometry.Levels.Length; lod++)
        {
            var replacements = vtx.theVtxMaterialReplacementLists?[lod].theVtxMaterialReplacements;
            foreach (int slot in geometry.Levels[lod].Meshes.Select(mesh => mesh.SkinRef).Distinct())
            foreach (var skin in mdl.theSkinFamilies)
            {
                token.ThrowIfCancellationRequested();
                int index = skin[slot];
                if (bindings.ContainsKey((lod, index))) continue;
                string name = replacements?.FirstOrDefault(r => r.materialIndex == index)?.theName
                    ?? mdl.theTextures[index].thePathFileName;
                var material = resolver.Resolve(index, name, mdl.theTexturePaths ?? [], token);
                bindings.Add((lod, index), material);
                foreach (string path in material.Missing)
                    inputs.ReportMissing(path);
            }
        }
        Dependencies = inputs.Files.Values.ToArray();
    }

    public Material Resolve(int skinRef, ModelState state, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        int index = mdl.theSkinFamilies[state.Skin!.Value][skinRef];
        return bindings[(state.Lod!.Value, index)];
    }

    public IReadOnlyList<SourceTextureInfo> Describe(Material material) => resolver.Describe(material);

    public Material Bind(SourceGeometry.Mesh mesh, ModelState state, Pose pose, CancellationToken token)
    {
        var material = Resolve(mesh.SkinRef, state, token);
        return material.Program == "source_face" ? FaceSurface.Bind(material, mdl, mesh, pose) : material;
    }

    // Non-owning view. Record actual hits, not unsuccessful search-directory probes.
    private sealed class MaterialInputs(IResourceSet source) : IResourceSet
    {
        internal Dictionary<string, Dependency> Files { get; } = new(StringComparer.OrdinalIgnoreCase);
        public GameContext Context => source.Context;
        public Resource Root => source.Root;
        public IReadOnlyList<Warning> Warnings => source.Warnings;
        public Resource? Find(string virtualPath, CancellationToken token)
        {
            var file = source.Find(virtualPath, token);
            if (file != null) Files[file.VirtualPath] = new(file.VirtualPath, file.Origin);
            return file;
        }

        internal void ReportMissing(string path)
        {
            Files[path] = new(path, Files.GetValueOrDefault(path)?.Origin, "Material resource unavailable.");
        }

        public void Dispose() { }
    }
}
