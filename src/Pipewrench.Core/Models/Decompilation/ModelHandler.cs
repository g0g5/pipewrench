using Pipewrench.Assets.Studio;

namespace Pipewrench.Assets;

internal sealed class ModelHandler : IAssetHandler
{
    public bool Supports(string extension) => extension.Equals(".mdl", StringComparison.OrdinalIgnoreCase);

    public IEnumerable<string> CompanionCandidates(string source, CancellationToken token)
    {
        foreach (var suffix in StudioReader.VtxExtensions.Union(StudioReader.LegacyVtxExtensions))
            yield return Path.ChangeExtension(source, suffix);
        yield return Path.ChangeExtension(source, ".ani");
        yield return Path.ChangeExtension(source, ".phy");
        yield return Path.ChangeExtension(source, ".vvd");
    }

    public IEnumerable<string> Group(IReadOnlyList<string> files, bool allowIndexFallback, CancellationToken token)
    {
        if (files.Count < 2) return files;

        HashSet<string> sequences = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> textures = new(StringComparer.OrdinalIgnoreCase);
        HashSet<string> dependencies = new(StringComparer.OrdinalIgnoreCase);
        List<(string Path, SourceMdlFileData10 Header)> models = [];
        foreach (string path in files)
        {
            token.ThrowIfCancellationRequested();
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
                if (StudioReader.IsTextureFile(header))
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
            token.ThrowIfCancellationRequested();
            if (!StudioReader.ValidGoldHeader(header)) continue;
            foreach (var (file, group) in StudioReader.GoldCompanions(path, header))
                if ((group == 0 ? textures : sequences).Contains(file)) dependencies.Add(file);
        }
        return files.Where(file => !dependencies.Contains(file));
    }

    public void Process(AssetTask task)
    {
        string path = task.Source;
        using var reader = new BinaryReader(File.OpenRead(path), System.Text.Encoding.ASCII);
        if (StudioReader.ReadVersion(reader) is not int version)
        {
            task.Error("invalid_mdl_header", path, "Expected an IDST model header.");
            return;
        }
        task.Version = version;
        var data = StudioReader.Read(reader, version, path, file => File.Exists(file) ? File.OpenRead(file) : null, task.Token);
        if (data == null)
        {
            task.Error("unsupported_mdl_version", path, $"Unsupported MDL version {version}.");
            return;
        }
        SourceModel writer = data.Mdl switch
        {
            SourceMdlFileData06 => new SourceModel06(path, version),
            SourceMdlFileData10 => new SourceModel10(path, version),
            SourceMdlFileData2531 => new SourceModel2531(path, version),
            SourceMdlFileData31 => new SourceModel31(path, version),
            SourceMdlFileData32 => new SourceModel32(path, version),
            SourceMdlFileData36 => new SourceModel36(path, version),
            SourceMdlFileData37 => new SourceModel37(path, version),
            SourceMdlFileData49 => new SourceModel49(path, version),
            SourceMdlFileData52 => new SourceModel52(path, version),
            SourceMdlFileData53 => new SourceModel53(path, version),
            _ => throw new InvalidDataException("No converter for this model.")
        };
        writer.Decompile(task, data);
    }
}
