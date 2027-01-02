#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel52 : SourceModel49
{
	private SourceMdlFileData52 theMdlFileData;

	protected override void Bind(StudioModel model)
	{
		theMdlFileData = (SourceMdlFileData52)model.Mdl;
		theVtxFileData = (SourceVtxFileData07)model.Vtx;
		theVvdFileData49 = model.Vvd;
		Common.ProcessTexturePaths(theMdlFileData.theTexturePaths, theMdlFileData.theTextures, theMdlFileData.theModifiedTexturePaths, theMdlFileData.theModifiedTextureFileNames);
	}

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
