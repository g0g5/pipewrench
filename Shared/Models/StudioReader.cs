using System.Text;

namespace Pipewrench.Assets.Studio;

internal enum CompanionKind { Texture, Sequence, Vtx, Vvd, Animation, Physics }

internal sealed record ModelDependency(string Path, CompanionKind Kind, string? Problem = null, bool Missing = false)
{
    internal bool TryNextVtx { get; init; }
    internal bool Geometry => Kind is CompanionKind.Vtx or CompanionKind.Vvd;
}

// A fresh graph per read. Writers may mutate their own copy after the read completes.
internal sealed class StudioModel(SourceMdlFileDataBase mdl, bool containsMesh)
{
    internal SourceMdlFileDataBase Mdl { get; } = mdl;
    internal bool ContainsMesh { get; } = containsMesh;
    internal SourceFileData? Vtx { get; set; }
    internal SourceVvdFileData04? Vvd { get; set; }
    internal SourceMdlFileDataBase? Ani { get; set; }
    internal SourcePhyFileData? Phy { get; set; }
    internal SourceMdlFileData10? Texture { get; set; }
    internal Dictionary<int, SourceMdlFileDataBase> Groups { get; } = [];
    internal List<ModelDependency> Dependencies { get; } = [];
}

internal static partial class StudioReader
{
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

    // Caller owns the main stream. Each companion is opened at most once and released here.
    internal static StudioModel? Read(BinaryReader reader, int version, string path,
        Func<string, Stream?> open, CancellationToken token, string[]? vtxExtensions = null,
        bool resolveAnimationPath = false)
    {
        token.ThrowIfCancellationRequested();
        var model = ReadMain(reader, version, path);
        if (model == null) return null;
        ModelIntegrity.Validate(model);
        token.ThrowIfCancellationRequested();
        switch (model.Mdl)
        {
            case SourceMdlFileData06:
                break;
            case SourceMdlFileData10 gold:
                foreach (var (file, group) in GoldCompanions(path, gold))
                {
                    if (group == 0)
                        Companion(file, CompanionKind.Texture, r => model.Texture = ReadTexture(r, gold));
                    else
                        Companion(file, CompanionKind.Sequence, r => model.Groups[group] = ReadGroup(r, gold, group));
                }
                break;
            case SourceMdlFileData53 embedded:
                if (embedded.phyOffset > 0)
                    Embedded(embedded.phyOffset, CompanionKind.Physics,
                        () => model.Phy = ReadPhy(reader, embedded, checked(embedded.phyOffset + embedded.phySize)));
                if (model.ContainsMesh)
                {
                    Embedded(embedded.vtxOffset, CompanionKind.Vtx, () => model.Vtx = ReadVtx(reader, embedded));
                    Embedded(embedded.vvdOffset, CompanionKind.Vvd, () => model.Vvd = ReadVvd(reader, model));
                }
                break;
            default:
                Companion(Path.ChangeExtension(path, ".phy"), CompanionKind.Physics, r => model.Phy = ReadPhy(r, model.Mdl));
                if (model.ContainsMesh)
                {
                    var extensions = vtxExtensions ?? (version == 2531 ? LegacyVtxExtensions : VtxExtensions);
                    ModelDependency? selected = null;
                    foreach (string extension in extensions)
                    {
                        string candidate = Path.ChangeExtension(path, extension);
                        var result = TryRead(candidate, CompanionKind.Vtx, r => model.Vtx = ReadVtx(r, model.Mdl));
                        if (result.Missing) continue;
                        selected = result;
                        if (!result.TryNextVtx) break;
                    }
                    model.Dependencies.Add(selected ?? new(Path.ChangeExtension(path, extensions.Length == 1 ? extensions[0] : ".vtx"),
                        CompanionKind.Vtx, "No VTX file found.", true));
                    if (model.Mdl is SourceMdlFileData49 or SourceMdlFileData52)
                        Companion(Path.ChangeExtension(path, ".vvd"), CompanionKind.Vvd, r => model.Vvd = ReadVvd(r, model));
                }
                if (model.Mdl is SourceMdlFileData49 { animBlockCount: > 0 } or SourceMdlFileData52 { animBlockCount: > 0 })
                {
                    string ani = Path.ChangeExtension(path, ".ani");
                    if (resolveAnimationPath && model.Mdl is SourceMdlFileData49 source &&
                        source.theAnimBlockRelativePathFileName?.Replace('\\', '/') is string declared &&
                        declared.StartsWith("models/", StringComparison.OrdinalIgnoreCase) &&
                        declared.EndsWith(".ani", StringComparison.OrdinalIgnoreCase) && !declared.Split('/').Contains(".."))
                        ani = declared;
                    Companion(ani, CompanionKind.Animation, r => model.Ani = ReadAni(r, model.Mdl));
                }
                break;
        }
        token.ThrowIfCancellationRequested();
        return model;

        void Embedded(int offset, CompanionKind kind, Action read)
        {
            try
            {
                if (offset <= 0 || offset >= model.Mdl.fileSize) throw new InvalidDataException("Invalid embedded data offset.");
                reader.BaseStream.Position = offset;
                read();
            }
            catch (Exception ex) when (IsReadError(ex))
            {
                model.Dependencies.Add(new(path, kind, $"{kind}: {ex.Message}"));
            }
        }

        void Companion(string file, CompanionKind kind, Action<BinaryReader> read)
        {
            var result = TryRead(file, kind, read);
            if (kind != CompanionKind.Physics || !result.Missing) model.Dependencies.Add(result);
        }

        ModelDependency TryRead(string file, CompanionKind kind, Action<BinaryReader> read)
        {
            token.ThrowIfCancellationRequested();
            bool selectingVtx = kind == CompanionKind.Vtx && model.Mdl is SourceMdlFileData49;
            try
            {
                using var stream = open(file);
                if (stream == null) return new(file, kind, $"Missing model dependency: {file}", true);
                using var binary = new BinaryReader(stream, Encoding.ASCII, leaveOpen: true);
                if (selectingVtx)
                {
                    // Selection ends as soon as the checksum matches. A damaged body
                    // in the selected file must not silently switch to a different LOD set.
                    stream.Position = 16;
                    if (binary.ReadInt32() != model.Mdl.checksum)
                        return new(file, kind, "VTX checksum does not match this MDL.") { TryNextVtx = true };
                    selectingVtx = false;
                    stream.Position = 0;
                }
                read(binary);
                return new(file, kind);
            }
            catch (Exception ex) when (IsReadError(ex))
            {
                return new(file, kind, ex.Message) { TryNextVtx = selectingVtx };
            }
        }
    }

    internal static bool IsReadError(Exception error) => error is IOException or InvalidDataException or
        UnauthorizedAccessException or ArgumentException or IndexOutOfRangeException or OverflowException or
        InvalidOperationException or NullReferenceException or DivideByZeroException or FormatException;
}
