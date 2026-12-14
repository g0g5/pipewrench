using Pipewrench.Assets.Studio;

namespace Pipewrench.Assets;

internal sealed class ModelHandler : IAssetHandler
{
    public bool Supports(string extension) => extension.Equals(".mdl", StringComparison.OrdinalIgnoreCase);

    public IEnumerable<string> CompanionCandidates(string source)
    {
        foreach (var suffix in SourceModel.VtxExtensions.Union(SourceModel.LegacyVtxExtensions))
            yield return Path.ChangeExtension(source, suffix);
        yield return Path.ChangeExtension(source, ".ani");
        yield return Path.ChangeExtension(source, ".phy");
        yield return Path.ChangeExtension(source, ".vvd");
    }

    public IEnumerable<string> Group(IReadOnlyList<string> files)
    {
        if (files.Count < 2) return files;

        HashSet<string> sequences = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> textures = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> dependencies = new(StringComparer.OrdinalIgnoreCase);
        List<(string Path, SourceMdlFileData10 Header)> models = [];
        foreach (string path in files)
        {
            try
            {
                using var reader = new BinaryReader(File.OpenRead(path), System.Text.Encoding.ASCII);
                uint signature = reader.ReadUInt32();
                if (reader.ReadInt32() != 10) continue;
                if (signature == 0x51534449) sequences.Add(path); // IDSQ
                if (signature != 0x54534449) continue; // IDST
                reader.BaseStream.Position = 0;
                var header = new SourceMdlFileData10();
                new SourceMdlFile10(reader, header).ReadMdlHeader();
                if (SourceModel.IsTextureFile(header))
                    textures.Add(path);
                else
                    models.Add((path, header));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Leave unreadable candidates in the batch for individual diagnostics.
            }
        }
        foreach (var (path, header) in models)
        {
            if (!SourceModel.ValidGoldHeader(header)) continue;
            foreach (var (file, group) in SourceModel.GoldCompanions(path, header))
                if ((group == 0 ? textures : sequences).Contains(file)) dependencies.Add(file);
        }
        return files.Where(file => !dependencies.Contains(file));
    }

    public void Process(AssetTask task)
    {
        string path = task.Source;
        using var reader = new BinaryReader(File.OpenRead(path), System.Text.Encoding.ASCII);
        if (reader.BaseStream.Length < 8 || reader.ReadUInt32() != 0x54534449) // IDST
        {
            task.Error("invalid_mdl_header", path, "Expected an IDST model header.");
            return;
        }
        int version = reader.ReadInt32();
        task.Version = version;
        SourceModel? model = version switch
        {
            6 => new SourceModel06(path, version),
            10 => new SourceModel10(path, version),
            2531 => new SourceModel2531(path, version),
            >= 27 and <= 31 => new SourceModel31(path, version),
            32 => new SourceModel32(path, version),
            35 or 36 => new SourceModel36(path, version),
            37 => new SourceModel37(path, version),
            >= 44 and <= 49 or >= 54 and <= 56 or 58 or 59 => new SourceModel49(path, version),
            52 => new SourceModel52(path, version),
            53 => new SourceModel53(path, version),
            _ => null
        };
        if (model is null)
        {
            task.Error("unsupported_mdl_version", path, $"Unsupported MDL version {version}.");
            return;
        }
        model.Decompile(task, reader);
    }
}
