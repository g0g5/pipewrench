#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel52 : SourceModel49
{
	private SourceMdlFileData52 theAniFileData;

	private SourceMdlFileData52 theMdlFileData;

	internal override bool ContainsMesh => theMdlFileData.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true;

	private SourceVtxFileData07 theVtxFileData;

	private SourceVvdFileData04 theVvdFileData49;

	public override bool HasMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData != null;

	public override bool HasLodMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData is { lodCount: > 1 };

	public override bool HasPhysicsMeshData => thePhyFileDataGeneric != null && thePhyFileDataGeneric.theSourcePhyCollisionDatas != null && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasProceduralBonesData => theMdlFileData != null && theMdlFileData.theProceduralBonesCommandIsUsed && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasBoneAnimationData => theMdlFileData.theAnimationDescs is { Count: > 0 };

	public override bool HasVertexAnimationData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theFlexDescs is { Count: > 0 };

	public SourceModel52(string mdlPathFileName, int mdlVersion)
		: base(mdlPathFileName, mdlVersion)
	{
	}

	public override void WriteLodMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 1, checked(theVtxFileData.lodCount - 1));
	}

	public override void WriteBoneAnimationSmdFiles(string modelOutputPath)
	{
		checked
		{
			int num = theMdlFileData.theAnimationDescs.Count - 1;
			for (int anAnimDescIndex = 0; anAnimDescIndex <= num; anAnimDescIndex++)
			{
				SourceMdlAnimationDesc52 anAnimationDesc = theMdlFileData.theAnimationDescs[anAnimDescIndex];
				if (!animationDataAvailable && (anAnimationDesc.animBlock > 0 || anAnimationDesc.theSections?.Any(section => section.animBlock > 0) == true)) continue;
				anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, Name, anAnimationDesc.theName);
				string smdPathFileName = Path.Combine(modelOutputPath, anAnimationDesc.theSmdRelativePathFileName);
				WriteBoneAnimationSmdFile(smdPathFileName, null, anAnimationDesc);
			}
		}
	}

	public override void WriteVertexAnimationVtaFiles(string modelOutputPath)
	{
		checked
		{
			int num = theMdlFileData.theBodyParts.Count - 1;
			for (int aBodyPartIndex = 0; aBodyPartIndex <= num; aBodyPartIndex++)
			{
				SourceMdlBodyPart aBodyPart = theMdlFileData.theBodyParts[aBodyPartIndex];
				if (aBodyPart.theFlexFrames == null || aBodyPart.theFlexFrames.Count <= 1)
				{
					continue;
				}
				string vtaFileName = SourceFileNamesModule.GetVtaFileName(Name, aBodyPartIndex);
				string vtaPathFileName = Path.Combine(modelOutputPath, vtaFileName);
				WriteVertexAnimationVtaFile(vtaPathFileName, aBodyPart);
			}
		}
	}

	protected override void ReadAniFile_Internal()
	{
		if (theAniFileData == null)
		{
			theAniFileData = new SourceMdlFileData52();
			theAniFileDataGeneric = theAniFileData;
		}
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData52();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceAniFile52 aniFile = new SourceAniFile52(theInputFileReader, theAniFileData, theMdlFileData);
		aniFile.ReadMdlHeader00("ANI File Header 00");
		aniFile.ReadMdlHeader01("ANI File Header 01");
		aniFile.ReadAnimationAniBlocks();
	}

	protected override void ReadMdlFile_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData52();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile52 mdlFile = new SourceMdlFile52(theInputFileReader, theMdlFileData);
		theMdlFileData.theSectionFrameCount = 0;
		theMdlFileData.theModelCommandIsUsed = false;
		theMdlFileData.theProceduralBonesCommandIsUsed = false;
		mdlFile.ReadMdlHeader00("MDL File Header 00");
		mdlFile.ReadMdlHeader01("MDL File Header 01");
		if (theMdlFileData.studioHeader2Offset > 0)
		{
			mdlFile.ReadMdlHeader02("MDL File Header 02");
		}
		mdlFile.ReadMayaStrings();
		mdlFile.ReadBones();
		mdlFile.ReadBoneControllers();
		mdlFile.ReadAttachments();
		mdlFile.ReadHitboxSets();
		if (theMdlFileData.localAnimationCount > 0)
		{
			mdlFile.ReadLocalAnimationDescs();
			mdlFile.ReadAnimationSections();
			mdlFile.ReadAnimationMdlBlocks();
		}
		mdlFile.ReadSequenceDescs();
		mdlFile.ReadLocalNodeNames();
		mdlFile.ReadLocalNodes();
		mdlFile.ReadFlexDescs();
		mdlFile.ReadBodyParts();
		mdlFile.ReadFlexControllers();
		mdlFile.ReadFlexRules();
		mdlFile.ReadIkChains();
		mdlFile.ReadIkLocks();
		mdlFile.ReadMouths();
		mdlFile.ReadPoseParamDescs();
		mdlFile.ReadModelGroups();
		mdlFile.ReadTexturePaths();
		mdlFile.ReadTextures();
		mdlFile.ReadSkinFamilies();
		mdlFile.ReadKeyValues();
		mdlFile.ReadBoneTransforms();
		mdlFile.ReadLinearBoneTable();
		mdlFile.ReadPerTriCollisionHeader();
		mdlFile.ReadFlexControllerUis();
		mdlFile.CreateFlexFrameList();
		Common.ProcessTexturePaths(theMdlFileData.theTexturePaths, theMdlFileData.theTextures, theMdlFileData.theModifiedTexturePaths, theMdlFileData.theModifiedTextureFileNames);
	}

	protected override void ReadPhyFile_Internal()
	{
		if (thePhyFileDataGeneric == null)
		{
			thePhyFileDataGeneric = new SourcePhyFileData();
		}
		SourcePhyFile phyFile = new SourcePhyFile(theInputFileReader, thePhyFileDataGeneric, 0L);
		phyFile.ReadSourcePhyHeader();
		if (thePhyFileDataGeneric.solidCount > 0)
		{
			phyFile.ReadSourceCollisionData();
			phyFile.CalculateVertexNormals();
			phyFile.ReadSourcePhysCollisionModels();
			phyFile.ReadSourcePhyRagdollConstraintDescs();
			phyFile.ReadSourcePhyCollisionRules();
			phyFile.ReadSourcePhyEditParamsSection();
			phyFile.ReadCollisionTextSection();
		}
	}

	protected override void ReadVtxFile_Internal()
	{
		var data = new SourceVtxFileData07();
		SourceVtxFile07 vtxFile = new SourceVtxFile07(theInputFileReader, data, 0L);
		vtxFile.ReadSourceVtxHeader();
		if (data.lodCount <= 0 || data.lodCount > SourceConstants.MAX_NUM_LODS || data.bodyPartCount != theMdlFileData.bodyPartCount)
			throw new InvalidDataException("Invalid VTX LOD or body part count.");
		if (data.lodCount > 0)
		{
			vtxFile.ReadSourceVtxBodyParts();
		}
		vtxFile.ReadSourceVtxMaterialReplacementLists();
		VtxIntegrity.Validate(data, theMdlFileData.theBodyParts);
		theVtxFileData = data;
	}

	protected override void ReadVvdFile_Internal()
	{
		if (theVvdFileData49 == null)
		{
			theVvdFileData49 = new SourceVvdFileData04();
		}
		SourceVvdFile04 vvdFile = new SourceVvdFile04(theInputFileReader, theVvdFileData49, 0L);
		vvdFile.ReadSourceVvdHeader();
		if (new string(theVvdFileData49.id) != "IDSV" || theVvdFileData49.version != 4 || theVvdFileData49.lodCount <= 0 || theVvdFileData49.lodCount > SourceConstants.MAX_NUM_LODS || theVvdFileData49.lodVertexCount[0] <= 0)
			throw new InvalidDataException("Invalid VVD header.");
		if (theVvdFileData49.checksum != theMdlFileData.checksum)
			throw new InvalidDataException("VVD checksum does not match this MDL.");
		vvdFile.ReadVertexes();
		vvdFile.ReadFixups();
	}

	protected override void WriteQcFile()
	{
		SourceQcFile52 qcFile = new SourceQcFile52(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, theVtxFileData, thePhyFileDataGeneric, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteStaticPropCommand();
		qcFile.WriteConstDirectionalLightCommand();
		qcFile.WriteFadeDistanceCommand();
		qcFile.WriteBodyGroupCommand();
		qcFile.WriteGroup("lod", qcFile.WriteGroupLod, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteSurfacePropCommand();
		qcFile.WriteJointSurfacePropCommand();
		qcFile.WriteContentsCommand();
		qcFile.WriteJointContentsCommand();
		qcFile.WriteIllumPositionCommand();
		qcFile.WriteEyePositionCommand();
		qcFile.WriteMaxEyeDeflectionCommand();
		qcFile.WriteNoForcedFadeCommand();
		qcFile.WriteForcePhonemeCrossfadeCommand();
		qcFile.WriteAmbientBoostCommand();
		qcFile.WriteOpaqueCommand();
		qcFile.WriteObsoleteCommand();
		qcFile.WriteCastTextureShadowsCommand();
		qcFile.WriteDoNotCastShadowsCommand();
		qcFile.WriteCdMaterialsCommand();
		qcFile.WriteTextureGroupCommand();
		if (StudioDefaults.DecompileDebugInfoFilesIsChecked)
		{
			qcFile.WriteTextureFileNameComments();
		}
		qcFile.WriteAttachmentCommand();
		qcFile.WriteGroup("box", qcFile.WriteGroupBox, includeLineIsCommented: true, includeLineIsIndented: false);
		qcFile.WriteControllerCommand();
		qcFile.WriteScreenAlignCommand();
		qcFile.WriteGroup("bone", qcFile.WriteGroupBone, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteGroup("animation", qcFile.WriteGroupAnimation, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteGroup("collision", qcFile.WriteGroupCollision, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteKeyValues(theMdlFileData.theKeyValuesText, "$KeyValues");
	}

	protected override void ReadMdlFileHeader_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData52();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile52 mdlFile = new SourceMdlFile52(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader00("MDL File Header 00");
		mdlFile.ReadMdlHeader01("MDL File Header 01");
		if (theMdlFileData.studioHeader2Offset > 0)
		{
			mdlFile.ReadMdlHeader02("MDL File Header 02");
		}
	}

	protected override void WriteMeshSmdFiles(string modelOutputPath, int lodStartIndex, int lodStopIndex)
	{
		int bodyPartVertexIndexStart = 0;
		checked
		{
			if (theVtxFileData.theVtxBodyParts != null && theMdlFileData.theBodyParts != null)
			{
				int num = theVtxFileData.theVtxBodyParts.Count - 1;
				for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
				{
					SourceVtxBodyPart07 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
					if (aBodyPart.theVtxModels == null)
					{
						continue;
					}
					int num2 = aBodyPart.theVtxModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceVtxModel07 aVtxModel = aBodyPart.theVtxModels[modelIndex];
						if (aVtxModel.theVtxModelLods == null)
						{
							continue;
						}
						SourceMdlModel aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
						if (aBodyModel.name[0] == '\0' && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
						{
							continue;
						}
						for (int lodIndex = lodStartIndex; lodIndex <= lodStopIndex && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
						{
							string smdFileName = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[lodIndex], bodyPartIndex, modelIndex, lodIndex, theName, new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name));
							string smdPathFileName = Path.Combine(modelOutputPath, smdFileName);
							WriteMeshSmdFile(smdPathFileName, lodIndex, aVtxModel, aBodyModel, bodyPartVertexIndexStart);
						}
						bodyPartVertexIndexStart += aBodyModel.vertexCount;
					}
				}
			}
		}
	}

	protected override void WriteMeshSmdFile(int lodIndex, SourceVtxModel07 aVtxModel, SourceMdlModel aModel, int bodyPartVertexIndexStart)
	{
		SourceSmdFile52 smdFile = new SourceSmdFile52(theOutputFileTextWriter, theMdlFileData, theVvdFileData49);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection(lodIndex);
		smdFile.WriteSkeletonSection(lodIndex);
		smdFile.WriteTrianglesSection(aVtxModel, lodIndex, aModel, bodyPartVertexIndexStart);
	}

	protected override void WritePhysicsMeshSmdFile()
	{
		SourceSmdFile52 physicsMeshSmdFile = new SourceSmdFile52(theOutputFileTextWriter, theMdlFileData, thePhyFileDataGeneric);
		physicsMeshSmdFile.WriteHeaderComment();
		physicsMeshSmdFile.WriteHeaderSection();
		physicsMeshSmdFile.WriteNodesSection(-1);
		physicsMeshSmdFile.WriteSkeletonSection(-1);
		physicsMeshSmdFile.WriteTrianglesSectionForPhysics();
	}

	protected override void WriteVrdFile()
	{
		SourceVrdFile52 vrdFile = new SourceVrdFile52(theOutputFileTextWriter, theMdlFileData);
		vrdFile.WriteHeaderComment();
		vrdFile.WriteCommands();
	}

	protected override void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		SourceSmdFile52 smdFile = new SourceSmdFile52(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection(-2);
		if (theMdlFileData.theFirstAnimationDesc != null && theMdlFileData.theFirstAnimationDescFrameLines.Count == 0)
		{
			smdFile.CalculateFirstAnimDescFrameLinesForSubtract();
		}
		smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc);
	}

	protected override void WriteVertexAnimationVtaFile(SourceMdlBodyPart bodyPart)
	{
		SourceVtaFile52 vertexAnimationVtaFile = new SourceVtaFile52(theOutputFileTextWriter, theMdlFileData, theVvdFileData49);
		vertexAnimationVtaFile.WriteHeaderComment();
		vertexAnimationVtaFile.WriteHeaderSection();
		vertexAnimationVtaFile.WriteNodesSection();
		vertexAnimationVtaFile.WriteSkeletonSectionForVertexAnimation();
		vertexAnimationVtaFile.WriteVertexAnimationSection();
	}
}
