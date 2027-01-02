#nullable disable
using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.VisualBasic.CompilerServices;

namespace Pipewrench.Assets.Studio;

internal class SourceModel49 : SourceModel37
{
	private SourceMdlFileData49 theMdlFileData;

	protected override void Bind(StudioModel model)
	{
		theMdlFileData = (SourceMdlFileData49)model.Mdl;
		theVtxFileData = (SourceVtxFileData07)model.Vtx;
		theVvdFileData49 = model.Vvd;
		Common.ProcessTexturePaths(theMdlFileData.theTexturePaths, theMdlFileData.theTextures, theMdlFileData.theModifiedTexturePaths, theMdlFileData.theModifiedTextureFileNames);
	}

	private SourceVtxFileData07 theVtxFileData;

	private SourceVvdFileData04 theVvdFileData49;

	private int theExtraUvChannelIndex;

	public override bool HasMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData != null;

	public override bool HasLodMeshData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 } && theVtxFileData is { lodCount: > 1 };

	public override bool HasPhysicsMeshData => thePhyFileDataGeneric != null && thePhyFileDataGeneric.theSourcePhyCollisionDatas != null && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasProceduralBonesData => theMdlFileData != null && theMdlFileData.theProceduralBonesCommandIsUsed && !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theBones is { Count: > 0 };

	public override bool HasBoneAnimationData => theMdlFileData.theAnimationDescs is { Count: > 0 };

	public override bool HasVertexAnimationData => !theMdlFileData.theMdlFileOnlyHasAnimations && theMdlFileData.theFlexDescs is { Count: > 0 };

	public SourceModel49(string mdlPathFileName, int mdlVersion)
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

	public override void WriteBoneAnimationSmdFiles(string modelOutputPath)
	{
		if (theMdlFileData.theCorrectiveAnimationDescs != null)
		{
			foreach (SourceMdlAnimationDesc49 anAnimationDesc in theMdlFileData.theCorrectiveAnimationDescs)
			{
				if (!animationDataAvailable && (anAnimationDesc.animBlock > 0 || anAnimationDesc.theSections?.Any(section => section.animBlock > 0) == true)) continue;
				string smdPathFileName = Path.Combine(modelOutputPath, SourceFileNamesModule.CreateCorrectiveAnimationSmdRelativePathFileName(anAnimationDesc.theName, Name));
				WriteCorrectiveAnimationSmdFile(smdPathFileName, null, anAnimationDesc);
			}
		}
		foreach (SourceMdlAnimationDesc49 anAnimationDesc2 in theMdlFileData.theAnimationDescs)
		{
			if (!animationDataAvailable && (anAnimationDesc2.animBlock > 0 || anAnimationDesc2.theSections?.Any(section => section.animBlock > 0) == true)) continue;
			anAnimationDesc2.theSmdRelativePathFileName = SourceFileNamesModule.CreateAnimationSmdRelativePathFileName(anAnimationDesc2.theSmdRelativePathFileName, Name, anAnimationDesc2.theName);
			string smdPathFileName = Path.Combine(modelOutputPath, anAnimationDesc2.theSmdRelativePathFileName);
			WriteBoneAnimationSmdFile(smdPathFileName, null, anAnimationDesc2);
		}
	}

	public override void WriteVrdFile(string vrdPathFileName)
	{
		Render(vrdPathFileName, WriteVrdFile);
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
		SourceQcFile49 qcFile = new SourceQcFile49(theOutputFileTextWriter, theQcPathFileName, theMdlFileData, theVtxFileData, thePhyFileDataGeneric, theName);
		qcFile.WriteHeaderComment();
		qcFile.WriteModelNameCommand();
		qcFile.WriteUpAxisCommand();
		qcFile.WriteStaticPropCommand();
		qcFile.WriteConstantDirectionalLightCommand();
		qcFile.WriteBodyGroupCommand();
		qcFile.WriteBodyGroupPresetCommand();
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
		SetUpCorrectiveSubtractAnimationBlocks();
		qcFile.WriteGroup("animation", qcFile.WriteGroupAnimation, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteGroup("collision", qcFile.WriteGroupCollision, includeLineIsCommented: false, includeLineIsIndented: false);
		qcFile.WriteKeyValues(commandOrOptionText: (!StudioDefaults.DecompileQcUseMixedCaseForKeywordsIsChecked) ? "$keyvalues" : "$KeyValues", keyValuesText: theMdlFileData.theKeyValuesText);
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
					SourceVtxBodyPart07 aVtxBodyPart = theVtxFileData.theVtxBodyParts[bodyPartIndex];
					if (aVtxBodyPart.theVtxModels == null)
					{
						continue;
					}
					int num2 = aVtxBodyPart.theVtxModels.Count - 1;
					for (int modelIndex = 0; modelIndex <= num2; modelIndex++)
					{
						SourceVtxModel07 aVtxBodyModel = aVtxBodyPart.theVtxModels[modelIndex];
						if (aVtxBodyModel.theVtxModelLods == null)
						{
							continue;
						}
						SourceMdlModel aBodyModel = theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex];
						if (aBodyModel.name[0] == '\0' && aVtxBodyModel.theVtxModelLods[0].theVtxMeshes == null)
						{
							continue;
						}
						for (int lodIndex = lodStartIndex; lodIndex <= lodStopIndex && lodIndex < aVtxBodyModel.theVtxModelLods.Count; lodIndex++)
						{
							int extraUvChannelCount = ((lodIndex == 0 && theVvdFileData49.theExtraDatas is { Count: > 0 }) ? theVvdFileData49.theExtraDatas.Count : 0);
							int num3 = extraUvChannelCount - 1;
							for (int extraUvChannelIndex = -1; extraUvChannelIndex <= num3; extraUvChannelIndex++)
							{
								string smdFileName = SourceFileNamesModule.CreateBodyGroupSmdFileName(aBodyModel.theSmdFileNames[lodIndex], bodyPartIndex, modelIndex, lodIndex, theName, new string(theMdlFileData.theBodyParts[bodyPartIndex].theModels[modelIndex].name), extraUvChannelIndex);
								string smdPathFileName = Path.Combine(modelOutputPath, smdFileName);
								theExtraUvChannelIndex = extraUvChannelIndex;
								WriteMeshSmdFile(smdPathFileName, lodIndex, aVtxBodyModel, aBodyModel, bodyPartVertexIndexStart);
							}
						}
						bodyPartVertexIndexStart += aBodyModel.vertexCount;
					}
				}
			}
		}
	}

	protected override void WriteMeshSmdFile(int lodIndex, SourceVtxModel07 aVtxModel, SourceMdlModel aModel, int bodyPartVertexIndexStart)
	{
		SourceSmdFile49 smdFile = new SourceSmdFile49(theOutputFileTextWriter, theMdlFileData, theVvdFileData49);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection();
		smdFile.WriteSkeletonSection(lodIndex);
		smdFile.WriteTrianglesSection(aVtxModel, lodIndex, aModel, bodyPartVertexIndexStart, theExtraUvChannelIndex);
	}

	protected override void WritePhysicsMeshSmdFile()
	{
		SourceSmdFile49 physicsMeshSmdFile = new SourceSmdFile49(theOutputFileTextWriter, theMdlFileData, thePhyFileDataGeneric);
		physicsMeshSmdFile.WriteHeaderComment();
		physicsMeshSmdFile.WriteHeaderSection();
		physicsMeshSmdFile.WriteNodesSection();
		physicsMeshSmdFile.WriteSkeletonSection(-1);
		physicsMeshSmdFile.WriteTrianglesSectionForPhysics();
	}

	protected override void WriteVrdFile()
	{
		SourceVrdFile49 vrdFile = new SourceVrdFile49(theOutputFileTextWriter, theMdlFileData);
		vrdFile.WriteHeaderComment();
		vrdFile.WriteCommands();
	}

	protected override void WriteBoneAnimationSmdFile(SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		SourceSmdFile49 smdFile = new SourceSmdFile49(theOutputFileTextWriter, theMdlFileData);
		smdFile.WriteHeaderComment();
		smdFile.WriteHeaderSection();
		smdFile.WriteNodesSection();
		smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc);
	}

	protected override void WriteVertexAnimationVtaFile(SourceMdlBodyPart bodyPart)
	{
		SourceVtaFile49 vertexAnimationVtaFile = new SourceVtaFile49(theOutputFileTextWriter, theMdlFileData, theVvdFileData49, bodyPart);
		vertexAnimationVtaFile.WriteHeaderComment();
		vertexAnimationVtaFile.WriteHeaderSection();
		vertexAnimationVtaFile.WriteNodesSection();
		vertexAnimationVtaFile.WriteSkeletonSectionForVertexAnimation();
		vertexAnimationVtaFile.WriteVertexAnimationSection();
	}

	private void SetUpCorrectiveSubtractAnimationBlocks()
	{
		if (theMdlFileData.theSequenceDescs == null)
		{
			return;
		}
		theMdlFileData.theCorrectiveAnimationDescs = new List<SourceMdlAnimationDesc49>();
		checked
		{
			foreach (SourceMdlSequenceDesc aSequenceDesc in theMdlFileData.theSequenceDescs)
			{
				if ((aSequenceDesc.flags & 4) <= 0 || aSequenceDesc.theAnimDescIndexes == null || aSequenceDesc.theAnimDescIndexes.Count <= 0)
				{
					continue;
				}
				int num = aSequenceDesc.theAnimDescIndexes.Count - 1;
				for (int j = 0; j <= num; j++)
				{
					SourceMdlAnimationDesc49 anAnimationDesc = theMdlFileData.theAnimationDescs[aSequenceDesc.theAnimDescIndexes[j]];
					string name = anAnimationDesc.theName;
					if (Operators.CompareString(name, "", TextCompare: false) == 0 || Operators.CompareString(Conversions.ToString(name[0]), "@", TextCompare: false) == 0)
					{
						aSequenceDesc.theCorrectiveAnimationName = SourceFileNamesModule.CreateCorrectiveAnimationName(name);
					}
					else
					{
						anAnimationDesc.theCorrectiveAnimationName = SourceFileNamesModule.CreateCorrectiveAnimationName(name);
					}
					if (!theMdlFileData.theCorrectiveAnimationDescs.Contains(anAnimationDesc))
					{
						theMdlFileData.theCorrectiveAnimationDescs.Add(anAnimationDesc);
					}
				}
			}
		}
	}

	private void WriteCorrectiveAnimationSmdFile(string smdPathFileName, SourceMdlSequenceDescBase aSequenceDesc, SourceMdlAnimationDescBase anAnimationDesc)
	{
		Render(smdPathFileName, () =>
		{
			SourceSmdFile49 smdFile = new SourceSmdFile49(theOutputFileTextWriter, theMdlFileData);
			smdFile.WriteHeaderComment();
			smdFile.WriteHeaderSection();
			smdFile.WriteNodesSection();
			smdFile.WriteSkeletonSectionForAnimation(aSequenceDesc, anAnimationDesc, onlyWriteCorrectiveAnimationRootBones: true);
		});
	}
}
