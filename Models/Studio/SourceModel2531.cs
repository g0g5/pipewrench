#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel2531 : SourceModel10
{
	public static int MAX_NUM_BONES_PER_VERT = 3;

	private SourceMdlFileData2531 theMdlFileData;

	internal override bool ContainsMesh => theMdlFileData.theBodyParts?.Any(part => part.theModels?.Any(model => model.meshCount > 0) == true) == true;

	private SourceVtxFileData107 theVtxFileData;

	public override bool HasMeshData => !theMdlFileDataGeneric.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData != null;

	public override bool HasLodMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData is { lodCount: > 1 };

	public override bool HasPhysicsMeshData => thePhyFileDataGeneric != null && thePhyFileDataGeneric.theSourcePhyCollisionDatas != null && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasBoneAnimationData => theMdlFileData.theSequences is { Count: > 0 } && theMdlFileData.theAnimationDescs is { Count: > 0 };

	public override bool HasVertexAnimationData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theFlexDescs is { Count: > 0 };

	public override bool HasTextureFileData => false;

	public SourceModel2531(string mdlPathFileName, int mdlVersion)
		: base(mdlPathFileName, mdlVersion)
	{
	}

	public override void WritePhysicsMeshSmdFile(string modelOutputPath)
	{
		thePhyFileDataGeneric.thePhysicsMeshSmdFileName = SourceFileNamesModule.CreatePhysicsSmdFileName(thePhyFileDataGeneric.thePhysicsMeshSmdFileName, theName);
		string physicsMeshPathFileName = Path.Combine(modelOutputPath, thePhyFileDataGeneric.thePhysicsMeshSmdFileName);
		Render(physicsMeshPathFileName, WritePhysicsMeshSmdFile);
	}

	public override void WriteReferenceMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 0, 0);
	}

	public override void WriteLodMeshFiles(string modelOutputPath)
	{
		WriteMeshSmdFiles(modelOutputPath, 1, checked(theVtxFileData.lodCount - 1));
	}

	public void WriteMeshSmdFile(string smdPathFileName, int lodIndex, SourceVtxModel107 aVtxModel, SourceMdlModel2531 aModel, int bodyPartVertexIndexStart)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile2531 smdFile = new SourceSmdFile2531(theOutputFileTextWriter, theMdlFileData);
			smdFile.WriteHeaderComment();
			smdFile.WriteHeaderSection();
			smdFile.WriteNodesSection();
			smdFile.WriteSkeletonSection();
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
				SourceMdlAnimationDesc2531 anAnimationDesc = theMdlFileData.theAnimationDescs[anAnimDescIndex];
				anAnimationDesc.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc.theSmdRelativePathFileName, Name, anAnimationDesc.theName);
				string smdPathFileName = Path.Combine(modelOutputPath, anAnimationDesc.theSmdRelativePathFileName);
				WriteBoneAnimationSmdFile(smdPathFileName, null, anAnimationDesc);
			}
		}
	}

	public override void WriteVertexAnimationVtaFiles(string modelOutputPath)
	{
		string vtaFileName = SourceFileNamesModule.GetVtaFileName(Name, 0);
		string vtaPathFileName = Path.Combine(modelOutputPath, vtaFileName);
		Render(vtaPathFileName, () =>
		{
			WriteVertexAnimationVtaFile(null);
		});
	}

	protected override void ReadMdlFileHeader_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData2531();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile2531 mdlFile = new SourceMdlFile2531(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader();
	}

	protected override void ReadMdlFile_Internal()
	{
		if (theMdlFileData == null)
		{
			theMdlFileData = new SourceMdlFileData2531();
			theMdlFileDataGeneric = theMdlFileData;
		}
		SourceMdlFile2531 mdlFile = new SourceMdlFile2531(theInputFileReader, theMdlFileData);
		mdlFile.ReadMdlHeader();
		mdlFile.ReadBones();
		mdlFile.ReadBoneControllers();
		mdlFile.ReadAttachments();
		mdlFile.ReadHitboxSets();
		mdlFile.ReadSurfaceProp();
		mdlFile.ReadSequenceGroups();
		mdlFile.ReadSequences();
		mdlFile.ReadLocalAnimationDescs();
		mdlFile.ReadFlexDescs();
		mdlFile.ReadBodyParts();
		mdlFile.ReadFlexControllers();
		mdlFile.ReadFlexRules();
		mdlFile.ReadPoseParamDescs();
		mdlFile.ReadTextures();
		mdlFile.ReadTexturePaths();
		mdlFile.ReadSkins();
		mdlFile.ReadIncludeModels();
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
		var data = new SourceVtxFileData107();
		SourceVtxFile107 vtxFile = new SourceVtxFile107(theInputFileReader, data);
		vtxFile.ReadSourceVtxHeader();
		if (data.lodCount <= 0 || data.lodCount > SourceConstants.MAX_NUM_LODS || data.bodyPartCount != theMdlFileData.bodyPartCount)
			throw new InvalidDataException("Invalid VTX LOD or body part count.");
		vtxFile.ReadSourceVtxBodyParts();
		VtxIntegrity.Validate(data, theMdlFileData.theBodyParts);
		theVtxFileData = data;
	}

	protected override void WriteQcFile()
	{
		SourceQcFile2531 qcFile = new SourceQcFile2531(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, theVtxFileData, thePhyFileDataGeneric, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteBodyGroupCommand();
		qcFile.WriteLodCommand();
		qcFile.WriteStaticPropCommand();
		qcFile.WriteIllumPositionCommand();
		qcFile.WriteEyePositionCommand();
		qcFile.WriteSurfacePropCommand();
		qcFile.WriteCdMaterialsCommand();
		qcFile.WriteTextureGroupCommand();
		qcFile.WriteAttachmentCommand();
		qcFile.WriteCBoxCommand();
		qcFile.WriteBBoxCommand();
		qcFile.WriteHBoxRelatedCommands();
		qcFile.WriteControllerCommand();
		qcFile.WriteSequenceCommands();
		qcFile.WriteIncludeModelCommands();
		qcFile.WriteCollisionModelOrCollisionJointsCommand();
		qcFile.WriteCollisionTextCommand();
	}

	protected override void WritePhysicsMeshSmdFile()
	{
		SourceSmdFile2531 physicsSmdFile = new SourceSmdFile2531(theOutputFileTextWriter, theMdlFileData, thePhyFileDataGeneric);
		physicsSmdFile.WriteHeaderComment();
		physicsSmdFile.WriteHeaderSection();
		physicsSmdFile.WriteNodesSection();
		physicsSmdFile.WriteSkeletonSection();
		physicsSmdFile.WriteTrianglesSectionForPhysics();
	}

	protected virtual void WriteMeshSmdFiles(string modelOutputPath, int lodStartIndex, int lodStopIndex)
	{
		int bodyPartVertexIndexStart = 0;
		checked
		{
			if (theVtxFileData.theVtxBodyParts != null && theMdlFileData.theBodyParts != null)
			{
				int num = theVtxFileData.theVtxBodyParts.Count - 1;
				for (int bodyPartIndex = 0; bodyPartIndex <= num; bodyPartIndex++)
				{
					SourceVtxBodyPart107 aBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
					if (aBodyPart.theVtxModels == null)
					{
						continue;
					}
					int num2 = aBodyPart.theVtxModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceVtxModel107 aVtxModel = aBodyPart.theVtxModels[modelIndex];
						if (aVtxModel.theVtxModelLods == null)
						{
							continue;
						}
						SourceMdlModel2531 aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
						if (aBodyModel.name[0] == '\0' && aVtxModel.theVtxModelLods[0].theVtxMeshes == null)
						{
							continue;
						}
						for (int lodIndex = lodStartIndex; lodIndex <= lodStopIndex && lodIndex < aVtxModel.theVtxModelLods.Count; lodIndex++)
						{
							string bodyModelName = new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name);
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

	protected override void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		SourceSmdFile2531 smdFile = new SourceSmdFile2531(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection();
		smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc);
	}

	protected override void WriteVertexAnimationVtaFile(SourceMdlBodyPart bodyPart)
	{
		SourceVtaFile2531 vertexAnimationVtaFile = new SourceVtaFile2531(theOutputFileTextWriter, theMdlFileData);
		vertexAnimationVtaFile.WriteHeaderComment();
		vertexAnimationVtaFile.WriteHeaderSection();
		vertexAnimationVtaFile.WriteNodesSection();
		vertexAnimationVtaFile.WriteSkeletonSectionForVertexAnimation();
		vertexAnimationVtaFile.WriteVertexAnimationSection();
	}
}
