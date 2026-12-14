#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel32 : SourceModel31
{
	private SourceMdlFileData32 theMdlFileData;

	internal override bool ContainsMesh => theMdlFileData.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true;

	private SourceVtxFileData06 theVtxFileData;

	public override bool HasMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData != null;

	public override bool HasLodMeshData => false;

	public override bool HasPhysicsMeshData => thePhyFileDataGeneric != null && thePhyFileDataGeneric.theSourcePhyCollisionDatas != null && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasProceduralBonesData => false;

	public override bool HasBoneAnimationData => theMdlFileData.theAnimationDescs is { Count: > 0 };

	public override bool HasVertexAnimationData => false;

	public SourceModel32(string mdlPathFileName, int mdlVersion)
		: base(mdlPathFileName, mdlVersion)
	{
	}

	public override void WriteReferenceMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 0, 0);
	}

	public override void WriteLodMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 1, checked(theVtxFileData.lodCount - 1));
	}

	public void WriteMeshSmdFile(string smdPathFileName, int lodIndex, SourceVtxModel06 aVtxModel, SourceMdlModel37 aModel, int bodyPartVertexIndexStart)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile32 smdFile = new SourceSmdFile32(theOutputFileTextWriter, theMdlFileData);
			smdFile.WriteHeaderComment();
			smdFile.WriteHeaderSection();
			smdFile.WriteNodesSection(lodIndex);
			smdFile.WriteSkeletonSection(lodIndex);
			smdFile.WriteTrianglesSection(lodIndex, aVtxModel, aModel, bodyPartVertexIndexStart);
		});
	}

	public override void WriteBoneAnimationSmdFiles(string modelOutputPath)
	{
		checked
		{
			int num = theMdlFileData.theAnimationDescs.Count - 1;
			for (int anAnimDescIndex = 0; anAnimDescIndex <= num; anAnimDescIndex++)
			{
				SourceMdlAnimationDesc32 anAnimationDesc = theMdlFileData.theAnimationDescs[anAnimDescIndex];
				anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, Name, anAnimationDesc.theName);
				string smdPathFileName = Path.Combine(modelOutputPath, anAnimationDesc.theSmdRelativePathFileName);
				WriteBoneAnimationSmdFile(smdPathFileName, null, anAnimationDesc);
			}
		}
	}

	protected override void ReadMdlFileHeader_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData32();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile32 mdlFile = new SourceMdlFile32(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader00("MDL File Header 00");
		mdlFile.ReadMdlHeader01("MDL File Header 01");
	}

	protected override void ReadMdlFile_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData32();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile32 mdlFile = new SourceMdlFile32(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader00("MDL File Header 00");
		mdlFile.ReadMdlHeader01("MDL File Header 01");
		mdlFile.ReadBones();
		mdlFile.ReadBoneControllers();
		mdlFile.ReadAttachments();
		mdlFile.ReadHitboxSets();
		mdlFile.ReadSequences();
		mdlFile.ReadSequenceGroups();
		mdlFile.ReadTransitions();
		mdlFile.ReadLocalAnimationDescs();
		mdlFile.ReadBodyParts();
		mdlFile.ReadFlexDescs();
		mdlFile.ReadFlexControllers();
		mdlFile.ReadFlexRules();
		mdlFile.ReadIkChains();
		mdlFile.ReadIkLocks();
		mdlFile.ReadMouths();
		mdlFile.ReadPoseParamDescs();
		mdlFile.ReadTexturePaths();
		mdlFile.ReadTextures();
		mdlFile.ReadSkinFamilies();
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
		var data = new SourceVtxFileData06();
		SourceVtxFile06 vtxFile = new SourceVtxFile06(theInputFileReader, data);
		vtxFile.ReadSourceVtxHeader();
		if (data.lodCount <= 0 || data.lodCount > SourceConstants.MAX_NUM_LODS || data.bodyPartCount != theMdlFileData.bodyPartCount)
			throw new InvalidDataException("Invalid VTX LOD or body part count.");
		vtxFile.ReadSourceVtxBodyParts();
		vtxFile.ReadSourceVtxMaterialReplacementLists();
		VtxIntegrity.Validate(data, theMdlFileData.theBodyParts);
		theVtxFileData = data;
	}

	protected override void WriteQcFile()
	{
		SourceQcFile32 qcFile = new SourceQcFile32(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, thePhyFileDataGeneric, theVtxFileData, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteStaticPropCommand();
		if (theMdlFileData.theModelCommandIsUsed)
		{
			qcFile.WriteModelCommand();
			qcFile.WriteBodyGroupCommand(1);
		}
		else
		{
			qcFile.WriteBodyGroupCommand(0);
		}
		qcFile.WriteGroup("lod", qcFile.WriteGroupLod, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteSurfacePropCommand();
		qcFile.WriteJointSurfacePropCommand();
		qcFile.WriteContentsCommand();
		qcFile.WriteJointContentsCommand();
		qcFile.WriteIllumPositionCommand();
		qcFile.WriteEyePositionCommand();
		qcFile.WriteNoForcedFadeCommand();
		qcFile.WriteForcePhonemeCrossfadeCommand();
		qcFile.WriteAmbientBoostCommand();
		qcFile.WriteOpaqueCommand();
		qcFile.WriteObsoleteCommand();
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
					SourceVtxBodyPart06 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
					if (aBodyPart.theVtxModels == null)
					{
						continue;
					}
					int num2 = aBodyPart.theVtxModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceVtxModel06 aVtxModel = aBodyPart.theVtxModels[modelIndex];
						if (aVtxModel.theVtxModelLods == null)
						{
							continue;
						}
						SourceMdlModel37 aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
						if (aBodyModel.name[0] == '\0' && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
						{
							continue;
						}
						for (int lodIndex = lodStartIndex; lodIndex <= lodStopIndex && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
						{
							string bodyModelName = theMdlFileData.theSequenceGroups[0].theFileName;
							if (string.IsNullOrEmpty(bodyModelName) || FileManager.FilePathHasInvalidChars(bodyModelName))
							{
								bodyModelName = new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name);
							}
							aBodyModel.theSmdFileNames[lodIndex] = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[lodIndex], bodyPartIndex, modelIndex, lodIndex, theName, bodyModelName);
							string smdPathFileName = Path.Combine(modelOutputPath, aBodyModel.theSmdFileNames[lodIndex]);
							WriteMeshSmdFile(smdPathFileName, lodIndex, aVtxModel, aBodyModel, bodyPartVertexIndexStart);
						}
						bodyPartVertexIndexStart += aBodyModel.vertexCount;
					}
				}
			}
		}
	}

	protected override void WritePhysicsMeshSmdFile()
	{
		SourceSmdFile32 physicsMeshSmdFile = new SourceSmdFile32(theOutputFileTextWriter, theMdlFileData, thePhyFileDataGeneric);
		physicsMeshSmdFile.WriteHeaderComment();
		physicsMeshSmdFile.WriteHeaderSection();
		physicsMeshSmdFile.WriteNodesSection(-1);
		physicsMeshSmdFile.WriteSkeletonSection(-1);
		physicsMeshSmdFile.WriteTrianglesSectionForPhysics();
	}

	protected override void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		SourceSmdFile32 smdFile = new SourceSmdFile32(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection(-1);
		smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc);
	}
}
