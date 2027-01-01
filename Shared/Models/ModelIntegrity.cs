namespace Pipewrench.Assets.Studio;

internal static class ModelIntegrity
{
    internal static void Range(long start, long count, int stride, long size, int minimumStart = 1)
    {
        if (count < 0 || count > 0 && (start < minimumStart || start >= size || count > (size - start) / stride))
            throw new InvalidDataException($"Table outside model: {count} records of {stride} bytes at {start} (size {size}).");
    }

    internal static void Index(int index, int count, string table)
    {
        if (index < 0 || index >= count) throw new InvalidDataException($"Invalid {table} index {index} (count {count}).");
    }

    internal static void Header(SourceMdlFileDataBase mdl, long headerSize)
    {
        int size = mdl.fileSize;
        if (size <= 0 || size > mdl.theActualFileSize || (mdl.version is 10 or >= 44 and <= 49) && size < headerSize)
            throw new InvalidDataException("Invalid size in the MDL header.");
        switch (mdl)
        {
            case SourceMdlFileData10 m:
                Range(m.boneOffset, m.boneCount, 112, size);
                Range(m.boneControllerOffset, m.boneControllerCount, 24, size);
                Range(m.hitboxOffset, m.hitboxCount, 32, size);
                Range(m.sequenceOffset, m.sequenceCount, 176, size);
                Range(m.sequenceGroupOffset, m.sequenceGroupCount, 104, size);
                Range(m.textureOffset, m.textureCount, 80, size);
                Skins(m.skinOffset, m.skinReferenceCount, m.skinFamilyCount, size);
                Range(m.bodyPartOffset, m.bodyPartCount, 76, size);
                Range(m.attachmentOffset, m.attachmentCount, 88, size);
                Range(m.transitionOffset, m.transitionCount, Math.Max(1, m.transitionCount), size);
                break;
            case SourceMdlFileData49 { version: >= 44 and <= 49 } m:
                Range(m.boneOffset, m.boneCount, 216, size);
                Range(m.boneControllerOffset, m.boneControllerCount, 56, size);
                Range(m.hitboxSetOffset, m.hitboxSetCount, 12, size);
                Range(m.localAnimationOffset, m.localAnimationCount, 100, size);
                Range(m.localSequenceOffset, m.localSequenceCount, 212, size);
                Range(m.textureOffset, m.textureCount, 64, size);
                Range(m.texturePathOffset, m.texturePathCount, 4, size);
                Skins(m.skinFamilyOffset, m.skinReferenceCount, m.skinFamilyCount, size);
                Range(m.bodyPartOffset, m.bodyPartCount, 16, size);
                Range(m.localAttachmentOffset, m.localAttachmentCount, 92, size);
                Range(m.localNodeOffset, m.localNodeCount, Math.Max(1, m.localNodeCount), size);
                Range(m.localNodeNameOffset, m.localNodeCount, 4, size);
                Range(m.localPoseParameterOffset, m.localPoseParamaterCount, 20, size);
                Range(m.includeModelOffset, m.includeModelCount, 8, size);
                Range(m.animBlockOffset, m.animBlockCount, 8, size);
                Range(m.ikChainOffset, m.ikChainCount, 16, size);
                Range(m.localIkAutoPlayLockOffset, m.localIkAutoPlayLockCount, 32, size);
                Range(m.flexDescOffset, m.flexDescCount, 4, size);
                Range(m.flexControllerOffset, m.flexControllerCount, 20, size);
                Range(m.flexRuleOffset, m.flexRuleCount, 12, size);
                if (m.studioHeader2Offset != 0) Range(m.studioHeader2Offset, 1, 256, size);
                break;
        }
    }

    private static void Skins(int offset, int columns, int rows, int size)
    {
        if (columns < 0 || rows < 0) throw new InvalidDataException("Negative skin table dimensions.");
        Range(offset, (long)columns * rows, 2, size);
    }

    internal static void Parents<T>(List<T>? bones, Func<T, int> parent)
    {
        if (bones == null) return;
        for (int i = 0; i < bones.Count; i++)
            if (parent(bones[i]) < -1 || parent(bones[i]) >= i)
                throw new InvalidDataException($"Invalid parent of bone {i}.");
    }

    internal static void Sequences(SourceMdlFileData10 mdl)
    {
        foreach (var seq in mdl.theSequences ?? [])
        {
            Index(seq.groupIndex, mdl.sequenceGroupCount, "sequence group");
            if (seq.motiontype != 0) Index(seq.motionbone, mdl.boneCount, "motion bone");
            if (seq.frameCount <= 0 || seq.blendCount <= 0 || !double.IsFinite(seq.fps))
                throw new InvalidDataException("Invalid GoldSrc sequence.");
        }
    }

    internal static void Validate(StudioModel model)
    {
        switch (model.Mdl)
        {
            case SourceMdlFileData10 m:
                foreach (var controller in m.theBoneControllers ?? []) Index(controller.boneIndex, m.boneCount, "controller bone");
                foreach (var bone in m.theBones ?? [])
                    CheckBone(bone.position, bone.rotation, bone.positionScale, bone.rotationScale, bone.boneControllerIndex, m.boneControllerCount);
                foreach (var a in m.theAttachments ?? []) Index(a.boneIndex, m.boneCount, "attachment bone");
                foreach (var box in m.theHitboxes ?? []) Index(box.boneIndex, m.boneCount, "hitbox bone");
                foreach (var part in m.theBodyParts ?? [])
                {
                    Range(part.modelOffset, part.modelCount, 112, m.fileSize);
                    if (part.@base <= 0 || part.modelCount == 0) throw new InvalidDataException("Invalid body part.");
                    foreach (var body in part.theModels)
                    {
                        Range(body.meshOffset, body.meshCount, 20, m.fileSize);
                        Range(body.vertexOffset, body.vertexCount, 12, m.fileSize);
                        Range(body.vertexBoneInfoOffset, body.vertexCount, 1, m.fileSize);
                        Range(body.normalOffset, body.normalCount, 12, m.fileSize);
                        Range(body.normalBoneInfoOffset, body.normalCount, 1, m.fileSize);
                        foreach (var vertex in body.theVertexes ?? []) CheckVector(vertex, "position");
                        foreach (var normal in body.theNormals ?? []) CheckVector(normal, "normal");
                        foreach (var bone in body.theVertexBoneInfos ?? []) Index(bone, m.boneCount, "vertex bone");
                        foreach (var bone in body.theNormalBoneInfos ?? []) Index(bone, m.boneCount, "normal bone");
                        foreach (var mesh in body.theMeshes ?? [])
                        {
                            int faces = 0;
                            foreach (var strip in mesh.theStripsAndFans ?? [])
                            {
                                if (strip.theVertexInfos.Count < 3) throw new InvalidDataException("Incomplete GoldSrc strip.");
                                faces += strip.theVertexInfos.Count - 2;
                                foreach (var v in strip.theVertexInfos)
                                {
                                    Index(v.vertexIndex, body.vertexCount, "vertex");
                                    Index(v.normalIndex, body.normalCount, "normal");
                                }
                            }
                            if (faces == 0 || faces != mesh.faceCount) throw new InvalidDataException("Invalid GoldSrc triangle count.");
                        }
                    }
                }
                if (m.textureCount > 0) GoldSkins(m, m);
                break;
            case SourceMdlFileData49 { version: >= 44 and <= 49 } m:
                foreach (var bone in m.theBones ?? [])
                {
                    CheckBone(bone.position, bone.rotation, bone.positionScale, bone.rotationScale, bone.boneControllerIndex, m.boneControllerCount);
                    CheckQuaternion(bone.quat);
                    CheckQuaternion(bone.qAlignment);
                    CheckVector(bone.poseToBoneColumn0, "inverse bind transform");
                    CheckVector(bone.poseToBoneColumn1, "inverse bind transform");
                    CheckVector(bone.poseToBoneColumn2, "inverse bind transform");
                    CheckVector(bone.poseToBoneColumn3, "inverse bind transform");
                }
                foreach (var controller in m.theBoneControllers ?? [])
                    if (controller.boneIndex != -1) Index(controller.boneIndex, m.boneCount, "controller bone");
                foreach (var a in m.theAttachments ?? []) Index(a.localBoneIndex, m.boneCount, "attachment bone");
                foreach (var set in m.theHitboxSets ?? [])
                foreach (var box in set.theHitboxes ?? []) Index(box.boneIndex, m.boneCount, "hitbox bone");
                foreach (var skin in m.theSkinFamilies ?? [])
                foreach (var index in skin) Index(index, m.textureCount, "skin texture");
                foreach (var chain in m.theIkChains ?? [])
                foreach (var link in chain.theLinks ?? []) Index(link.boneIndex, m.boneCount, "IK link bone");
                foreach (var ikLock in m.theIkLocks ?? []) Index(ikLock.chainIndex, m.ikChainCount, "IK lock chain");
                foreach (var sequence in m.theSequenceDescs ?? [])
                {
                    if (sequence.blendCount != (long)sequence.groupSize[0] * sequence.groupSize[1] ||
                        sequence.blendCount != (sequence.theAnimDescIndexes?.Count ?? 0))
                        throw new InvalidDataException("Sequence blend grid does not match the animation count.");
                    foreach (int pose in sequence.paramIndex)
                        if (pose != -1) Index(pose, m.localPoseParamaterCount, "pose parameter");
                    const int StudioCyclePose = 0x0080;
                    if ((sequence.flags & StudioCyclePose) != 0)
                        Index(sequence.cyclePoseIndex, m.localPoseParamaterCount, "cycle pose parameter");
                    foreach (var ikLock in sequence.theIkLocks ?? []) Index(ikLock.chainIndex, m.ikChainCount, "sequence IK lock chain");
                    if (sequence.autoLayerCount != (sequence.theAutoLayers?.Count ?? 0))
                        throw new InvalidDataException("Incomplete sequence auto-layer table.");
                    foreach (var layer in sequence.theAutoLayers ?? [])
                    {
                        Index(layer.sequenceIndex, m.localSequenceCount, "auto-layer sequence");
                        if ((layer.flags & SourceMdlAutoLayer.STUDIO_AL_POSE) != 0)
                            Index(layer.poseIndex, m.localPoseParamaterCount, "auto-layer pose");
                    }
                    foreach (var index in sequence.theAnimDescIndexes ?? []) Index(index, m.localAnimationCount, "animation");
                }
                ValidateBodies(m.theBodyParts, m.skinReferenceCount);
                break;
        }
    }

    private static void CheckBone(SourceVector position, SourceVector rotation, SourceVector positionScale,
        SourceVector rotationScale, int[] controllers, int controllerCount)
    {
        CheckVector(position, "bone position");
        CheckVector(rotation, "bone rotation");
        CheckVector(positionScale, "bone position scale");
        CheckVector(rotationScale, "bone rotation scale");
        foreach (int controller in controllers)
            if (controller != -1) Index(controller, controllerCount, "bone controller");
    }

    private static void CheckQuaternion(SourceQuaternion q)
    {
        if (!double.IsFinite(q.x) || !double.IsFinite(q.y) || !double.IsFinite(q.z) || !double.IsFinite(q.w))
            throw new InvalidDataException("Non-finite bone quaternion.");
    }

    internal static void CheckVector(SourceVector vector, string field)
    {
        if (!double.IsFinite(vector.x) || !double.IsFinite(vector.y) || !double.IsFinite(vector.z))
            throw new InvalidDataException($"Non-finite {field}.");
    }

    internal static void GoldSkins(SourceMdlFileData10 mdl, SourceMdlFileData10 textures)
    {
        if (textures.skinReferenceCount <= 0 || textures.skinFamilyCount <= 0 ||
            textures.theSkinFamilies?.Count != textures.skinFamilyCount)
            throw new InvalidDataException("Missing GoldSrc skin families.");
        foreach (var skin in textures.theSkinFamilies)
        foreach (var index in skin) Index(index, textures.textureCount, "skin texture");
        foreach (var part in mdl.theBodyParts ?? [])
        foreach (var body in part.theModels ?? [])
        foreach (var mesh in body.theMeshes ?? []) Index(mesh.skinref, textures.skinReferenceCount, "skin reference");
    }

    private static void ValidateBodies(List<SourceMdlBodyPart>? parts, int skinCount)
    {
        foreach (var part in parts ?? [])
        {
            if (part.@base <= 0 || part.modelCount <= 0 || part.theModels?.Count != part.modelCount)
                throw new InvalidDataException("Invalid Source body part.");
            foreach (var body in part.theModels)
            {
                if (body.meshCount != (body.theMeshes?.Count ?? 0) || body.vertexCount < 0 || body.vertexOffset < 0)
                    throw new InvalidDataException("Invalid Source submodel.");
                foreach (var mesh in body.theMeshes ?? [])
                {
                    Index(mesh.materialIndex, skinCount, "skin reference");
                    if (mesh.vertexIndexStart < 0 || mesh.vertexCount <= 0 || mesh.vertexIndexStart > body.vertexCount - mesh.vertexCount)
                        throw new InvalidDataException("Mesh outside submodel vertex range.");
                }
            }
        }
    }

    internal static void VvdHeader(StudioModel model, SourceVvdFileData04 vvd, long size)
    {
        if (new string(vvd.id) != "IDSV" || vvd.version != 4 || vvd.lodCount <= 0 || vvd.lodCount > SourceConstants.MAX_NUM_LODS ||
            vvd.lodVertexCount[0] <= 0 || model.Vtx is SourceVtxFileData07 vtx && vtx.lodCount > vvd.lodCount)
            throw new InvalidDataException("Invalid VVD header.");
        if (vvd.checksum != model.Mdl.checksum) throw new InvalidDataException("VVD checksum does not match this MDL.");
        if (model.Mdl.version is not (>= 44 and <= 49)) return;
        const int stride = 48;
        if (vvd.vertexDataOffset < 64 || vvd.tangentDataOffset < vvd.vertexDataOffset + (long)vvd.lodVertexCount[0] * stride ||
            vvd.fixupCount > 0 && (vvd.fixupTableOffset < 64 || vvd.fixupTableOffset + (long)vvd.fixupCount * 12 > vvd.vertexDataOffset))
            throw new InvalidDataException("Invalid VVD table layout.");
        Range(vvd.fixupTableOffset, vvd.fixupCount, 12, size);
        Range(vvd.vertexDataOffset, vvd.lodVertexCount[0], stride, size);
        Range(vvd.tangentDataOffset, vvd.lodVertexCount[0], 16, size);
        for (int i = 1; i < vvd.lodCount; i++)
            if (vvd.lodVertexCount[i] < 0 || vvd.lodVertexCount[i] > vvd.lodVertexCount[i - 1])
                throw new InvalidDataException("Invalid VVD LOD vertex count.");
        Span<long> totals = stackalloc long[vvd.lodCount];
        totals.Clear();
        foreach (var part in StudioReader.BodyParts(model.Mdl))
        foreach (var body in part.theModels)
        {
            if (body.vertexOffset % stride != 0 || body.vertexOffset / stride > vvd.lodVertexCount[0] - body.vertexCount)
                throw new InvalidDataException("Submodel outside VVD vertex range.");
            foreach (var mesh in body.theMeshes ?? [])
            {
                var counts = mesh.vertexData.lodVertexCount;
                if (counts[0] != mesh.vertexCount) throw new InvalidDataException("Inconsistent mesh vertex count.");
                for (int i = 0; i < totals.Length; i++)
                {
                    if (counts[i] < 0 || i > 0 && counts[i] > counts[i - 1])
                        throw new InvalidDataException("Invalid mesh LOD vertex count.");
                    totals[i] += counts[i];
                }
            }
        }
        for (int i = 0; i < totals.Length; i++)
            if (totals[i] != vvd.lodVertexCount[i]) throw new InvalidDataException($"MDL/VVD vertex count mismatch at LOD {i}.");
    }

    internal static void Vertices(SourceMdlFileDataBase mdl, SourceVvdFileData04 vvd)
    {
        if (mdl is not SourceMdlFileData49 { version: >= 44 and <= 49 } source) return;
        int bones = source.boneCount;
        foreach (var vertex in vvd.theVertexes)
        {
            var weights = vertex.boneWeight;
            if (weights.boneCount == 0 || weights.boneCount > weights.bone.Length)
                throw new InvalidDataException("Invalid VVD bone count.");
            bool weighted = false;
            for (int i = 0; i < weights.boneCount; i++)
            {
                Index(weights.bone[i], bones, "VVD bone");
                if (!float.IsFinite(weights.weight[i]) || weights.weight[i] < 0)
                    throw new InvalidDataException("Invalid VVD weight.");
                weighted |= weights.weight[i] > 0;
            }
            if (!weighted) throw new InvalidDataException("VVD vertex has no positive bone weight.");
            if (!double.IsFinite(vertex.positionX + vertex.positionY + vertex.positionZ + vertex.normalX +
                vertex.normalY + vertex.normalZ + vertex.texCoordX + vertex.texCoordY))
                throw new InvalidDataException("Non-finite VVD vertex.");
        }
        foreach (var tangent in vvd.theTangents)
            if (!double.IsFinite(tangent.x) || !double.IsFinite(tangent.y) ||
                !double.IsFinite(tangent.z) || !double.IsFinite(tangent.w))
                throw new InvalidDataException("Non-finite VVD tangent.");
    }
}
