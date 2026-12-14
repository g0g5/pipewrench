using System.Text;

namespace Pipewrench.Assets.Studio;

internal abstract partial class SourceModel
{
    private AssetTask task = null!;
    protected bool animationDataAvailable = true;
    internal abstract bool ContainsMesh { get; }

    internal static readonly string[] VtxExtensions = [".dx11.vtx", ".dx90.vtx", ".dx80.vtx", ".sw.vtx", ".vtx"];
    internal static readonly string[] LegacyVtxExtensions = [".dx80.vtx", ".dx7_2bone.vtx", ".vtx"];

    internal static bool IsTextureFile(SourceMdlFileData10 header) =>
        header is { textureCount: > 0, boneCount: 0, sequenceCount: 0, bodyPartCount: 0 };

    internal static bool ValidGoldHeader(SourceMdlFileData10 header) =>
        header.fileSize >= 244 && header.fileSize <= header.theActualFileSize &&
        header.sequenceGroupCount >= 0 && header.sequenceGroupCount <= header.fileSize / 104;

    internal static IEnumerable<(string File, int Group)> GoldCompanions(string path, SourceMdlFileData10 header)
    {
        if (!ValidGoldHeader(header))
            throw new InvalidDataException("Invalid GoldSrc model size or sequence group count.");
        string prefix = Path.ChangeExtension(path, null);
        for (int i = 1; i < header.sequenceGroupCount; i++)
            yield return ($"{prefix}{i:00}.mdl", i);
        if (header.textureCount == 0) yield return (prefix + "T.mdl", 0);
    }

    internal void Decompile(AssetTask conversion, BinaryReader mdl)
    {
        task = conversion;
        StudioDefaults.SmdFileNames.Clear();
        theInputFileReader = mdl;
        mdl.BaseStream.Position = 0;
        ReadMdlFileHeader_Internal();
        var header = theMdlFileDataGeneric;
        if (header.fileSize <= 0 || header.fileSize > header.theActualFileSize)
            throw new InvalidDataException("Invalid size in the MDL header.");
        mdl.BaseStream.Position = 0;
        ReadMdlFile_Internal();

        bool meshReady = ContainsMesh;
        switch (header)
        {
            case SourceMdlFileData10 gold:
                if (!ReadGoldCompanions(gold)) return;
                break;
            case SourceMdlFileData06:
                break;
            case SourceMdlFileData53 embedded:
                if (meshReady)
                {
                    meshReady = ReadEmbedded(embedded.vtxOffset, "VTX", ReadVtxFile_Internal);
                    meshReady &= ReadEmbedded(embedded.vvdOffset, "VVD", ReadVvdFile_Internal);
                }
                break;
            default:
                string physics = Path.ChangeExtension(task.Source, ".phy");
                if (File.Exists(physics) && !ReadCompanion(physics, ReadPhyFile_Internal))
                    thePhyFileDataGeneric = null;
                if (meshReady)
                {
                    meshReady = ReadVtx();
                    if (header is SourceMdlFileData49 or SourceMdlFileData52)
                        meshReady &= ReadCompanion(Path.ChangeExtension(task.Source, ".vvd"), ReadVvdFile_Internal);
                }
                if (header is SourceMdlFileData49 { animBlockCount: > 0 } or SourceMdlFileData52 { animBlockCount: > 0 })
                    animationDataAvailable = ReadCompanion(Path.ChangeExtension(task.Source, ".ani"), ReadAniFile_Internal);
                break;
        }

        WriteQcFile(Name + ".qc");
        if (meshReady && HasMeshData) WriteReferenceMeshFiles("");
        if (meshReady && HasLodMeshData) WriteLodMeshFiles("");
        if (HasPhysicsMeshData) WritePhysicsMeshSmdFile("");
        if (HasProceduralBonesData) WriteVrdFile(SourceFileNamesModule.GetVrdFileName(Name));
        if (meshReady && HasVertexAnimationData) WriteVertexAnimationVtaFiles("");
        if (HasBoneAnimationData) WriteBoneAnimationSmdFiles("");
        if (HasTextureFileData) WriteTextureFiles("");
    }

    private bool ReadGoldCompanions(SourceMdlFileData10 header)
    {
        bool valid = true;
        foreach (var (path, group) in GoldCompanions(task.Source, header))
        {
            valid &= ReadCompanion(path, () =>
            {
                bool texture = group == 0;
                if (theInputFileReader.ReadUInt32() != (texture ? 0x54534449 : 0x51534449) ||
                    theInputFileReader.ReadInt32() != 10)
                    throw new InvalidDataException("Expected a GoldSrc texture or sequence file.");
                theInputFileReader.BaseStream.Position = 0;
                if (texture) ReadTextureMdlFile_Internal();
                else ReadSequenceGroupMdlFile(group);
            });
        }
        return valid;
    }

    private bool ReadVtx()
    {
        string[] extensions = Version == 2531 ? LegacyVtxExtensions : VtxExtensions;
        string? mismatch = null;
        string reason = "No VTX file found.";
        foreach (string extension in extensions)
        {
            string path = Path.ChangeExtension(task.Source, extension);
            if (!File.Exists(path)) continue;
            if (theMdlFileDataGeneric is SourceMdlFileData49)
            {
                try
                {
                    using var file = new BinaryReader(File.OpenRead(path));
                    file.BaseStream.Position = 16;
                    if (file.ReadInt32() != theMdlFileDataGeneric.checksum)
                        throw new InvalidDataException("VTX checksum does not match this MDL.");
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
                {
                    mismatch = path;
                    reason = ex.Message;
                    continue;
                }
            }
            return ReadCompanion(path, ReadVtxFile_Internal);
        }
        string missing = mismatch ?? Path.ChangeExtension(task.Source, ".vtx");
        task.Dependency(missing);
        task.Error("invalid_vtx", missing, reason);
        return false;
    }

    private bool ReadEmbedded(int offset, string format, Action read)
    {
        try
        {
            if (offset <= 0) throw new InvalidDataException("Missing embedded mesh data.");
            theInputFileReader.BaseStream.Position = offset;
            read();
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            task.Error("invalid_mdl_dependency", task.Source, $"{format}: {ex.Message}");
            return false;
        }
    }

    private bool ReadCompanion(string path, Action read)
    {
        task.Token.ThrowIfCancellationRequested();
        task.Dependency(path);
        try
        {
            using var reader = new BinaryReader(File.OpenRead(path), Encoding.ASCII);
            theInputFileReader = reader;
            read();
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            task.Error("invalid_mdl_dependency", path, ex.Message);
            return false;
        }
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
