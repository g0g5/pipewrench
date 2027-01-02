// Reading order adapted from Crowbar's SourceModel classes. See README.md.
namespace Pipewrench.Assets.Studio;

internal static partial class StudioReader
{
    internal static int? ReadVersion(BinaryReader reader)
    {
        if (reader.BaseStream.Length < 8 || reader.ReadUInt32() != 0x54534449) return null; // IDST
        int version = reader.ReadInt32();
        reader.BaseStream.Position = 0;
        return version;
    }

    private static StudioModel? ReadMain(BinaryReader reader, int version, string path) => version switch
    {
        6 => Read06(reader),
        10 => Read10(reader, path),
        2531 => Read2531(reader),
        >= 27 and <= 31 => Read31(reader),
        32 => Read32(reader),
        35 or 36 => Read36(reader),
        37 => Read37(reader),
        >= 44 and <= 49 or >= 54 and <= 56 or 58 or 59 => Read49(reader),
        52 => Read52(reader),
        53 => Read53(reader),
        _ => null
    };

    private static StudioModel Read06(BinaryReader reader)
    {
        var data = new SourceMdlFileData06();
        var file = new SourceMdlFile06(reader, data);
        file.ReadMdlHeader();
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadSequences();
        file.ReadAnimations();
        file.ReadBodyParts();
        file.ReadTextures();
        file.ReadSkins();
        if (data.theSequences is { Count: > 0 }) file.GetBoneDataFromFirstSequenceFirstFrame();
        if (data.theBones != null) file.BuildBoneTransforms();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read10(BinaryReader reader, string path)
    {
        var data = new SourceMdlFileData10() { theFileName = Path.GetFileNameWithoutExtension(path) };
        var file = new SourceMdlFile10(reader, data);
        file.ReadMdlHeader();
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        ModelIntegrity.Parents(data.theBones, bone => bone.parentBoneIndex);
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxes();
        file.ReadSequences();
        file.ReadSequenceGroups();
        file.ReadTransitions();
        ModelIntegrity.Sequences(data);
        file.ReadAnimations(0);
        file.ReadBodyParts();
        file.ReadTextures();
        file.ReadSkins();
        if (data.theBones != null) file.BuildBoneTransforms();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read2531(BinaryReader reader)
    {
        var data = new SourceMdlFileData2531();
        var file = new SourceMdlFile2531(reader, data);
        file.ReadMdlHeader();
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        file.ReadSurfaceProp();
        file.ReadSequenceGroups();
        file.ReadSequences();
        file.ReadLocalAnimationDescs();
        file.ReadFlexDescs();
        file.ReadBodyParts();
        file.ReadFlexControllers();
        file.ReadFlexRules();
        file.ReadPoseParamDescs();
        file.ReadTextures();
        file.ReadTexturePaths();
        file.ReadSkins();
        file.ReadIncludeModels();
        file.CreateFlexFrameList();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read31(BinaryReader reader)
    {
        var data = new SourceMdlFileData31();
        var file = new SourceMdlFile31(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        if (data.version >= 27 && data.version <= 30)
        {
            file.ReadHitboxes_MDL27to30();
        }
        else
        {
            file.ReadHitboxSets();
        }
        file.ReadSequences();
        file.ReadSequenceGroups();
        file.ReadLocalAnimationDescs();
        file.ReadBodyParts();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read32(BinaryReader reader)
    {
        var data = new SourceMdlFileData32();
        var file = new SourceMdlFile32(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        file.ReadSequences();
        file.ReadSequenceGroups();
        file.ReadTransitions();
        file.ReadLocalAnimationDescs();
        file.ReadBodyParts();
        file.ReadFlexDescs();
        file.ReadFlexControllers();
        file.ReadFlexRules();
        file.ReadIkChains();
        file.ReadIkLocks();
        file.ReadMouths();
        file.ReadPoseParamDescs();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read36(BinaryReader reader)
    {
        var data = new SourceMdlFileData36();
        var file = new SourceMdlFile36(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        file.ReadSequences();
        file.ReadSequenceGroups();
        file.ReadTransitions();
        file.ReadLocalAnimationDescs();
        file.ReadBodyParts();
        file.ReadFlexDescs();
        file.ReadFlexControllers();
        file.ReadFlexRules();
        file.ReadIkChains();
        file.ReadIkLocks();
        file.ReadMouths();
        file.ReadPoseParamDescs();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        file.ReadKeyValues();
        file.PostProcess();
        file.CreateFlexFrameList();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read37(BinaryReader reader)
    {
        var data = new SourceMdlFileData37();
        var file = new SourceMdlFile37(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        file.ReadBoneDescs();
        file.ReadAnimGroups();
        file.ReadSequences();
        file.ReadSequenceGroups();
        file.ReadTransitions();
        file.ReadLocalAnimationDescs();
        file.ReadBodyParts();
        file.ReadFlexDescs();
        file.ReadFlexControllers();
        file.ReadFlexRules();
        file.ReadIkChains();
        file.ReadIkLocks();
        file.ReadMouths();
        file.ReadPoseParamDescs();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        file.ReadKeyValues();
        file.PostProcess();
        file.CreateFlexFrameList();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read49(BinaryReader reader)
    {
        var data = new SourceMdlFileData49();
        var file = new SourceMdlFile49(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        if (data.studioHeader2Offset > 0)
        {
            reader.BaseStream.Position = data.studioHeader2Offset;
            file.ReadMdlHeader02("MDL File Header 02");
        }
        file.ReadBones();
        if (data.version <= 49) ModelIntegrity.Parents(data.theBones, bone => bone.parentBoneIndex);
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        file.ReadBoneTableByName();
        if (data.localAnimationCount > 0)
        {
            file.ReadLocalAnimationDescs();
            file.ReadAnimationSections();
            file.ReadAnimationMdlBlocks();
        }
        file.ReadSequenceDescs();
        file.ReadLocalNodeNames();
        file.ReadLocalNodes();
        file.ReadFlexDescs();
        file.ReadBodyParts();
        file.ReadFlexControllers();
        file.ReadFlexRules();
        file.ReadIkChains();
        file.ReadIkLocks();
        file.ReadMouths();
        file.ReadPoseParamDescs();
        file.ReadModelGroups();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        file.ReadKeyValues();
        file.ReadBoneTransforms();
        file.ReadLinearBoneTable();
        file.ReadFlexControllerUis();
        file.ReadBodygroupPresets();
        file.PostProcess();
        file.CreateFlexFrameList();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read52(BinaryReader reader)
    {
        var data = new SourceMdlFileData52();
        var file = new SourceMdlFile52(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        if (data.studioHeader2Offset > 0)
        {
            file.ReadMdlHeader02("MDL File Header 02");
        }
        file.ReadMayaStrings();
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        if (data.localAnimationCount > 0)
        {
            file.ReadLocalAnimationDescs();
            file.ReadAnimationSections();
            file.ReadAnimationMdlBlocks();
        }
        file.ReadSequenceDescs();
        file.ReadLocalNodeNames();
        file.ReadLocalNodes();
        file.ReadFlexDescs();
        file.ReadBodyParts();
        file.ReadFlexControllers();
        file.ReadFlexRules();
        file.ReadIkChains();
        file.ReadIkLocks();
        file.ReadMouths();
        file.ReadPoseParamDescs();
        file.ReadModelGroups();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        file.ReadKeyValues();
        file.ReadBoneTransforms();
        file.ReadLinearBoneTable();
        file.ReadPerTriCollisionHeader();
        file.ReadFlexControllerUis();
        file.CreateFlexFrameList();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }

    private static StudioModel Read53(BinaryReader reader)
    {
        var data = new SourceMdlFileData53();
        var file = new SourceMdlFile53(reader, data);
        file.ReadMdlHeader00("MDL File Header 00");
        file.ReadMdlHeader01("MDL File Header 01");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadMayaStrings();
        file.ReadBones();
        file.ReadBoneControllers();
        file.ReadAttachments();
        file.ReadHitboxSets();
        file.ReadBoneTableByName();
        if (data.localAnimationCount > 0)
        {
            file.ReadLocalAnimationDescs();
            file.ReadAnimationSections();
            file.ReadAnimationMdlBlocks();
        }
        file.ReadSequenceDescs();
        file.ReadLocalNodeNames();
        file.ReadLocalNodes();
        file.ReadBodyParts();
        file.ReadIkChains();
        file.ReadPoseParamDescs();
        file.ReadModelGroups();
        file.ReadRui();
        file.ReadTexturePaths();
        file.ReadTextures();
        file.ReadSkinFamilies();
        file.ReadKeyValues();
        file.ReadBoneTransforms();
        file.ReadLinearBoneTable();
        file.ReadPerTriCollisionHeader();
        file.CreateFlexFrameList();
        return new(data, data.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true);
    }
}
