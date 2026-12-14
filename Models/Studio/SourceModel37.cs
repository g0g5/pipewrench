#nullable disable
using System;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel37 : SourceModel36
{
	private SourceMdlFileData37 theMdlFileData;

	internal override bool ContainsMesh => theMdlFileData.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true;

	private SourceVtxFileData06 theVtxFileData;

	public override bool HasMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData != null;

	public override bool HasLodMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData is { lodCount: > 1 };

	public override bool HasPhysicsMeshData => thePhyFileDataGeneric != null && thePhyFileDataGeneric.theSourcePhyCollisionDatas != null && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasProceduralBonesData => theMdlFileData != null && theMdlFileData.theProceduralBonesCommandIsUsed && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasBoneAnimationData => theMdlFileData.theAnimationDescs is { Count: > 0 };

	public override bool HasVertexAnimationData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theFlexDescs is { Count: > 0 };

	public SourceModel37(string mdlPathFileName, int mdlVersion)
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

	public new void WriteMeshSmdFile(string smdPathFileName, int lodIndex, SourceVtxModel06 aVtxModel, SourceMdlModel37 aModel, int bodyPartVertexIndexStart)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile37 smdFile = new SourceSmdFile37(theOutputFileTextWriter, theMdlFileData);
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
				SourceMdlAnimationDesc37 anAnimationDesc = theMdlFileData.theAnimationDescs[anAnimDescIndex];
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
				SourceMdlBodyPart37 aBodyPart = theMdlFileData.theBodyParts[aBodyPartIndex];
				if (aBodyPart.theFlexFrames == null || aBodyPart.theFlexFrames.Count <= 1)
				{
					continue;
				}
				string vtaFileName = SourceFileNamesModule.GetVtaFileName(Name, aBodyPartIndex);
				string vtaPathFileName = Path.Combine(modelOutputPath, vtaFileName);
				Render(vtaPathFileName, () =>
				{
					WriteVertexAnimationVtaFile37(aBodyPart);
				});
			}
		}
	}

	public override void WriteVrdFile(string vrdPathFileName)
	{
		Render(vrdPathFileName, WriteVrdFile);
	}

	protected override void ReadMdlFileHeader_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData37();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile37 mdlFile = new SourceMdlFile37(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader00("MDL File Header 00");
		mdlFile.ReadMdlHeader01("MDL File Header 01");
	}

	protected override void ReadMdlFile_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData37();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile37 mdlFile = new SourceMdlFile37(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader00("MDL File Header 00");
		mdlFile.ReadMdlHeader01("MDL File Header 01");
		mdlFile.ReadBones();
		mdlFile.ReadBoneControllers();
		mdlFile.ReadAttachments();
		mdlFile.ReadHitboxSets();
		mdlFile.ReadBoneDescs();
		mdlFile.ReadAnimGroups();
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
		mdlFile.ReadKeyValues();
		mdlFile.PostProcess();
		mdlFile.CreateFlexFrameList();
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
		SourceQcFile37 qcFile = new SourceQcFile37(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, thePhyFileDataGeneric, theVtxFileData, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteStaticPropCommand();
		qcFile.WriteBodyGroupCommand();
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
		qcFile.WriteKeyValues(theMdlFileData.theKeyValuesText, "$KeyValues");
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
		SourceSmdFile37 physicsMeshSmdFile = new SourceSmdFile37(theOutputFileTextWriter, theMdlFileData, thePhyFileDataGeneric);
		physicsMeshSmdFile.WriteHeaderComment();
		physicsMeshSmdFile.WriteHeaderSection();
		physicsMeshSmdFile.WriteNodesSection(-1);
		physicsMeshSmdFile.WriteSkeletonSection(-1);
		physicsMeshSmdFile.WriteTrianglesSectionForPhysics();
	}

	protected override void WriteVrdFile()
	{
		SourceVrdFile37 vrdFile = new SourceVrdFile37(theOutputFileTextWriter, theMdlFileData);
		vrdFile.WriteHeaderComment();
		vrdFile.WriteCommands();
	}

	protected override void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		SourceSmdFile37 smdFile = new SourceSmdFile37(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection(-1);
		smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc);
	}

	protected void WriteVertexAnimationVtaFile37(SourceMdlBodyPart37 bodyPart)
	{
		SourceVtaFile37 vertexAnimationVtaFile = new SourceVtaFile37(theOutputFileTextWriter, theMdlFileData, bodyPart);
		vertexAnimationVtaFile.WriteHeaderComment();
		vertexAnimationVtaFile.WriteHeaderSection();
		vertexAnimationVtaFile.WriteNodesSection();
		vertexAnimationVtaFile.WriteSkeletonSectionForVertexAnimation();
		vertexAnimationVtaFile.WriteVertexAnimationSection();
	}
}
