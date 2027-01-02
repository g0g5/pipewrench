namespace Pipewrench.Assets.Studio;

internal static partial class StudioReader
{
    private static SourceMdlFileData10 ReadTexture(BinaryReader reader, SourceMdlFileData10 main)
    {
        var data = new SourceMdlFileData10();
        var file = new SourceMdlFile10(reader, data);
        file.ReadMdlHeader();
        if (data.theID != "IDST" || data.version != 10 || !IsTextureFile(data))
            throw new InvalidDataException("Expected a GoldSrc texture-only MDL.");
        ModelIntegrity.Header(data, reader.BaseStream.Position);
        file.ReadTextures();
        file.ReadSkins();
        ModelIntegrity.GoldSkins(main, data);
        return data;
    }

    private static SourceMdlFileData10 ReadGroup(BinaryReader reader, SourceMdlFileData10 main, int group)
    {
        var data = new SourceMdlFileData10 { theBones = main.theBones, theSequences = main.theSequences };
        var file = new SourceMdlFile10(reader, data);
        file.ReadSequenceGroupMdlHeader();
        if (data.theID != "IDSQ" || data.version != 10 || data.fileSize < 76 || data.fileSize > data.theActualFileSize)
            throw new InvalidDataException("Expected a GoldSrc sequence group.");
        try
        {
            file.ReadAnimations(group);
            main.theSequenceGroupFileHeaders[group].theActualFileSize = data.theActualFileSize;
            return data;
        }
        catch
        {
            // Never publish a partially decoded group through the shared sequence table.
            foreach (var sequence in main.theSequences ?? [])
                if (sequence.groupIndex == group) sequence.theAnimations = null;
            throw;
        }
    }

    private static SourceFileData ReadVtx(BinaryReader reader, SourceMdlFileDataBase mdl)
    {
        static void Header(int lods, int parts, int count)
        {
            if (lods <= 0 || lods > SourceConstants.MAX_NUM_LODS || parts != count)
                throw new InvalidDataException("Invalid VTX LOD or body part count.");
        }

        if (mdl is SourceMdlFileData2531 legacy)
        {
            var data = new SourceVtxFileData107();
            var file = new SourceVtxFile107(reader, data);
            file.ReadSourceVtxHeader();
            Header(data.lodCount, data.bodyPartCount, legacy.bodyPartCount);
            file.ReadSourceVtxBodyParts();
            VtxIntegrity.Validate(data, legacy.theBodyParts);
            return data;
        }
        if (mdl is SourceMdlFileData31 or SourceMdlFileData32 or SourceMdlFileData36 or SourceMdlFileData37)
        {
            var data = new SourceVtxFileData06();
            var file = new SourceVtxFile06(reader, data);
            file.ReadSourceVtxHeader();
            var parts = mdl switch
            {
                SourceMdlFileData32 a => a.theBodyParts,
                SourceMdlFileData36 b => b.theBodyParts,
                SourceMdlFileData37 c => c.theBodyParts,
                _ => null
            };
            Header(data.lodCount, data.bodyPartCount,
                parts?.Count ?? ((SourceMdlFileData31)mdl).bodyPartCount);
            file.ReadSourceVtxBodyParts();
            file.ReadSourceVtxMaterialReplacementLists();
            if (parts != null) VtxIntegrity.Validate(data, parts);
            else VtxIntegrity.Validate(data, ((SourceMdlFileData31)mdl).theBodyParts);
            return data;
        }
        else
        {
            var parts = BodyParts(mdl);
            var data = new SourceVtxFileData07();
            var file = new SourceVtxFile07(reader, data, reader.BaseStream.Position);
            file.ReadSourceVtxHeader();
            if (mdl.version is >= 44 and <= 49)
            {
                if (data.version != 7) throw new InvalidDataException("Invalid VTX version.");
                if (data.bodyPartOffset < 36 || data.materialReplacementListOffset is < 0 or > 0 and < 36)
                    throw new InvalidDataException("Invalid VTX table offset.");
            }
            Header(data.lodCount, data.bodyPartCount, parts.Count);
            file.ReadSourceVtxBodyParts();
            file.ReadSourceVtxMaterialReplacementLists();
            VtxIntegrity.Validate(data, parts, mdl is SourceMdlFileData49 { version: <= 49 } source ? source : null);
            return data;
        }
    }

    internal static List<SourceMdlBodyPart> BodyParts(SourceMdlFileDataBase mdl) => mdl switch
    {
        SourceMdlFileData49 a => a.theBodyParts,
        SourceMdlFileData52 b => b.theBodyParts,
        SourceMdlFileData53 c => c.theBodyParts,
        _ => throw new InvalidDataException("Expected a Source MDL with VVD geometry.")
    };

    private static SourceVvdFileData04 ReadVvd(BinaryReader reader, StudioModel model)
    {
        long start = reader.BaseStream.Position;
        var data = new SourceVvdFileData04();
        var file = new SourceVvdFile04(reader, data, start);
        file.ReadSourceVvdHeader();
        if (model.Mdl is not SourceMdlFileData53) ModelIntegrity.VvdHeader(model, data, reader.BaseStream.Length - start);
        file.ReadVertexes(model.Mdl.version);
        if (model.Mdl is SourceMdlFileData49 && data.tangentDataOffset > 0) file.ReadTangents();
        file.ReadFixups();
        ModelIntegrity.Vertices(model.Mdl, data);
        if (model.Mdl is SourceMdlFileData49 && data.tangentDataOffset > 0) file.ReadExtraData();
        return data;
    }

    private static SourceMdlFileDataBase ReadAni(BinaryReader reader, SourceMdlFileDataBase mdl)
    {
        void Header(SourceMdlFileDataBase data, List<SourceMdlAnimBlock> blocks)
        {
            // SDK IDAG files normally leave the checksum zero. An IDST animation
            // companion must carry the checksum of its owning MDL.
            if (data.theID is not ("IDAG" or "IDST") || data.version != mdl.version ||
                (data.theID != "IDAG" || data.checksum != 0) && data.checksum != mdl.checksum || data.fileSize > data.theActualFileSize ||
                data.fileSize < reader.BaseStream.Position || blocks == null)
                throw new InvalidDataException("Invalid ANI header or checksum.");
            foreach (var block in blocks.Skip(1))
                if (block.dataStart < reader.BaseStream.Position || block.dataEnd < block.dataStart || block.dataEnd > data.fileSize)
                    throw new InvalidDataException("Animation block outside ANI.");
        }
        if (mdl is SourceMdlFileData49 source)
        {
            var data = new SourceMdlFileData49();
            var file = new SourceAniFile49(reader, data, source);
            file.ReadMdlHeader00("ANI File Header 00");
            file.ReadMdlHeader01("ANI File Header 01");
            if (source.version <= 49) Header(data, source.theAnimBlocks);
            try
            {
                file.ReadAnimationAniBlocks();
                return data;
            }
            catch
            {
                // The decoder fills the main descriptor tables in place. Roll back
                // only the external sections, keeping local channels and indices.
                foreach (var desc in source.theAnimationDescs ?? [])
                {
                    for (int i = 0; i < desc.theSectionsOfAnimations.Count; i++)
                    {
                        if ((desc.theSections?[i].animBlock ?? desc.animBlock) <= 0) continue;
                        desc.theSectionsOfAnimations[i].Clear();
                        desc.theSectionsOfFrameAnim[i] = new SourceAniFrameAnim49();
                    }
                    if (source.version == 44 || desc.animBlock <= 0) continue;
                    desc.theIkRules = null;
                    desc.theLocalHierarchies = null;
                }
                throw;
            }
        }
        else
        {
            var data = new SourceMdlFileData52();
            var file = new SourceAniFile52(reader, data, mdl);
            file.ReadMdlHeader00("ANI File Header 00");
            file.ReadMdlHeader01("ANI File Header 01");
            file.ReadAnimationAniBlocks();
            return data;
        }
    }

    private static SourcePhyFileData ReadPhy(BinaryReader reader, SourceMdlFileDataBase mdl, long end = 0)
    {
        var data = new SourcePhyFileData();
        var file = new SourcePhyFile(reader, data, end);
        file.ReadSourcePhyHeader();
        if (mdl.version is >= 44 and <= 49 && (data.size != 16 || data.solidCount < 0 || data.checksum != mdl.checksum))
            throw new InvalidDataException("Invalid PHY header or checksum.");
        if (data.solidCount > 0)
        {
            file.ReadSourceCollisionData();
            file.CalculateVertexNormals();
            file.ReadSourcePhysCollisionModels();
            file.ReadSourcePhyRagdollConstraintDescs();
            file.ReadSourcePhyCollisionRules();
            if (mdl is SourceMdlFileData49) file.ReadSourcePhyAnimatedFrictionSection();
            file.ReadSourcePhyEditParamsSection();
            file.ReadCollisionTextSection();
        }
        return data;
    }
}
